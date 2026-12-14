using System.Text.Json;
using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Live;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.OpenAi;
using MeetingNotes.Core.Recording;
using MeetingNotes.Core.Segmentation;
using MeetingNotes.Tests.Processing;
using MeetingNotes.Tests.Recording;
using MeetingNotes.Tests.Segmentation;
using MeetingNotes.TestSupport;

namespace MeetingNotes.Tests.Live;

[TestClass]
public sealed class LiveTranscriptionTests : ProcessingTestBase
{
    private static readonly Segmenter SileroSegmenter = new(new SileroSpeechDetector());
    private static readonly TimeSpan Tick = TimeSpan.FromSeconds(2);

    private readonly FakeRecorder _recorder = new();
    private RecordingService _service = null!;
    private int _changes;

    [TestInitialize]
    public void CreateService() =>
        _service = new RecordingService(Meetings, Settings, _recorder, new FakeLocator(), new FakeWindowTitle(), new FakeDevices(), Time, Profile.Folder);

    [TestMethod]
    public async Task FinishedSentenceIsTranscribedWhileTheRecordingRuns()
    {
        CreateLive(SileroSegmenter);
        AnswerTranscription("Guten Tag zusammen.");
        var id = await StartRecordingAsync();
        WriteTracks(id, seconds: 5);

        Time.Advance(Tick);

        await WaitUntil(() => Volatile.Read(ref _changes) == 2, "changed after the new segment and after its text");
        Assert.AreEqual(1, TranscriptionRequests.Count());
        Assert.AreEqual("Guten Tag zusammen.", Assert.ContainsSingle(Segments.GetByMeeting(id)).Text);
        Assert.AreEqual(MeetingStatus.Recording, Meeting(id).Status);
    }

    [TestMethod]
    public async Task RetryableErrorPausesTheTranscriptionFor30SecondsWhileSegmentsGoOn()
    {
        var live = CreateLive(SileroSegmenter);
        Stub.Enqueue(Transcriptions, 500, "{}");
        AnswerTranscription("Eins");
        AnswerTranscription("Zwei");
        var id = await StartRecordingAsync();
        WriteTracks(id, seconds: 5);

        Time.Advance(Tick);
        await WaitUntil(() => live.Paused == ProcessingError.Server, "paused for the server error");

        WriteTracks(id, seconds: 10);
        Time.Advance(Tick);
        await WaitUntil(() => Segments.GetByMeeting(id).Count == 2, "second segment while paused");

        // 29 s after the failure.
        Time.Advance(TimeSpan.FromSeconds(27));
        await Task.Delay(300);
        Assert.AreEqual(1, TranscriptionRequests.Count());

        Time.Advance(Tick);
        await WaitUntil(() => Segments.GetByMeeting(id).All(segment => segment.Text is not null), "both segments transcribed");

        Assert.AreEqual(3, TranscriptionRequests.Count());
        CollectionAssert.AreEqual(new[] { "Eins", "Zwei" }, Segments.GetByMeeting(id).Select(segment => segment.Text).ToArray());
        Assert.IsNull(live.Paused);
        Assert.AreEqual(0, Meeting(id).Attempt);
    }

    [TestMethod]
    public async Task MissingKeyStopsTheTranscriptionForTheWholeRecording()
    {
        var live = CreateLive(SileroSegmenter, new MemoryApiKeyStore());
        var id = await StartRecordingAsync();
        WriteTracks(id, seconds: 5);

        Time.Advance(Tick);
        await WaitUntil(() => live.Paused == ProcessingError.MissingKey, "paused for the missing key");

        WriteTracks(id, seconds: 10);
        Time.Advance(Tick);
        await WaitUntil(() => Segments.GetByMeeting(id).Count == 2, "second segment while paused");
        Time.Advance(TimeSpan.FromMinutes(2));
        await Task.Delay(300);

        Assert.IsEmpty(Stub.Requests);
        Assert.IsTrue(Segments.GetByMeeting(id).All(segment => segment.Text is null));
        Assert.AreEqual(ProcessingError.MissingKey, live.Paused);
        Assert.AreEqual(0, Meeting(id).Attempt);
    }

    [TestMethod]
    public async Task FailureWhileCuttingSkipsOnlyThatRound()
    {
        var live = CreateLive(Segmenter);
        AnswerTranscription("Eins");
        var id = await StartRecordingAsync();
        WriteTracks(id, seconds: 10);
        Segmenter.Ranges[AudioFolder(id)] = [Others(800, 4200)];
        Segmenter.FailuresLeft = 1;

        Time.Advance(Tick);
        await WaitUntil(() => Segmenter.FailuresLeft == 0, "failed round");
        Time.Advance(Tick);
        await WaitUntil(() => Segments.GetByMeeting(id).Any(segment => segment.Text == "Eins"), "transcribed in the next round");

        Assert.IsNull(live.Paused);
    }

    [TestMethod]
    public async Task StopDuringALiveCallSendsEverySegmentOnlyOnce()
    {
        var queue = await StartQueueAsync();
        var live = CreateLive(Segmenter);
        live.Stopped += (_, meetingId) => queue.Enqueue(meetingId);
        Stub.Enqueue(Transcriptions, 200, JsonSerializer.Serialize(new { text = "Eins" }), delay: TimeSpan.FromSeconds(1));
        AnswerTranscription("Zwei");
        AnswerSummary("ok");
        var id = await StartRecordingAsync();
        WriteTracks(id, seconds: 10);
        Segmenter.Ranges[AudioFolder(id)] = [Others(800, 4200)];

        Time.Advance(Tick);
        await WaitUntil(() => TranscriptionRequests.Any(), "live call at the stub");
        Segmenter.Ranges[AudioFolder(id)] = [Others(800, 4200), Others(5800, 8700)];
        _recorder.Session.Elapsed = TimeSpan.FromSeconds(10);
        await _service.StopAsync();
        await WaitForStatus(id, MeetingStatus.Done);

        CollectionAssert.AreEquivalent(new[] { WavSize(3400), WavSize(2900) }, TranscriptionRequests.Select(request => request.FileSize).ToArray());
        CollectionAssert.AreEqual(new[] { "Eins", "Zwei" }, Segments.GetByMeeting(id).Select(segment => segment.Text).ToArray());
    }

    [TestMethod]
    public async Task QueuePassDuringTheLiveCallOfAStoppedMeetingDoesNotSendItsSegmentAgain()
    {
        LiveTranscription? live = null;
        var queue = await StartQueueAsync(isBusy: id => _service.ActiveMeetingId == id || live!.IsRunning(id));
        live = CreateLive(Segmenter);
        live.Stopped += (_, meetingId) => queue.Enqueue(meetingId);
        Stub.Enqueue(Transcriptions, 200, JsonSerializer.Serialize(new { text = "Eins" }), delay: TimeSpan.FromSeconds(1));
        AnswerSummary("ok");
        var id = await StartRecordingAsync();
        WriteTracks(id, seconds: 10);
        Segmenter.Ranges[AudioFolder(id)] = [Others(800, 4200)];

        Time.Advance(Tick);
        await WaitUntil(() => TranscriptionRequests.Any(), "live call at the stub");
        _recorder.Session.Elapsed = TimeSpan.FromSeconds(10);
        await _service.StopAsync();
        var other = AddMeeting(Start.AddHours(1));
        queue.Enqueue(other);
        await WaitUntil(() => Meeting(other).Status != MeetingStatus.Queued, "pass of the queue for the other meeting");
        await WaitForStatus(id, MeetingStatus.Done);

        Assert.AreEqual(1, TranscriptionRequests.Count());
        Assert.AreEqual("Eins", Assert.ContainsSingle(Segments.GetByMeeting(id)).Text);
    }

    [TestMethod]
    public async Task QueuePassDuringTheLiveCallOfAStoppedMeetingDoesNotSendItsSegmentAgainEvenWhenTheNextRecordingHasStarted()
    {
        LiveTranscription? live = null;
        var queue = await StartQueueAsync(isBusy: id => _service.ActiveMeetingId == id || live!.IsRunning(id));
        live = CreateLive(Segmenter);
        live.Stopped += (_, meetingId) => queue.Enqueue(meetingId);
        Stub.Enqueue(Transcriptions, 200, JsonSerializer.Serialize(new { text = "Eins" }), delay: TimeSpan.FromSeconds(1));
        AnswerSummary("ok");
        AnswerSummary("ok");
        var id = await StartRecordingAsync();
        WriteTracks(id, seconds: 10);
        Segmenter.Ranges[AudioFolder(id)] = [Others(800, 4200)];

        Time.Advance(Tick);
        await WaitUntil(() => TranscriptionRequests.Any(), "live call at the stub");
        _recorder.Session.Elapsed = TimeSpan.FromSeconds(10);
        await _service.StopAsync();
        await StartRecordingAsync();
        var other = AddMeeting(Start.AddHours(1));
        queue.Enqueue(other);
        await WaitUntil(() => Meeting(other).Status != MeetingStatus.Queued, "pass of the queue for the other meeting");
        await WaitForStatus(id, MeetingStatus.Done);

        Assert.AreEqual(1, TranscriptionRequests.Count());
        Assert.AreEqual("Eins", Assert.ContainsSingle(Segments.GetByMeeting(id)).Text);
    }

    private LiveTranscription CreateLive(ISegmenter segmenter, IApiKeyStore? apiKeys = null)
    {
        var openAi = new OpenAiClient(Stub.BaseUrl, apiKeys ?? ApiKeys, timeout: null);
        var live = new LiveTranscription(_service, new MeetingTranscriber(Segments, segmenter, openAi, Assigner, Suggester, Profile.Folder), Time);
        live.Changed += (_, _) => Interlocked.Increment(ref _changes);
        return live;
    }

    private async Task<long> StartRecordingAsync()
    {
        Assert.AreEqual(RecordingStartResult.Started, await _service.StartAsync());
        return _service.Current!.MeetingId;
    }

    /// <summary>The tracks as written so far: silence on <see cref="Track.Me"/>, the German speech sample on <see cref="Track.Others"/>.</summary>
    private void WriteTracks(long id, double seconds)
    {
        TestAudio.WriteWav(WavPath(id, Track.Me), (0, seconds));
        TestAudio.WriteFrom(SileroSpeechDetectorTests.SpeechSample, WavPath(id, Track.Others), seconds);
    }
}
