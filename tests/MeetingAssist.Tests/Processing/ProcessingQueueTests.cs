using System.Text.Json;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.Segmentation;

namespace MeetingAssist.Tests.Processing;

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
}
