using MeetingNotes.Core.Data;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.Speakers;
using MeetingNotes.Tests.Data;

namespace MeetingNotes.Tests.Speakers;

[TestClass]
public sealed class SpeakerAssignerTests : DataTestBase
{
    private static readonly float[] VoiceA = [1f, 0f];
    private static readonly float[] VoiceAAgain = [0.9f, 0.1f];
    private static readonly float[] VoiceB = [0f, 1f];
    private static readonly short[] Pcm = new short[24000];

    private readonly FakeEmbedder _embedder = new();

    private SettingsStore _settings = null!;
    private SpeakerAssigner _assigner = null!;

    [TestInitialize]
    public void CreateAssigner()
    {
        _settings = new SettingsStore(Db);
        _assigner = new SpeakerAssigner(Speakers, Persons, Segments, _embedder, _settings);
    }

    [TestMethod]
    public void SimilarVoiceKeepsTheSpeakerAndOtherVoiceGetsTheNextNumber()
    {
        var meeting = Meetings.Create("Eins", Day1);

        var first = Assign(meeting, Track.Others, VoiceA);
        var second = Assign(meeting, Track.Others, VoiceAAgain);
        var third = Assign(meeting, Track.Others, VoiceB);

        Assert.AreEqual(1, first!.Number);
        Assert.AreEqual(1, second!.Number);
        Assert.AreEqual(2, third!.Number);
        var stored = Speakers.GetByMeeting(meeting);
        CollectionAssert.AreEqual(new[] { 2, 1 }, stored.Select(speaker => speaker.SampleCount).ToArray());
        CollectionAssert.AreEqual(new long?[] { first.Id, second.Id, third.Id }, Segments.GetByMeeting(meeting).Select(segment => segment.SpeakerId).ToArray());
    }

    [TestMethod]
    public void KnownPersonIsRecognisedInANewMeetingWithoutStoringAnotherVoiceprint()
    {
        var anna = Persons.Create("Anna");
        var earlier = Speakers.Create(Meetings.Create("Alt", Day1), null, VoiceA);
        Speakers.Assign(earlier.Id, anna);
        var meeting = Meetings.Create("Neu", Day1);

        var speaker = Assign(meeting, Track.Others, VoiceAAgain);
        var again = Assign(meeting, Track.Others, VoiceAAgain);

        Assert.AreEqual(anna, speaker!.PersonId);
        Assert.AreEqual(speaker.Id, again!.Id);
        Assert.HasCount(1, Speakers.GetByMeeting(meeting));
        Assert.HasCount(1, Persons.GetVoiceprints());
    }

    [TestMethod]
    public void SegmentWithoutVoiceprintHasNoSpeaker()
    {
        var meeting = Meetings.Create("Eins", Day1);

        var speaker = Assign(meeting, Track.Others, null);

        Assert.IsNull(speaker);
        Assert.IsEmpty(Speakers.GetByMeeting(meeting));
        Assert.IsNull(Segments.GetByMeeting(meeting).Single().SpeakerId);
    }

    [TestMethod]
    public void SegmentOfTheTrackMeIsNotEmbedded()
    {
        var meeting = Meetings.Create("Eins", Day1);

        var speaker = Assign(meeting, Track.Me, VoiceA);

        Assert.IsNull(speaker);
        Assert.AreEqual(0, _embedder.Calls);
    }

    [TestMethod]
    public void SwitchedOffRecognitionEmbedsNothingAndCreatesNoSpeaker()
    {
        _settings.VoiceRecognition = false;
        var meeting = Meetings.Create("Eins", Day1);

        var speaker = Assign(meeting, Track.Others, VoiceA);

        Assert.IsNull(speaker);
        Assert.AreEqual(0, _embedder.Calls);
        Assert.IsEmpty(Speakers.GetByMeeting(meeting));
    }

    private MeetingSpeaker? Assign(long meeting, Track track, float[]? voice)
    {
        _embedder.Answers.Enqueue(voice);
        var segment = Segments.Add(meeting, [new Segment(0, meeting, track, 0, 2000, null)]).Single();
        return _assigner.Assign(meeting, segment, Pcm);
    }
}
