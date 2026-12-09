using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.OpenAi;

/// <summary>Talks to the OpenAI HTTP API directly; does not retry (the processing does).</summary>
public sealed class OpenAiClient : IOpenAiClient
{
    private const int PromptLength = 200;
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(120);

    private static readonly HashSet<string> QuotaCodes =
    [
        "credit_balance_exhausted",
        "organization_spend_limit_exceeded",
        "project_spend_limit_exceeded",
        "api_key_spend_limit_exceeded",
        "organization_usage_limit_exceeded",
        "insufficient_quota",
    ];

    private readonly HttpClient http;
    private readonly IApiKeyStore keys;

    /// <param name="baseUrl">For example https://api.openai.com.</param>
    /// <param name="timeout">Per request; null means 120 s.</param>
    public OpenAiClient(string baseUrl, IApiKeyStore keys, TimeSpan? timeout)
    {
        http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = timeout ?? DefaultTimeout };
        this.keys = keys;
    }

    public async Task<string> TranscribeAsync(Stream wav, string? previousText, CancellationToken cancellationToken = default)
    {
        using var form = new MultipartFormDataContent { { new StringContent(OpenAiModels.Transcription), "model" } };
        if (!string.IsNullOrEmpty(previousText))
        {
            var prompt = previousText.Length > PromptLength ? previousText[^PromptLength..] : previousText;
            form.Add(new StringContent(prompt), "prompt");
        }

        var file = new StreamContent(wav);
        file.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
        form.Add(file, "file", "segment.wav");

        using var request = new HttpRequestMessage(HttpMethod.Post, "v1/audio/transcriptions") { Content = form };
        using var json = await SendAsync(request, RequireKey(), cancellationToken);
        return Text(json.RootElement).Trim();
    }

    public async Task<string> SummarizeAsync(string transcript, string instructions, CancellationToken cancellationToken = default)
    {
        var body = JsonSerializer.Serialize(new { model = OpenAiModels.Summary, instructions, input = transcript });
        using var request = new HttpRequestMessage(HttpMethod.Post, "v1/responses")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        using var json = await SendAsync(request, RequireKey(), cancellationToken);
        return OutputText(json.RootElement);
    }

    public async Task<KeyValidationResult> ValidateKeyAsync(string key, CancellationToken cancellationToken = default)
    {
        key = key.Trim();
        if (!IsValidKey(key))
        {
            return KeyValidationResult.Invalid;
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "v1/models");
            using var response = await SendRawAsync(request, key, cancellationToken);
            return response.StatusCode switch
            {
                HttpStatusCode.OK => KeyValidationResult.Valid,
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => KeyValidationResult.Invalid,
                _ => KeyValidationResult.Unreachable,
            };
        }
        catch (Exception ex) when (IsNetworkFailure(ex, cancellationToken))
        {
            return KeyValidationResult.Unreachable;
        }
    }

    private static string Text(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String
            ? text.GetString()!
            : throw Malformed();

    private static string OutputText(JsonElement root)
    {
        var parts = new List<string>();
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("output", out var output) && output.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in output.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var part in content.EnumerateArray())
                {
                    if (part.ValueKind == JsonValueKind.Object
                        && part.TryGetProperty("type", out var type) && type.GetString() == "output_text"
                        && part.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
                    {
                        parts.Add(text.GetString()!);
                    }
                }
            }
        }

        return parts.Count > 0 ? string.Concat(parts) : throw Malformed();
    }

    private static OpenAiException Malformed(Exception? inner = null) =>
        new(ProcessingError.Server, true, "OpenAI answered without the expected content.", inner: inner);

    private static JsonDocument? TryParse(string body)
    {
        try
        {
            return JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? ErrorCode(string body)
    {
        using var json = TryParse(body);
        return json is { RootElement: { ValueKind: JsonValueKind.Object } root }
            && root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object
            && error.TryGetProperty("code", out var code) && code.ValueKind == JsonValueKind.String
                ? code.GetString()
                : null;
    }

    private static TimeSpan? RetryAfter(HttpResponseMessage response)
    {
        var header = response.Headers.RetryAfter;
        var wait = header?.Delta ?? (header?.Date - DateTimeOffset.UtcNow);
        return wait is { } value ? (value < TimeSpan.Zero ? TimeSpan.Zero : value) : null;
    }

    private static OpenAiException Classify(HttpResponseMessage response, string body)
    {
        var status = (int)response.StatusCode;
        var message = $"OpenAI answered HTTP {status}.";
        var retryAfter = RetryAfter(response);
        return status switch
        {
            408 => new(ProcessingError.Network, true, message, retryAfter),
            429 when ErrorCode(body) is { } code && QuotaCodes.Contains(code) => new(ProcessingError.Quota, false, message, retryAfter),
            429 => new(ProcessingError.RateLimit, true, message, retryAfter),
            >= 500 and <= 599 => new(ProcessingError.Server, true, message, retryAfter),
            401 or 403 => new(ProcessingError.InvalidKey, false, message),
            400 or 404 or 413 or 422 => new(ProcessingError.BadRequest, false, message),
            _ => new(ProcessingError.Unknown, false, message),
        };
    }

    // A cancellation not requested by the caller is the HttpClient timeout.
    private static bool IsNetworkFailure(Exception ex, CancellationToken cancellationToken) =>
        ex is HttpRequestException || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested);

    private static bool IsValidKey(string key) => key.Length > 0 && key.All(c => c is > ' ' and < '');

    private string RequireKey()
    {
        var key = (keys.Get() ?? throw new OpenAiException(ProcessingError.MissingKey, false, "No OpenAI key is stored.")).Trim();
        return IsValidKey(key) ? key : throw new OpenAiException(ProcessingError.InvalidKey, false, "The stored OpenAI key contains invalid characters.");
    }

    private async Task<HttpResponseMessage> SendRawAsync(HttpRequestMessage request, string key, CancellationToken cancellationToken)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        return await http.SendAsync(request, cancellationToken);
    }

    private async Task<JsonDocument> SendAsync(HttpRequestMessage request, string key, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await SendRawAsync(request, key, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            return response.IsSuccessStatusCode
                ? TryParse(body) ?? throw Malformed()
                : throw Classify(response, body);
        }
        catch (Exception ex) when (IsNetworkFailure(ex, cancellationToken))
        {
            throw new OpenAiException(ProcessingError.Network, true, "OpenAI could not be reached.", inner: ex);
        }
    }
}
