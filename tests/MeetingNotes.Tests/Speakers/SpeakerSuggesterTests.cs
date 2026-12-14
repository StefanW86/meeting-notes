using MeetingNotes.Core.Model;
using MeetingNotes.Core.Speakers;
using MeetingNotes.Core.Teams;
using MeetingNotes.Tests.Data;

namespace MeetingNotes.Tests.Speakers;

[TestClass]
public sealed class SpeakerSuggesterTests : DataTestBase
{
    private readonly ActiveSpeakerLog _log = new();

    private SpeakerSuggester _suggester = null!;
    private long _meeting;

    [TestInitialize]
    public void CreateSuggester()
    {
        _suggester = new SpeakerSuggester(Speakers, _log);
        _meeting = Meetings.Create("Eins", Day1);
        _log.Start(_meeting);
    }

    [TestMethod]
    public void NameShownDuringMostOfTheSectionBecomesTheSuggestionAndLaterSectionsKeepIt()
    {
        var speaker = Speakers.Create(_meeting, null, null);
        Show(10, 20, "Anna");
        _suggester.Suggest(Section(10_000, 20_000), speaker);
        Show(30, 40, "Ben");

        _suggester.Suggest(Section(30_000, 40_000), Speakers.GetByMeeting(_meeting).Single());

        Assert.AreEqual("Anna", SuggestionOf(speaker));
    }

    [TestMethod]
    public void SpeakerWithAPersonGetsNoSuggestion()
    {
        var speaker = Speakers.Create(_meeting, null, null);
        Speakers.Assign(speaker.Id, Persons.Create("Clara"));
        Show(10, 20, "Anna");

        _suggester.Suggest(Section(10_000, 20_000), Speakers.GetByMeeting(_meeting).Single());

        Assert.IsNull(SuggestionOf(speaker));
    }

    [TestMethod]
    public void SectionWithoutSpeakerChangesNothing()
    {
        Show(10, 20, "Anna");

        _suggester.Suggest(Section(10_000, 20_000), null);

        Assert.IsEmpty(Speakers.GetByMeeting(_meeting));
    }

    [TestMethod]
    public void NoMajorityGivesNoSuggestion()
    {
        var speaker = Speakers.Create(_meeting, null, null);

        _suggester.Suggest(Section(10_000, 20_000), speaker);

        Assert.IsNull(SuggestionOf(speaker));
    }

    private void Show(int fromSecond, int toSecond, string name)
    {
        for (var second = fromSecond + 1; second < toSecond; second += 2)
        {
            _log.Add(TimeSpan.FromSeconds(second), name);
        }
    }

    private Segment Section(int startMs, int endMs) => new(1, _meeting, Track.Others, startMs, endMs, null);

    private string? SuggestionOf(MeetingSpeaker speaker) => Speakers.GetByMeeting(_meeting).Single(candidate => candidate.Id == speaker.Id).SuggestedName;
}
