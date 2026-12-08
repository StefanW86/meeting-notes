using MeetingAssist.Core.OpenAi;
using MeetingAssist.TestSupport;

namespace MeetingAssist.Tests.OpenAi;

// The key comes from memory: the synchronous vault access (PasswordVault) stalls for seconds under load and would count as cancellation time.
// Measured from the cancellation, so the first cold request does not count.
[TestClass]
[DoNotParallelize]
public sealed class OpenAiClientCancellationTests
{
    [TestMethod]
    public async Task CancellingDuringTranscribeThrowsOperationCanceledPromptly()
    {
        using var stub = new OpenAiStub();
        stub.Enqueue("/v1/audio/transcriptions", 200, """{"text":"late"}""", delay: TimeSpan.FromSeconds(10));
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var cancelledAt = TimeSpan.Zero;
        cts.Token.Register(() => cancelledAt = watch.Elapsed);

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => new OpenAiClient(stub.BaseUrl, new MemoryApiKeyStore("sk-test"), timeout: null).TranscribeAsync(OpenAiClientTests.Wav(), previousText: null, cts.Token));

        Assert.IsLessThan(1000, (watch.Elapsed - cancelledAt).TotalMilliseconds);
    }

    [TestMethod]
    public async Task CancellingDuringSummarizeThrowsOperationCanceledPromptly()
    {
        using var stub = new OpenAiStub();
        stub.Enqueue("/v1/responses", 200, "{}", delay: TimeSpan.FromSeconds(10));
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var cancelledAt = TimeSpan.Zero;
        cts.Token.Register(() => cancelledAt = watch.Elapsed);

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => new OpenAiClient(stub.BaseUrl, new MemoryApiKeyStore("sk-test"), timeout: null).SummarizeAsync("t", "i", cts.Token));

        Assert.IsLessThan(1000, (watch.Elapsed - cancelledAt).TotalMilliseconds);
    }

    [TestMethod]
    public async Task CancellingDuringValidateKeyThrowsOperationCanceledPromptly()
    {
        using var stub = new OpenAiStub();
        stub.Enqueue("/v1/models", 200, "{}", delay: TimeSpan.FromSeconds(10));
        var client = new OpenAiClient(stub.BaseUrl, new MemoryApiKeyStore(), timeout: null);
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var cancelledAt = TimeSpan.Zero;
        cts.Token.Register(() => cancelledAt = watch.Elapsed);

        await Assert.ThrowsAsync<OperationCanceledException>(() => client.ValidateKeyAsync("sk-candidate", cts.Token));

        Assert.IsLessThan(1000, (watch.Elapsed - cancelledAt).TotalMilliseconds);
    }
}
