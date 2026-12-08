using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace MeetingAssist.TestSupport;

/// <summary>One request the stub received; <see cref="Fields"/>, <see cref="FileName"/> and <see cref="FileSize"/> are filled for multipart bodies.</summary>
public sealed record StubRequest(
    string Method,
    string Path,
    string? Authorization,
    string Body,
    IReadOnlyDictionary<string, string> Fields,
    string? FileName,
    int FileSize);

/// <summary>Local HTTP server standing in for OpenAI: programmable answers per path (queue), records the requests.</summary>
public sealed class OpenAiStub : IDisposable
{
    private readonly HttpListener listener = new();
    private readonly ConcurrentDictionary<string, ConcurrentQueue<Answer>> answers = new();
    private readonly ConcurrentQueue<StubRequest> requests = new();
    private readonly CancellationTokenSource stopped = new();

    public OpenAiStub()
    {
        while (true)
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            var port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            listener.Prefixes.Clear();
            listener.Prefixes.Add($"http://127.0.0.1:{port}/");
            try
            {
                listener.Start();
                BaseUrl = $"http://127.0.0.1:{port}";
                break;
            }
            catch (HttpListenerException)
            {
                // The port was taken between probe and start; try another.
            }
        }

        _ = Task.Run(AcceptAsync);
    }

    public string BaseUrl { get; }

    public IReadOnlyList<StubRequest> Requests => [.. requests];

    /// <summary>Queues an answer for <paramref name="path"/>; once the queue is empty the stub answers 404.</summary>
    public void Enqueue(string path, int status, string body = "", IReadOnlyDictionary<string, string>? headers = null, TimeSpan delay = default) =>
        answers.GetOrAdd(path, _ => new()).Enqueue(new Answer(status, body, headers ?? new Dictionary<string, string>(), delay));

    public void Dispose()
    {
        stopped.Cancel();
        listener.Close();
        stopped.Dispose();
    }

    private async Task AcceptAsync()
    {
        while (!stopped.IsCancellationRequested)
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync();
            }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                return;
            }

            _ = Task.Run(() => HandleAsync(context));
        }
    }

    private async Task HandleAsync(HttpListenerContext context)
    {
        try
        {
            var request = context.Request;
            using var buffer = new MemoryStream();
            await request.InputStream.CopyToAsync(buffer);
            var bytes = buffer.ToArray();
            var path = request.Url!.AbsolutePath;
            requests.Enqueue(Parse(request, path, bytes));

            var answer = answers.TryGetValue(path, out var queue) && queue.TryDequeue(out var next) ? next : new Answer(404, "", new Dictionary<string, string>(), default);
            if (answer.Delay > TimeSpan.Zero)
            {
                await Task.Delay(answer.Delay, stopped.Token);
            }

            context.Response.StatusCode = answer.Status;
            foreach (var (name, value) in answer.Headers)
            {
                context.Response.AddHeader(name, value);
            }

            var body = Encoding.UTF8.GetBytes(answer.Body);
            context.Response.ContentType = "application/json";
            context.Response.ContentLength64 = body.Length;
            await context.Response.OutputStream.WriteAsync(body);
            context.Response.Close();
        }
        catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or OperationCanceledException or IOException)
        {
            // The client gave up (timeout) or the stub is shutting down.
        }
    }

    private static StubRequest Parse(HttpListenerRequest request, string path, byte[] bytes)
    {
        var fields = new Dictionary<string, string>();
        string? fileName = null;
        var fileSize = 0;
        var body = "";
        var contentType = request.ContentType ?? "";
        const string BoundaryMarker = "boundary=";
        var boundaryAt = contentType.IndexOf(BoundaryMarker, StringComparison.OrdinalIgnoreCase);
        if (boundaryAt < 0)
        {
            body = Encoding.UTF8.GetString(bytes);
        }
        else
        {
            var boundary = Encoding.ASCII.GetBytes("--" + contentType[(boundaryAt + BoundaryMarker.Length)..].Trim('"'));
            foreach (var part in SplitParts(bytes, boundary))
            {
                var headerEnd = IndexOf(part, "\r\n\r\n"u8, 0);
                var headers = Encoding.UTF8.GetString(part, 0, headerEnd);
                var content = part.AsSpan(headerEnd + 4);
                var name = HeaderValue(headers, "name");
                var file = HeaderValue(headers, "filename");
                if (file is not null)
                {
                    fileName = file;
                    fileSize = content.Length;
                }
                else if (name is not null)
                {
                    fields[name] = Encoding.UTF8.GetString(content);
                }
            }
        }

        return new StubRequest(request.HttpMethod, path, request.Headers["Authorization"], body, fields, fileName, fileSize);
    }

    private static List<byte[]> SplitParts(byte[] bytes, byte[] boundary)
    {
        var parts = new List<byte[]>();
        var start = IndexOf(bytes, boundary, 0);
        while (start >= 0)
        {
            var contentStart = start + boundary.Length;
            if (contentStart + 2 > bytes.Length || (bytes[contentStart] == '-' && bytes[contentStart + 1] == '-'))
            {
                break;
            }

            contentStart += 2; // CRLF after the boundary line
            var next = IndexOf(bytes, boundary, contentStart);
            if (next < 0)
            {
                break;
            }

            parts.Add(bytes[contentStart..(next - 2)]); // without the CRLF before the next boundary
            start = next;
        }

        return parts;
    }

    private static int IndexOf(byte[] bytes, ReadOnlySpan<byte> pattern, int from)
    {
        var at = bytes.AsSpan(from).IndexOf(pattern);
        return at < 0 ? -1 : from + at;
    }

    // .NET writes simple names unquoted (name=model) and others quoted (filename="segment.wav").
    private static string? HeaderValue(string headers, string key)
    {
        var match = Regex.Match(headers, "; " + key + "=(?:\"([^\"]*)\"|([^;\r\n]*))");
        return match.Success ? (match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value) : null;
    }

    private sealed record Answer(int Status, string Body, IReadOnlyDictionary<string, string> Headers, TimeSpan Delay);
}
