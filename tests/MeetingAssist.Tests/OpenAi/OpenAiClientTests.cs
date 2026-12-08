using System.Text.Json;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.OpenAi;
using MeetingAssist.TestSupport;

namespace MeetingAssist.Tests.OpenAi;

[TestClass]
public sealed class OpenAiClientTests
{
    private const string Transcriptions = "/v1/audio/transcriptions";
    private const string Responses = "/v1/responses";
    private const string Models = "/v1/models";

    private static OpenAiClient CreateClient(OpenAiStub stub, TestProfile profile, TimeSpan? timeout = null)
    {
        profile.StoreStubKey();
        return new OpenAiClient(stub.BaseUrl, profile.ApiKeys, timeout);
    }

    private static MemoryStream Wav(int size = 1000) => new(new byte[size]);

    [TestMethod]
    public async Task TranscribeSendsModelFileAndBearerKey()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue(Transcriptions, 200, """{"text":"Hallo","languages":[{"code":"de"}]}""");

        var text = await CreateClient(stub, profile).TranscribeAsync(Wav(1234), previousText: null);

        Assert.AreEqual("Hallo", text);
        var request = stub.Requests.Single();
        Assert.AreEqual("POST", request.Method);
        Assert.AreEqual(Transcriptions, request.Path);
        Assert.AreEqual("Bearer sk-test", request.Authorization);
        Assert.AreEqual("gpt-transcribe", request.Fields["model"]);
        Assert.AreEqual("segment.wav", request.FileName);
        Assert.AreEqual(1234, request.FileSize);
    }

    [TestMethod]
    public async Task TranscribePassesLast200CharactersOfPreviousTextAsPrompt()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue(Transcriptions, 200, """{"text":"x"}""");
        var previous = new string('a', 300) + new string('b', 200);

        await CreateClient(stub, profile).TranscribeAsync(Wav(), previous);

        Assert.AreEqual(new string('b', 200), stub.Requests.Single().Fields["prompt"]);
    }

    [TestMethod]
    public async Task TranscribeWithoutPreviousTextSendsNoPrompt()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue(Transcriptions, 200, """{"text":"x"}""");

        await CreateClient(stub, profile).TranscribeAsync(Wav(), previousText: null);

        Assert.IsFalse(stub.Requests.Single().Fields.ContainsKey("prompt"));
    }

    [TestMethod]
    public async Task TranscribeWithBlankTextReturnsEmptyString()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue(Transcriptions, 200, """{"text":"  ","languages":[]}""");

        var text = await CreateClient(stub, profile).TranscribeAsync(Wav(), previousText: null);

        Assert.AreEqual("", text);
    }

    [TestMethod]
    public async Task SummarizeSendsModelInstructionsAndInputAndJoinsOutputTexts()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue(Responses, 200, """
            {"output":[{"type":"message","content":[
              {"type":"output_text","text":"## Teil 1\n"},
              {"type":"output_text","text":"Teil 2"}]}]}
            """);

        var markdown = await CreateClient(stub, profile).SummarizeAsync("Das Transkript", "Fasse zusammen");

        Assert.AreEqual("## Teil 1\nTeil 2", markdown);
        var request = stub.Requests.Single();
        Assert.AreEqual("Bearer sk-test", request.Authorization);
        using var body = JsonDocument.Parse(request.Body);
        Assert.AreEqual("gpt-6.1-terra", body.RootElement.GetProperty("model").GetString());
        Assert.AreEqual("Fasse zusammen", body.RootElement.GetProperty("instructions").GetString());
        Assert.AreEqual("Das Transkript", body.RootElement.GetProperty("input").GetString());
    }

    [TestMethod]
    [DataRow(401, "{}", ProcessingError.InvalidKey, false)]
    [DataRow(403, "{}", ProcessingError.InvalidKey, false)]
    [DataRow(400, "{}", ProcessingError.BadRequest, false)]
    [DataRow(413, "{}", ProcessingError.BadRequest, false)]
    [DataRow(429, """{"error":{"code":"credit_balance_exhausted"}}""", ProcessingError.Quota, false)]
    [DataRow(429, """{"error":{"code":"insufficient_quota"}}""", ProcessingError.Quota, false)]
    [DataRow(429, """{"error":{"code":"rate_limit_exceeded"}}""", ProcessingError.RateLimit, true)]
    [DataRow(429, "", ProcessingError.RateLimit, true)]
    [DataRow(408, "", ProcessingError.Network, true)]
    [DataRow(500, "{}", ProcessingError.Server, true)]
    [DataRow(503, "{}", ProcessingError.Server, true)]
    [DataRow(200, "<html>oops</html>", ProcessingError.Server, true)]
    [DataRow(200, """{"other":1}""", ProcessingError.Server, true)]
    public async Task HttpAnswersAreClassified(int status, string body, ProcessingError error, bool retryable)
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue(Transcriptions, status, body);

        var ex = await Assert.ThrowsExactlyAsync<OpenAiException>(
            () => CreateClient(stub, profile).TranscribeAsync(Wav(), previousText: null));

        Assert.AreEqual(error, ex.Error);
        Assert.AreEqual(retryable, ex.IsRetryable);
    }

    [TestMethod]
    public async Task UnreachableServerIsRetryableNetworkError()
    {
        using var profile = TestProfile.Create();
        var stub = new OpenAiStub();
        var client = CreateClient(stub, profile);
        stub.Dispose();

        var ex = await Assert.ThrowsExactlyAsync<OpenAiException>(() => client.TranscribeAsync(Wav(), previousText: null));

        Assert.AreEqual(ProcessingError.Network, ex.Error);
        Assert.IsTrue(ex.IsRetryable);
    }

    [TestMethod]
    public async Task AnswerAfterTheTimeoutIsRetryableNetworkError()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue(Transcriptions, 200, """{"text":"late"}""", delay: TimeSpan.FromSeconds(5));

        var ex = await Assert.ThrowsExactlyAsync<OpenAiException>(
            () => CreateClient(stub, profile, TimeSpan.FromSeconds(1)).TranscribeAsync(Wav(), previousText: null));

        Assert.AreEqual(ProcessingError.Network, ex.Error);
        Assert.IsTrue(ex.IsRetryable);
    }

    [TestMethod]
    public async Task RetryAfterSecondsAreReadFromTheHeader()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue(Transcriptions, 429, "{}", new Dictionary<string, string> { ["Retry-After"] = "7" });

        var ex = await Assert.ThrowsExactlyAsync<OpenAiException>(
            () => CreateClient(stub, profile).TranscribeAsync(Wav(), previousText: null));

        Assert.AreEqual(TimeSpan.FromSeconds(7), ex.RetryAfter);
    }

    [TestMethod]
    public async Task RetryAfterIsEmptyWithoutTheHeader()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue(Transcriptions, 429, "{}");

        var ex = await Assert.ThrowsExactlyAsync<OpenAiException>(
            () => CreateClient(stub, profile).TranscribeAsync(Wav(), previousText: null));

        Assert.IsNull(ex.RetryAfter);
    }

    [TestMethod]
    public async Task WithoutStoredKeyMissingKeyIsThrownAndNothingIsSent()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        var client = new OpenAiClient(stub.BaseUrl, profile.ApiKeys, timeout: null);

        var ex = await Assert.ThrowsExactlyAsync<OpenAiException>(() => client.SummarizeAsync("t", "i"));

        Assert.AreEqual(ProcessingError.MissingKey, ex.Error);
        Assert.IsFalse(ex.IsRetryable);
        Assert.IsEmpty(stub.Requests);
    }

    [TestMethod]
    [DataRow(200, KeyValidationResult.Valid)]
    [DataRow(401, KeyValidationResult.Invalid)]
    [DataRow(403, KeyValidationResult.Invalid)]
    [DataRow(500, KeyValidationResult.Unreachable)]
    public async Task ValidateKeyClassifiesTheModelsAnswerAndDoesNotStoreTheKey(int status, KeyValidationResult expected)
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue(Models, status, "{}");
        var client = new OpenAiClient(stub.BaseUrl, profile.ApiKeys, timeout: null);

        var result = await client.ValidateKeyAsync("sk-candidate");

        Assert.AreEqual(expected, result);
        Assert.AreEqual("Bearer sk-candidate", stub.Requests.Single().Authorization);
        Assert.IsNull(profile.ApiKeys.Get());
    }

    [TestMethod]
    public async Task ValidateKeyWithStoppedStubIsUnreachable()
    {
        using var profile = TestProfile.Create();
        var stub = new OpenAiStub();
        var client = new OpenAiClient(stub.BaseUrl, profile.ApiKeys, timeout: null);
        stub.Dispose();

        Assert.AreEqual(KeyValidationResult.Unreachable, await client.ValidateKeyAsync("sk-candidate"));
    }

    [TestMethod]
    public async Task CancellingDuringTranscribeThrowsOperationCanceledPromptly()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue(Transcriptions, 200, """{"text":"late"}""", delay: TimeSpan.FromSeconds(10));
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        var watch = System.Diagnostics.Stopwatch.StartNew();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => CreateClient(stub, profile).TranscribeAsync(Wav(), previousText: null, cts.Token));

        Assert.IsLessThan(1000, watch.ElapsedMilliseconds);
    }

    [TestMethod]
    public async Task CancellingDuringSummarizeThrowsOperationCanceledPromptly()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue(Responses, 200, "{}", delay: TimeSpan.FromSeconds(10));
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        var watch = System.Diagnostics.Stopwatch.StartNew();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => CreateClient(stub, profile).SummarizeAsync("t", "i", cts.Token));

        Assert.IsLessThan(1000, watch.ElapsedMilliseconds);
    }

    [TestMethod]
    public async Task CancellingDuringValidateKeyThrowsOperationCanceledPromptly()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue(Models, 200, "{}", delay: TimeSpan.FromSeconds(10));
        var client = new OpenAiClient(stub.BaseUrl, profile.ApiKeys, timeout: null);
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        var watch = System.Diagnostics.Stopwatch.StartNew();

        await Assert.ThrowsAsync<OperationCanceledException>(() => client.ValidateKeyAsync("sk-candidate", cts.Token));

        Assert.IsLessThan(1000, watch.ElapsedMilliseconds);
    }

    [TestMethod]
    public async Task KeyWithSurroundingWhitespaceIsTrimmedBeforeSending()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue(Models, 200, "{}");
        var client = new OpenAiClient(stub.BaseUrl, profile.ApiKeys, timeout: null);

        var result = await client.ValidateKeyAsync("  sk-candidate\r\n");

        Assert.AreEqual(KeyValidationResult.Valid, result);
        Assert.AreEqual("Bearer sk-candidate", stub.Requests.Single().Authorization);
    }

    [TestMethod]
    public async Task ValidateKeyWithLineBreakInsideIsInvalidAndNothingIsSent()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        var client = new OpenAiClient(stub.BaseUrl, profile.ApiKeys, timeout: null);

        Assert.AreEqual(KeyValidationResult.Invalid, await client.ValidateKeyAsync("sk-can\ndidate"));
        Assert.IsEmpty(stub.Requests);
    }

    [TestMethod]
    public async Task StoredKeyWithTrailingNewlineIsSentTrimmed()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        profile.ApiKeys.Set("sk-test\n");
        stub.Enqueue(Responses, 200, """{"output":[{"content":[{"type":"output_text","text":"ok"}]}]}""");
        var client = new OpenAiClient(stub.BaseUrl, profile.ApiKeys, timeout: null);

        await client.SummarizeAsync("t", "i");

        Assert.AreEqual("Bearer sk-test", stub.Requests.Single().Authorization);
    }

    [TestMethod]
    public async Task StoredKeyWithLineBreakInsideIsNonRetryableInvalidKey()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        profile.ApiKeys.Set("sk-te\nst");
        var client = new OpenAiClient(stub.BaseUrl, profile.ApiKeys, timeout: null);

        var ex = await Assert.ThrowsExactlyAsync<OpenAiException>(() => client.SummarizeAsync("t", "i"));

        Assert.AreEqual(ProcessingError.InvalidKey, ex.Error);
        Assert.IsFalse(ex.IsRetryable);
        Assert.IsEmpty(stub.Requests);
    }
}
