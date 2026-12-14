using MeetingNotes.Core.Live;
using MeetingNotes.Core.Meetings;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.OpenAi;
using MeetingNotes.Core.Segmentation;
using MeetingNotes.Core.Speakers;
using MeetingNotes.Tests.Meetings;
using MeetingNotes.Tests.Processing;
using MeetingNotes.Tests.Segmentation;
using MeetingNotes.TestSupport;
using NAudio.Wave;

namespace MeetingNotes.Tests.Live;

[TestClass]
public sealed class MeetingTranscriberTests : ProcessingTestBase
{
    private static readonly Segmenter SileroSegmenter = new(new SileroSpeechDetector());

    private int _changes;

    private MeetingTranscriber Transcriber => new(Segments, SileroSegmenter, new OpenAiClient(Stub.BaseUrl, ApiKeys, timeout: null), Assigner, Suggester, Profile.Folder);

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
    public async Task SpeakerWithoutPersonGetsTheNameTeamsShowedAsSuggestion()
    {
        var id = AddSpeechMeeting(seconds: 5);
        Embedder.Answers.Enqueue([1f, 0f]);
        AnswerTranscription("Eins");
        SpeakerLog.Start(id);
        for (var second = 0; second < 30; second++)
        {
            SpeakerLog.Add(TimeSpan.FromSeconds(second), "Anna");
        }

        await AdvanceAsync(id, final: false);

        Assert.AreEqual("Anna", Speakers.GetByMeeting(id).Single().SuggestedName);
    }

    [TestMethod]
    public async Task SegmentGetsItsSpeakerBeforeTranscriptionAndOnlyOnce()
    {
        var id = AddSpeechMeeting(seconds: 5);
        Embedder.Answers.Enqueue([1f, 0f]);
        Stub.Enqueue(Transcriptions, 500, "{}");

        await Assert.ThrowsExactlyAsync<OpenAiException>(() => AdvanceAsync(id, final: false));

        Assert.IsNotNull(Segments.GetByMeeting(id).Single().SpeakerId);

        AnswerTranscription("Eins");
        await AdvanceAsync(id, final: false);

        Assert.AreEqual(1, Embedder.Calls);
        Assert.AreEqual(1, Speakers.GetByMeeting(id).Single().SampleCount);
    }

    [TestMethod]
    public async Task RealVoicesOfTwoPeopleGiveTheSpeakersOneTwoOne()
    {
        var id = RealVoicesMeeting("sprecher-a1.wav", "sprecher-b1.wav", "sprecher-a2.wav");
        AnswerTranscription("Eins");
        AnswerTranscription("Zwei");
        AnswerTranscription("Drei");

        await TranscribeWithRealVoicesAsync(id);

        var numbers = Segments.GetByMeeting(id).Select(segment => Speakers.GetByMeeting(id).Single(speaker => speaker.Id == segment.SpeakerId).Number).ToArray();
        CollectionAssert.AreEqual(new[] { 1, 2, 1 }, numbers);
    }

    [TestMethod]
    public async Task AssignedVoiceIsRecognisedInALaterMeetingAndOtherVoicesAreNot()
    {
        var first = RealVoicesMeeting("sprecher-a1.wav");
        AnswerTranscription("Eins");
        await TranscribeWithRealVoicesAsync(first);
        var firstSegment = Segments.GetByMeeting(first).Single();
        var picker = new SpeakerPickerViewModel(first, firstSegment.Id, Segments, Speakers, Persons, Participants, ResxStrings.Instance) { Name = "Anna" };
        picker.AssignCommand.Execute(null);

        var second = RealVoicesMeeting("sprecher-a2.wav", "sprecher-b2.wav");
        AnswerTranscription("Zwei");
        AnswerTranscription("Drei");
        await TranscribeWithRealVoicesAsync(second);

        var names = Segments.GetByMeeting(second).Select(segment => SpeakerNames.Get(ResxStrings.Instance, segment, Speakers.GetByMeeting(second), Persons.GetAll())).ToArray();
        CollectionAssert.AreEqual(new[] { "Anna", "Sprecher 2" }, names);
        Assert.HasCount(1, Persons.GetVoiceprints());
    }

    private long RealVoicesMeeting(params string[] samples)
    {
        var id = Meetings.Create("Meeting", Start);
        Directory.CreateDirectory(AudioFolder(id));
        TestAudio.WriteWav(WavPath(id, Track.Me), (0, 20));
        WriteVoices(WavPath(id, Track.Others), samples);
        return id;
    }

    private async Task TranscribeWithRealVoicesAsync(long id)
    {
        using var embedder = new OnnxSpeakerEmbedder();
        var transcriber = new MeetingTranscriber(
            Segments, SileroSegmenter, new OpenAiClient(Stub.BaseUrl, ApiKeys, timeout: null), new SpeakerAssigner(Speakers, Persons, Segments, embedder, Settings), Suggester, Profile.Folder);
        await transcriber.AdvanceAsync(id, final: true, () => { }, CancellationToken.None);
    }

    /// <summary>The voice samples one after another, two seconds of silence after each.</summary>
    private static void WriteVoices(string path, params string[] samples)
    {
        using var writer = new WaveFileWriter(path, new WaveFormat(TestAudio.SampleRate, 16, 1));
        foreach (var sample in samples)
        {
            using var reader = new WaveFileReader(Path.Combine(AppContext.BaseDirectory, "Assets", sample));
            var pcm = new byte[reader.Length];
            reader.ReadExactly(pcm);
            writer.Write(pcm, 0, pcm.Length);
            writer.Write(TestAudio.Pcm(0, 2));
        }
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
