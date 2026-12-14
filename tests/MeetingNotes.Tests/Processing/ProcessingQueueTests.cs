using System.Text.Json;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.Segmentation;

namespace MeetingNotes.Tests.Processing;

[TestClass]
public sealed class ProcessingQueueTests : ProcessingTestBase
{
    [TestMethod]
    public async Task MeetingIsTranscribedSummarizedAndCompressed()
    {
        var id = AddMeeting(Start, Me(5000, 6000), Others(6500, 8000), Me(8500, 9000));
        AnswerTranscription("Eins");
        AnswerTranscription("Zwei");
        AnswerTranscription("Drei");
        AnswerSummary("## Ergebnis");
        Time.Advance(TimeSpan.FromHours(1));
        var queue = await StartQueueAsync();

        queue.Enqueue(id);
        await WaitForStatus(id, MeetingStatus.Done);

        var meeting = Meeting(id);
        CollectionAssert.AreEqual(new[] { "Eins", "Zwei", "Drei" }, Segments.GetByMeeting(id).Select(segment => segment.Text).ToArray());
        Assert.AreEqual("## Ergebnis", meeting.Summary);
        Assert.IsFalse(meeting.SummaryEdited);
        Assert.AreEqual(Start.AddHours(1), meeting.ProcessedAt);
        Assert.IsNull(meeting.Error);
        Assert.IsFalse(File.Exists(WavPath(id, Track.Me)));
        Assert.IsFalse(File.Exists(WavPath(id, Track.Others)));
        Assert.IsTrue(File.Exists(CompressedPath(id)));
        Assert.AreEqual(1, Compressor.Calls);
        Assert.AreEqual(3, TranscriptionRequests.Count());
        Assert.AreEqual(1, SummaryRequests.Count());
    }

    [TestMethod]
    public async Task CancelWaitsForTheCompressionAndLeavesNoCompressedFile()
    {
        var id = AddMeeting(Start, Me(5000, 6000));
        AnswerTranscription("Eins");
        AnswerSummary("ok");
        using var compressing = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        Compressor.OnCompress = () =>
        {
            compressing.Set();
            release.Wait(TimeSpan.FromSeconds(10));
        };
        var queue = await StartQueueAsync();
        queue.Enqueue(id);
        await WaitUntil(() => compressing.IsSet, "compression started");

        var cancel = queue.CancelAsync(id);

        Assert.IsFalse(cancel.IsCompleted);
        release.Set();
        await cancel;
        Assert.IsFalse(File.Exists(CompressedPath(id)));
        Assert.AreNotEqual(MeetingStatus.Done, Meeting(id).Status);
    }

    [TestMethod]
    public async Task StartRemovesTheAudioFolderOfAMeetingThatNoLongerExists()
    {
        var kept = AddMeeting(Start);
        var orphan = Path.Combine(Profile.Folder, "audio", "9999");
        Directory.CreateDirectory(orphan);
        File.WriteAllText(Path.Combine(orphan, "me.wav"), "x");

        await StartQueueAsync();

        Assert.IsFalse(Directory.Exists(orphan));
        Assert.IsTrue(Directory.Exists(AudioFolder(kept)));
    }

    [TestMethod]
    public async Task SummaryUsesPromptAndTranscriptWithoutEmptySegments()
    {
        Settings.SummaryPrompt = "Fasse knapp zusammen";
        var id = AddMeeting(Start, Me(5000, 6000), Others(7000, 8000), Others(12_000, 13_000));
        AnswerTranscription("Eins");
        AnswerTranscription("");
        AnswerTranscription("Zwei");
        AnswerSummary("ok");
        var queue = await StartQueueAsync();

        queue.Enqueue(id);
        await WaitForStatus(id, MeetingStatus.Done);

        using var body = JsonDocument.Parse(SummaryRequests.Single().Body);
        Assert.AreEqual("Fasse knapp zusammen", body.RootElement.GetProperty("instructions").GetString());
        Assert.AreEqual("[00:00:05] Ich: Eins\n[00:00:12] Andere: Zwei", body.RootElement.GetProperty("input").GetString());
    }

    [TestMethod]
    public async Task SummaryTranscriptNamesTheSpeakers()
    {
        var id = AddMeeting(Start, Others(5000, 6000));
        Embedder.Answers.Enqueue([1f, 0f]);
        AnswerTranscription("Eins");
        AnswerSummary("ok");
        var queue = await StartQueueAsync();

        queue.Enqueue(id);
        await WaitForStatus(id, MeetingStatus.Done);

        using var body = JsonDocument.Parse(SummaryRequests.Single().Body);
        Assert.AreEqual("[00:00:05] Sprecher 1: Eins", body.RootElement.GetProperty("input").GetString());
    }

    [TestMethod]
    public async Task PreviousTextComesFromTheSameTrack()
    {
        var id = AddMeeting(Start, Me(1000, 2000), Others(2500, 3500), Me(4000, 5000));
        AnswerTranscription("Eins");
        AnswerTranscription("Zwei");
        AnswerTranscription("Drei");
        AnswerSummary("ok");
        var queue = await StartQueueAsync();

        queue.Enqueue(id);
        await WaitForStatus(id, MeetingStatus.Done);

        var requests = TranscriptionRequests.ToList();
        Assert.IsFalse(requests[0].Fields.ContainsKey("prompt"));
        Assert.IsFalse(requests[1].Fields.ContainsKey("prompt"));
        Assert.AreEqual("Eins", requests[2].Fields["prompt"]);
    }

    [TestMethod]
    public async Task SegmentsAreCutFromTheirTrack()
    {
        var id = AddMeeting(Start, Me(1000, 2000), Others(2500, 4000));
        AnswerTranscription("Eins");
        AnswerTranscription("Zwei");
        AnswerSummary("ok");
        var queue = await StartQueueAsync();

        queue.Enqueue(id);
        await WaitForStatus(id, MeetingStatus.Done);

        CollectionAssert.AreEqual(new[] { WavSize(1000), WavSize(1500) }, TranscriptionRequests.Select(request => request.FileSize).ToArray());
    }

    [TestMethod]
    public async Task WithoutSegmentsMeetingIsDoneWithoutOpenAi()
    {
        var id = AddMeeting(Start);
        var queue = await StartQueueAsync();

        queue.Enqueue(id);
        await WaitForStatus(id, MeetingStatus.Done);

        Assert.IsNull(Meeting(id).Summary);
        Assert.IsEmpty(Stub.Requests);
        Assert.AreEqual(1, Compressor.Calls);
        Assert.IsTrue(File.Exists(CompressedPath(id)));
    }

    [TestMethod]
    public async Task OnlyEmptyTextsSkipTheSummary()
    {
        var id = AddMeeting(Start, Me(1000, 2000), Others(3000, 4000));
        AnswerTranscription("");
        AnswerTranscription("");
        var queue = await StartQueueAsync();

        queue.Enqueue(id);
        await WaitForStatus(id, MeetingStatus.Done);

        Assert.IsNull(Meeting(id).Summary);
        Assert.IsEmpty(SummaryRequests);
        CollectionAssert.AreEqual(new[] { "", "" }, Segments.GetByMeeting(id).Select(segment => segment.Text).ToArray());
    }

    [TestMethod]
    public async Task OlderMeetingIsProcessedFirst()
    {
        var younger = AddMeeting(Start.AddHours(1), Me(1000, 3000));
        var older = AddMeeting(Start, Me(1000, 2000));
        AnswerTranscription("Alt");
        AnswerSummary("alt");
        AnswerTranscription("Neu");
        AnswerSummary("neu");
        var queue = await StartQueueAsync();

        queue.Enqueue(younger);
        queue.Enqueue(older);
        await WaitForStatus(younger, MeetingStatus.Done);
        await WaitForStatus(older, MeetingStatus.Done);

        CollectionAssert.AreEqual(new[] { WavSize(1000), WavSize(2000) }, TranscriptionRequests.Select(request => request.FileSize).ToArray());
        Assert.AreEqual("alt", Meeting(older).Summary);
        Assert.AreEqual("neu", Meeting(younger).Summary);
    }

    [TestMethod]
    public async Task WaitingFailureDoesNotBlockTheNextMeeting()
    {
        var older = AddMeeting(Start, Me(1000, 2000));
        var younger = AddMeeting(Start.AddHours(1), Me(1000, 3000));
        Stub.Enqueue(Transcriptions, 503, "{}");
        AnswerTranscription("Neu");
        AnswerSummary("neu");
        var queue = await StartQueueAsync();

        queue.Enqueue(older);
        queue.Enqueue(younger);
        await WaitForStatus(younger, MeetingStatus.Done);

        Assert.AreEqual(MeetingStatus.Failed, Meeting(older).Status);
    }

    [TestMethod]
    public async Task MeetingChangedIsRaisedForStatusAndEverySegment()
    {
        var id = AddMeeting(Start, Me(1000, 2000), Others(3000, 4000));
        AnswerTranscription("Eins");
        AnswerTranscription("Zwei");
        AnswerSummary("ok");
        var queue = await StartQueueAsync();
        var observed = new List<(MeetingStatus Status, int Transcribed)>();
        queue.MeetingChanged += (_, changedId) =>
        {
            Assert.AreEqual(id, changedId);
            lock (observed)
            {
                observed.Add((Meeting(id).Status, Segments.GetByMeeting(id).Count(segment => segment.Text is not null)));
            }
        };

        queue.Enqueue(id);
        await WaitUntil(
            () =>
            {
                lock (observed)
                {
                    return observed.Contains((MeetingStatus.Done, 2));
                }
            },
            "change event for Done");

        lock (observed)
        {
            CollectionAssert.IsSubsetOf(
                new[]
                {
                    (MeetingStatus.Transcribing, 1),
                    (MeetingStatus.Transcribing, 2),
                    (MeetingStatus.Summarizing, 2),
                    (MeetingStatus.Done, 2),
                },
                observed);
        }
    }

    [TestMethod]
    public async Task CancelledMeetingIsNotPickedUpAgainUntilItIsEnqueued()
    {
        var lists = 0;
        var queue = await StartQueueAsync(queueMeetings: new HookedMeetings(Meetings, () => Interlocked.Increment(ref lists)));
        // The loop has looked at the (empty) list once and waits; a first look after the meetings were added would process the cancelled one.
        await WaitUntil(() => Volatile.Read(ref lists) >= 2, "the loop to run once");
        var cancelled = AddMeeting(Start, Me(1000, 2000));
        var wanted = AddMeeting(Start.AddHours(1), Me(1000, 2000));
        await queue.CancelAsync(cancelled);
        AnswerTranscription("Eins");
        AnswerSummary("ok");

        queue.Enqueue(wanted);
        await WaitForStatus(wanted, MeetingStatus.Done);

        Assert.AreEqual(MeetingStatus.Queued, Meeting(cancelled).Status);
        Assert.AreEqual(1, TranscriptionRequests.Count());
        AnswerTranscription("Zwei");
        AnswerSummary("ok");
        queue.Enqueue(cancelled);
        await WaitForStatus(cancelled, MeetingStatus.Done);
    }

    [TestMethod]
    public async Task StartKeepsTheAudioFolderOfARecordingThatBeginsWhileTheMeetingsAreRead()
    {
        var created = Path.Combine(Profile.Folder, "audio", "777");
        var meetings = new HookedMeetings(Meetings, () => Directory.CreateDirectory(created));

        await StartQueueAsync(queueMeetings: meetings);

        Assert.IsTrue(Directory.Exists(created));
    }

    [TestMethod]
    public async Task RecoveryFailingWithAnyErrorFailsOnlyThatMeeting()
    {
        var interrupted = AddMeeting(Start, Me(1000, 2000));
        Meetings.SetStatus(interrupted, MeetingStatus.Transcribing);
        var meetings = new HookedMeetings(Meetings, () => { }, status =>
        {
            if (status == MeetingStatus.Queued)
            {
                throw new InvalidOperationException("database busy");
            }
        });

        await StartQueueAsync(queueMeetings: meetings);

        Assert.AreEqual(MeetingStatus.Failed, Meeting(interrupted).Status);
        Assert.AreEqual(ProcessingError.Unknown, Meeting(interrupted).Error);
    }

    [TestMethod]
    public async Task CancelledMeetingThatNoLongerExistsDoesNotBlockAReusedId()
    {
        var lists = 0;
        var meetings = new HookedMeetings(Meetings, () => Interlocked.Increment(ref lists));
        var cancelled = AddMeeting(Start, Me(1000, 2000));
        Meetings.SetStatus(cancelled, MeetingStatus.Done);
        var queue = await StartQueueAsync(queueMeetings: meetings);
        await WaitUntil(() => Volatile.Read(ref lists) >= 2, "the loop to run once");
        await queue.CancelAsync(cancelled);
        Meetings.Delete(cancelled);
        var before = Volatile.Read(ref lists);
        ApiKeys.Set("sk-other");
        // Once for the changed key, once for the loop that was woken (its marks are cleaned before it lists).
        await WaitUntil(() => Volatile.Read(ref lists) >= before + 2, "the loop to run again");

        var reused = AddMeeting(Start, Me(1000, 2000));
        AnswerTranscription("Eins");
        AnswerSummary("ok");
        ApiKeys.Set("sk-again");

        Assert.AreEqual(cancelled, reused);
        await WaitForStatus(reused, MeetingStatus.Done);
    }
}

/// <summary>Runs <paramref name="onList"/> when the meetings are listed, like a recording that starts at that moment.</summary>
internal sealed class HookedMeetings(IMeetingRepository inner, Action onList, Action<MeetingStatus>? onSetStatus = null) : IMeetingRepository
{
    public long Create(string title, DateTimeOffset startedAt) => inner.Create(title, startedAt);

    public Meeting? Get(long id) => inner.Get(id);

    public IReadOnlyList<Meeting> List()
    {
        onList();
        return inner.List();
    }

    public bool SetTitle(long id, string title) => inner.SetTitle(id, title);

    public void SetDuration(long id, long durationMs) => inner.SetDuration(id, durationMs);

    public void SetStatus(long id, MeetingStatus status, ProcessingError? error = null)
    {
        onSetStatus?.Invoke(status);
        inner.SetStatus(id, status, error);
    }

    public void SetSummary(long id, string? summary, bool edited = false) => inner.SetSummary(id, summary, edited);

    public void SetRetry(long id, int attempt, DateTimeOffset? nextAttemptAt) => inner.SetRetry(id, attempt, nextAttemptAt);

    public void MarkDone(long id, DateTimeOffset processedAt) => inner.MarkDone(id, processedAt);

    public void MarkAudioDeleted(long id, DateTimeOffset deletedAt) => inner.MarkAudioDeleted(id, deletedAt);

    public void Delete(long id) => inner.Delete(id);
}
