using MeetingAssist.Core.Model;
using MeetingAssist.TestSupport;

namespace MeetingAssist.Tests.Processing;

[TestClass]
public sealed class ProcessingRetryTests : ProcessingTestBase
{
    [TestMethod]
    public async Task RetryableErrorWaitsAndContinuesWithTheOpenSegment()
    {
        var id = AddMeeting(Start, Me(1000, 2000), Others(3000, 4500));
        AnswerTranscription("Eins");
        Stub.Enqueue(Transcriptions, 503, "{}");
        AnswerTranscription("Zwei");
        AnswerSummary("ok");
        var queue = await StartQueueAsync();

        queue.Enqueue(id);
        await WaitForAttempt(id, 1);

        var failed = Meeting(id);
        Assert.AreEqual(ProcessingError.Server, failed.Error);
        Assert.AreEqual(Start.AddMinutes(1), failed.NextAttemptAt);
        Assert.IsTrue(File.Exists(WavPath(id, Track.Me)));
        Assert.IsTrue(File.Exists(WavPath(id, Track.Others)));

        Time.Advance(TimeSpan.FromMinutes(1));
        await WaitForStatus(id, MeetingStatus.Done);

        Assert.AreEqual(1, TranscriptionRequests.Count(request => request.FileSize == WavSize(1000)));
        Assert.AreEqual(2, TranscriptionRequests.Count(request => request.FileSize == WavSize(1500)));
        Assert.AreEqual(0, Meeting(id).Attempt);
        Assert.IsNull(Meeting(id).NextAttemptAt);
    }

    [TestMethod]
    public async Task AfterFiveRetryableErrorsOnlyRetryNowStartsAgain()
    {
        var id = AddMeeting(Start, Me(1000, 2000));
        for (var i = 0; i < 6; i++)
        {
            Stub.Enqueue(Transcriptions, 503, "{}");
        }

        var queue = await StartQueueAsync();
        queue.Enqueue(id);
        int[] waits = [1, 2, 5, 15];
        for (var attempt = 1; attempt <= 4; attempt++)
        {
            await WaitForAttempt(id, attempt);
            Assert.AreEqual(Time.GetUtcNow().AddMinutes(waits[attempt - 1]), Meeting(id).NextAttemptAt);
            Time.Advance(TimeSpan.FromMinutes(waits[attempt - 1]));
        }

        await WaitForAttempt(id, 5);
        Assert.IsNull(Meeting(id).NextAttemptAt);
        Time.Advance(TimeSpan.FromHours(1));
        await Task.Delay(300);
        Assert.AreEqual(5, TranscriptionRequests.Count());

        queue.RetryNow(id);
        Assert.AreEqual(0, Meeting(id).Attempt);
        await WaitForAttempt(id, 1);

        Assert.AreEqual(6, TranscriptionRequests.Count());
        Assert.AreEqual(Time.GetUtcNow().AddMinutes(1), Meeting(id).NextAttemptAt);
    }

    [TestMethod]
    [DataRow(401, "{}", ProcessingError.InvalidKey)]
    [DataRow(429, """{"error":{"code":"credit_balance_exhausted"}}""", ProcessingError.Quota)]
    public async Task NonRetryableErrorFailsAtOnce(int status, string body, ProcessingError error)
    {
        var id = AddMeeting(Start, Me(1000, 2000));
        Stub.Enqueue(Transcriptions, status, body);
        var queue = await StartQueueAsync();

        queue.Enqueue(id);
        await WaitForStatus(id, MeetingStatus.Failed);

        var meeting = Meeting(id);
        Assert.AreEqual(error, meeting.Error);
        Assert.IsNull(meeting.NextAttemptAt);
        Assert.AreEqual(0, meeting.Attempt);
        Time.Advance(TimeSpan.FromHours(1));
        await Task.Delay(300);
        Assert.AreEqual(1, TranscriptionRequests.Count());
    }

    [TestMethod]
    public async Task MissingKeyWaitsForAKeyAndThenProcesses()
    {
        Profile.ApiKeys.Clear();
        var id = AddMeeting(Start, Me(1000, 2000));
        AnswerTranscription("Eins");
        AnswerSummary("ok");
        var queue = await StartQueueAsync();

        queue.Enqueue(id);
        await WaitForStatus(id, MeetingStatus.Failed);

        Assert.AreEqual(ProcessingError.MissingKey, Meeting(id).Error);
        Assert.AreEqual(0, Meeting(id).Attempt);
        Assert.IsEmpty(Stub.Requests);

        Profile.StoreStubKey();
        await WaitForStatus(id, MeetingStatus.Done);
    }

    [TestMethod]
    public async Task CompressorFailureKeepsRawFilesAndRetryOnlyFinishes()
    {
        Compressor.FailuresLeft = 1;
        var id = AddMeeting(Start, Me(1000, 2000));
        AnswerTranscription("Eins");
        AnswerSummary("ok");
        var queue = await StartQueueAsync();

        queue.Enqueue(id);
        await WaitForStatus(id, MeetingStatus.Failed);

        Assert.AreEqual(ProcessingError.Unknown, Meeting(id).Error);
        Assert.IsTrue(File.Exists(WavPath(id, Track.Me)));
        Assert.IsTrue(File.Exists(WavPath(id, Track.Others)));
        Assert.IsFalse(File.Exists(CompressedPath(id)));

        queue.RetryNow(id);
        await WaitForStatus(id, MeetingStatus.Done);

        Assert.AreEqual(1, TranscriptionRequests.Count());
        Assert.AreEqual(1, SummaryRequests.Count());
        Assert.AreEqual(2, Compressor.Calls);
        Assert.AreEqual("ok", Meeting(id).Summary);
    }

    [TestMethod]
    public async Task FailedStopWithoutDurationIsProcessedOnRetryNow()
    {
        var id = AddMeeting(Start, Me(1000, 2000));
        Meetings.SetDuration(id, 0);
        Meetings.SetStatus(id, MeetingStatus.Failed);
        TestAudio.WriteWav(WavPath(id, Track.Me), (440, 4));
        TestAudio.WriteWav(WavPath(id, Track.Others), (1000, 3));
        BreakLengthFields(WavPath(id, Track.Me));
        BreakLengthFields(WavPath(id, Track.Others));
        AnswerTranscription("Eins");
        AnswerSummary("ok");
        var queue = await StartQueueAsync();

        queue.RetryNow(id);
        await WaitForStatus(id, MeetingStatus.Done);

        Assert.AreEqual(4000, Meeting(id).DurationMs, 50);
        Assert.AreEqual(WavSize(1000), TranscriptionRequests.Single().FileSize);
    }
}
