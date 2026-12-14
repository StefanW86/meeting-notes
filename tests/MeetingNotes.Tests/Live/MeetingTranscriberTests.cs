using MeetingNotes.Core.Live;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.OpenAi;
using MeetingNotes.Core.Segmentation;
using MeetingNotes.Tests.Processing;
using MeetingNotes.Tests.Segmentation;
using MeetingNotes.TestSupport;

namespace MeetingNotes.Tests.Live;

[TestClass]
public sealed class MeetingTranscriberTests : ProcessingTestBase
{
    private static readonly Segmenter SileroSegmenter = new(new SileroSpeechDetector());

    private int _changes;

    private MeetingTranscriber Transcriber => new(Segments, SileroSegmenter, new OpenAiClient(Stub.BaseUrl, ApiKeys, timeout: null), Profile.Folder);

    [TestMethod]
    public async Task OpenRoundTranscribesTheFinishedSentenceAndTheFinalRoundTheRest()
    {
        var id = AddSpeechMeeting(seconds: 5);
        AnswerTranscription("Eins");
        AnswerTranscription("Zwei");

        await AdvanceAsync(id, final: false);

        Assert.HasCount(1, Segments.GetByMeeting(id));
        Assert.AreEqual(1, TranscriptionRequests.Count());
        Assert.AreEqual(1, _changes);

        TestAudio.WriteFrom(SileroSpeechDetectorTests.SpeechSample, WavPath(id, Track.Others), 9);
        await AdvanceAsync(id, final: true);

        Assert.AreEqual(2, TranscriptionRequests.Count());
        Assert.AreEqual(2, _changes);
        var segments = Segments.GetByMeeting(id);
        CollectionAssert.AreEqual(new[] { "Eins", "Zwei" }, segments.Select(segment => segment.Text).ToArray());
        Assert.IsTrue(segments.All(segment => segment.Track == Track.Others));
    }

    [TestMethod]
    public async Task FailedTranscriptionKeepsTheFinishedTextAndTheNextRoundSendsOnlyTheRest()
    {
        var id = AddSpeechMeeting(seconds: 9);
        AnswerTranscription("Eins");
        Stub.Enqueue(Transcriptions, 500, "{}");

        await Assert.ThrowsExactlyAsync<OpenAiException>(() => AdvanceAsync(id, final: true));

        CollectionAssert.AreEqual(new[] { "Eins", null }, Texts(id));

        AnswerTranscription("Zwei");
        await AdvanceAsync(id, final: true);

        var requests = TranscriptionRequests.ToList();
        Assert.HasCount(3, requests);
        Assert.AreEqual(requests[1].FileSize, requests[2].FileSize);
        CollectionAssert.AreEqual(new[] { "Eins", "Zwei" }, Texts(id));
    }

    [TestMethod]
    public async Task ProcessingSendsOnlyTheOpenSegmentAndTheRestOfTheTrack()
    {
        var id = AddSpeechMeeting(seconds: 9);
        Meetings.SetDuration(id, 9000);
        Segments.Add(id, [new Segment(0, 0, Track.Others, 800, 4200, "Eins"), new Segment(0, 0, Track.Others, 5800, 8700, null)]);
        AnswerTranscription("Zwei");
        AnswerSummary("ok");

        await CreateProcessor(SileroSegmenter).ProcessAsync(id, () => { }, CancellationToken.None);

        Assert.AreEqual(WavSize(2900), TranscriptionRequests.Single().FileSize);
        CollectionAssert.AreEqual(new[] { "Eins", "Zwei" }, Texts(id));
    }

    [TestMethod]
    public async Task ProcessingAfterACrashContinuesTheTrackAfterTheStoredSegments()
    {
        var id = AddSpeechMeeting(seconds: 9.5);
        Segments.Add(id, [new Segment(0, 0, Track.Others, 800, 4200, "Eins")]);
        AnswerTranscription("Zwei");
        AnswerSummary("ok");

        await CreateProcessor(SileroSegmenter).ProcessAsync(id, () => { }, CancellationToken.None);

        var segments = Segments.GetByMeeting(id);
        Assert.HasCount(2, segments);
        Assert.IsTrue(segments[1].StartMs > 4200, $"starts at {segments[1].StartMs}");
        Assert.AreEqual(1, TranscriptionRequests.Count());
    }

    /// <summary>A recording meeting: silence on <see cref="Track.Me"/>, the German speech sample on <see cref="Track.Others"/>.</summary>
    private long AddSpeechMeeting(double seconds)
    {
        var id = Meetings.Create("Meeting", Start);
        Directory.CreateDirectory(AudioFolder(id));
        TestAudio.WriteWav(WavPath(id, Track.Me), (0, seconds));
        TestAudio.WriteFrom(SileroSpeechDetectorTests.SpeechSample, WavPath(id, Track.Others), seconds);
        return id;
    }

    private Task AdvanceAsync(long id, bool final) => Transcriber.AdvanceAsync(id, final, () => _changes++, CancellationToken.None);

    private string?[] Texts(long id) => [.. Segments.GetByMeeting(id).Select(segment => segment.Text)];
}
