using System.Diagnostics;
using MeetingAssist.Core.Model;
using MeetingAssist.TestSupport;

namespace MeetingAssist.Tests.Processing;

[TestClass]
public sealed class ProcessingStartTests : ProcessingTestBase
{
    [TestMethod]
    public async Task RestartContinuesWithTheOpenSegments()
    {
        var id = AddMeeting(
            Start, Me(1000, 2000), Others(2500, 3000), Me(3500, 5000), Others(5500, 7500));
        Segments.Replace(id, [
            new Segment(0, 0, Track.Me, 1000, 2000, "Eins"),
            new Segment(0, 0, Track.Others, 2500, 3000, "Zwei"),
            new Segment(0, 0, Track.Me, 3500, 5000, null),
            new Segment(0, 0, Track.Others, 5500, 7500, null),
        ]);
        Meetings.SetStatus(id, MeetingStatus.Transcribing);
        AnswerTranscription("Drei");
        AnswerTranscription("Vier");
        AnswerSummary("ok");

        await StartQueueAsync();
        await WaitForStatus(id, MeetingStatus.Done);

        CollectionAssert.AreEqual(new[] { WavSize(1500), WavSize(2000) }, TranscriptionRequests.Select(request => request.FileSize).ToArray());
        CollectionAssert.AreEqual(new[] { "Eins", "Zwei", "Drei", "Vier" }, Segments.GetByMeeting(id).Select(segment => segment.Text).ToArray());
    }

    [TestMethod]
    public async Task CrashedRecordingIsRepairedAndProcessed()
    {
        var id = AddMeeting(Start, Me(1000, 3000));
        Meetings.SetDuration(id, 0);
        Meetings.SetStatus(id, MeetingStatus.Recording);
        TestAudio.WriteWav(WavPath(id, Track.Me), (440, 4));
        TestAudio.WriteWav(WavPath(id, Track.Others), (1000, 4));
        BreakLengthFields(WavPath(id, Track.Me));
        BreakLengthFields(WavPath(id, Track.Others));
        AnswerTranscription("Eins");
        AnswerSummary("ok");

        await StartQueueAsync();
        await WaitForStatus(id, MeetingStatus.Done);

        Assert.AreEqual(4000, Meeting(id).DurationMs, 50);
        Assert.AreEqual(WavSize(2000), TranscriptionRequests.Single().FileSize);
    }

    [TestMethod]
    public async Task CrashedRecordingWithoutFilesIsDeleted()
    {
        var id = AddMeeting(Start);
        Meetings.SetStatus(id, MeetingStatus.Recording);
        Directory.Delete(AudioFolder(id), recursive: true);

        await StartQueueAsync();

        Assert.IsNull(Meetings.Get(id));
    }

    [TestMethod]
    public async Task CrashedRecordingShorterThanOneSecondIsDeleted()
    {
        var id = AddMeeting(Start);
        Meetings.SetStatus(id, MeetingStatus.Recording);
        TestAudio.WriteWav(WavPath(id, Track.Me), (440, 0.5));
        File.Delete(WavPath(id, Track.Others));

        await StartQueueAsync();

        Assert.IsNull(Meetings.Get(id));
        Assert.IsFalse(Directory.Exists(AudioFolder(id)));
    }

    [TestMethod]
    public async Task RecordingThatIsRunningNowIsNotTouchedByRecovery()
    {
        var running = AddMeeting(Start, Me(1000, 2000));
        Meetings.SetDuration(running, 0);
        Meetings.SetStatus(running, MeetingStatus.Recording);
        var crashed = AddMeeting(Start.AddHours(1), Me(1000, 2000));
        Meetings.SetStatus(crashed, MeetingStatus.Recording);
        AnswerTranscription("Eins");
        AnswerSummary("ok");

        await StartQueueAsync(recordingMeetingId: running);

        await WaitForStatus(crashed, MeetingStatus.Done);
        Assert.AreEqual(MeetingStatus.Recording, Meeting(running).Status);
        Assert.AreEqual(0, Meeting(running).DurationMs);
        Assert.IsTrue(Directory.Exists(AudioFolder(running)));
    }

    [TestMethod]
    public async Task RecoveryThatFailsFailsOnlyThatMeetingAndTheOthersAreProcessed()
    {
        var broken = AddMeeting(Start, Me(1000, 2000));
        Meetings.SetDuration(broken, 0);
        Meetings.SetStatus(broken, MeetingStatus.Recording);
        var other = AddMeeting(Start.AddHours(1), Me(1000, 2000));
        AnswerTranscription("Eins");
        AnswerSummary("ok");
        using var locked = new FileStream(WavPath(broken, Track.Me), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        await StartQueueAsync();

        await WaitForStatus(other, MeetingStatus.Done);
        Assert.AreEqual(MeetingStatus.Failed, Meeting(broken).Status);
        Assert.AreEqual(ProcessingError.Unknown, Meeting(broken).Error);
    }

    [TestMethod]
    public async Task KeySavedWhileTheMeetingFailsWithMissingKeyProcessesItAgain()
    {
        var id = AddMeeting(Start, Me(1000, 2000));
        AnswerTranscription("Eins");
        AnswerSummary("ok");
        var queue = await StartQueueAsync(new RacingKeyStore());

        queue.Enqueue(id);

        await WaitForStatus(id, MeetingStatus.Done);
    }

    [TestMethod]
    public async Task KeyChangedWhileTheMeetingFailsWithInvalidKeyProcessesItAgain()
    {
        var id = AddMeeting(Start, Me(1000, 2000));
        Stub.Enqueue(Transcriptions, 401, "{}", delay: TimeSpan.FromMilliseconds(300));
        AnswerTranscription("Eins");
        AnswerSummary("ok");
        var queue = await StartQueueAsync();
        queue.Enqueue(id);
        await WaitUntil(() => Stub.Requests.Count == 1, "first transcription request");

        ApiKeys.Set("sk-new");

        await WaitForStatus(id, MeetingStatus.Done);
    }

    [TestMethod]
    public async Task OverdueRetryRunsAtStart()
    {
        var id = AddMeeting(Start, Me(1000, 2000));
        Meetings.SetStatus(id, MeetingStatus.Failed, ProcessingError.Server);
        Meetings.SetRetry(id, 1, Start.AddMinutes(-1));
        AnswerTranscription("Eins");
        AnswerSummary("ok");

        await StartQueueAsync();

        await WaitForStatus(id, MeetingStatus.Done);
    }

    [TestMethod]
    public async Task CancelStopsTheRunningCallWithoutFailingAndTheQueueGoesOn()
    {
        var first = AddMeeting(Start, Me(1000, 2000));
        var second = AddMeeting(Start.AddHours(1), Me(1000, 2000));
        Stub.Enqueue(Transcriptions, 200, """{"text":"spät"}""", delay: TimeSpan.FromSeconds(5));
        AnswerTranscription("Zwei");
        AnswerSummary("ok");
        var queue = await StartQueueAsync();
        queue.Enqueue(first);
        queue.Enqueue(second);
        await WaitUntil(() => Stub.Requests.Count == 1, "first transcription request");

        var watch = Stopwatch.StartNew();
        await queue.CancelAsync(first);
        await WaitForStatus(second, MeetingStatus.Done);

        Assert.IsLessThan(4000, watch.ElapsedMilliseconds);
        Assert.AreEqual(MeetingStatus.Transcribing, Meeting(first).Status);
        Assert.IsNull(Meeting(first).Error);
        Assert.IsNull(Segments.GetByMeeting(first).Single().Text);
    }
}
