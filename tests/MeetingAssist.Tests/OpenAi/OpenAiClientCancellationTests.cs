using MeetingAssist.Core.OpenAi;
using MeetingAssist.TestSupport;

namespace MeetingAssist.Tests.OpenAi;

// Not parallel: next to other stub traffic HttpClient aborted the request only after seconds (cause not isolated).
// Measured from the cancellation, so the first cold request does not count.
[TestClass]
[DoNotParallelize]
public sealed class OpenAiClientCancellationTests
{
    [TestMethod]
    public async Task CancellingDuringTranscribeThrowsOperationCanceledPromptly()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue("/v1/audio/transcriptions", 200, """{"text":"late"}""", delay: TimeSpan.FromSeconds(10));
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var cancelledAt = TimeSpan.Zero;
        cts.Token.Register(() => cancelledAt = watch.Elapsed);

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => OpenAiClientTests.CreateClient(stub, profile).TranscribeAsync(OpenAiClientTests.Wav(), previousText: null, cts.Token));

        Assert.IsLessThan(1000, (watch.Elapsed - cancelledAt).TotalMilliseconds);
    }

    [TestMethod]
    public async Task CancellingDuringSummarizeThrowsOperationCanceledPromptly()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue("/v1/responses", 200, "{}", delay: TimeSpan.FromSeconds(10));
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var cancelledAt = TimeSpan.Zero;
        cts.Token.Register(() => cancelledAt = watch.Elapsed);

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => OpenAiClientTests.CreateClient(stub, profile).SummarizeAsync("t", "i", cts.Token));

        Assert.IsLessThan(1000, (watch.Elapsed - cancelledAt).TotalMilliseconds);
    }

    [TestMethod]
    public async Task CancellingDuringValidateKeyThrowsOperationCanceledPromptly()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue("/v1/models", 200, "{}", delay: TimeSpan.FromSeconds(10));
        var client = new OpenAiClient(stub.BaseUrl, profile.ApiKeys, timeout: null);
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var cancelledAt = TimeSpan.Zero;
        cts.Token.Register(() => cancelledAt = watch.Elapsed);

        await Assert.ThrowsAsync<OperationCanceledException>(() => client.ValidateKeyAsync("sk-candidate", cts.Token));

        Assert.IsLessThan(1000, (watch.Elapsed - cancelledAt).TotalMilliseconds);
    }
}
