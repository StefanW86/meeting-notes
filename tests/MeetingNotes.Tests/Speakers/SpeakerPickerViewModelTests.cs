using MeetingNotes.Core.Meetings;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.Speakers;
using MeetingNotes.Tests.Data;
using MeetingNotes.Tests.Meetings;

namespace MeetingNotes.Tests.Speakers;

[TestClass]
public sealed class SpeakerPickerViewModelTests : DataTestBase
{
    private static readonly float[] VoiceA = [1f, 0f];
    private static readonly float[] VoiceB = [0f, 1f];

    [TestMethod]
    public void NameAssignsAllSectionsOfTheSpeakerToANewPersonWithItsVoiceprint()
    {
        var meeting = MeetingWithSections(3);
        var speaker = SpeakerSaying(meeting, VoiceA, 0, 1, 2);
        var picker = Open(meeting, 0);
        var assigned = 0;
        picker.Assigned += (_, _) => assigned++;

        picker.Name = "Anna";
        picker.AssignCommand.Execute(null);

        Assert.AreEqual(1, assigned);
        CollectionAssert.AreEqual(new[] { "Anna", "Anna", "Anna" }, Names(meeting));
        var anna = Persons.FindByName("Anna")!;
        Assert.AreEqual(anna.Id, Speakers.GetByMeeting(meeting).Single(s => s.Id == speaker.Id).PersonId);
        Assert.AreEqual(anna.Id, Persons.GetVoiceprints().Single().PersonId);
    }

    [TestMethod]
    public void NameOfAnExistingPersonIgnoresCaseAndSurroundingSpaces()
    {
        var meeting = MeetingWithSections(2);
        SpeakerSaying(meeting, VoiceA, 0);
        var second = SpeakerSaying(meeting, VoiceB, 1);
        var first = Open(meeting, 0);
        first.Name = "Anna";
        first.AssignCommand.Execute(null);

        var picker = Open(meeting, 1);
        picker.Name = " anna ";
        picker.AssignCommand.Execute(null);

        Assert.HasCount(1, Persons.GetAll());
        Assert.AreEqual(Persons.FindByName("Anna")!.Id, Speakers.GetByMeeting(meeting).Single(s => s.Id == second.Id).PersonId);
    }

    [TestMethod]
    public void BlankNameSetsTheErrorAndStoresNothing()
    {
        var meeting = MeetingWithSections(1);
        SpeakerSaying(meeting, VoiceA, 0);
        var picker = Open(meeting, 0);
        var assigned = 0;
        picker.Assigned += (_, _) => assigned++;

        picker.Name = "   ";
        picker.AssignCommand.Execute(null);

        Assert.AreEqual("Bitte einen Namen eingeben.", picker.Error);
        Assert.AreEqual(0, assigned);
        Assert.IsEmpty(Persons.GetAll());
        Assert.IsNull(Speakers.GetByMeeting(meeting).Single().PersonId);
    }

    [TestMethod]
    public void ANamedSpeakerKeepsItsNameWhenOneSectionGetsAnother()
    {
        var meeting = MeetingWithSections(3);
        var speaker = SpeakerSaying(meeting, VoiceA, 0, 1, 2);
        Speakers.Assign(speaker.Id, Persons.Create("Anna"));
        var picker = Open(meeting, 1);
        Assert.IsTrue(picker.CanUnassign);

        picker.Name = "Ben";
        picker.AssignCommand.Execute(null);

        CollectionAssert.AreEqual(new[] { "Anna", "Ben", "Anna" }, Names(meeting));
        Assert.AreEqual(Persons.FindByName("Anna")!.Id, Persons.GetVoiceprints().Single().PersonId);

        var again = Open(meeting, 2);
        again.Name = "Ben";
        again.AssignCommand.Execute(null);

        CollectionAssert.AreEqual(new[] { "Anna", "Ben", "Ben" }, Names(meeting));
        Assert.HasCount(2, Speakers.GetByMeeting(meeting));
    }

    [TestMethod]
    public void UnassigningRemovesTheNameOfAllSectionsAndTheVoiceprint()
    {
        var meeting = MeetingWithSections(2);
        var speaker = SpeakerSaying(meeting, VoiceA, 0, 1);
        Speakers.Assign(speaker.Id, Persons.Create("Anna"));

        Open(meeting, 0).UnassignCommand.Execute(null);

        CollectionAssert.AreEqual(new[] { "Sprecher 1", "Sprecher 1" }, Names(meeting));
        Assert.IsEmpty(Persons.GetVoiceprints());
    }

    [TestMethod]
    public void SectionWithoutSpeakerIsAssignedAloneAndWithoutVoiceprint()
    {
        var meeting = MeetingWithSections(2);
        var picker = Open(meeting, 0);
        Assert.IsFalse(picker.CanUnassign);

        picker.Name = "Anna";
        picker.AssignCommand.Execute(null);

        CollectionAssert.AreEqual(new[] { "Anna", "Andere" }, Names(meeting));
        Assert.IsEmpty(Persons.GetVoiceprints());
    }

    [TestMethod]
    public void SuggestionsListParticipantsBeforeOtherPersonsAndFilterByWordStart()
    {
        var meeting = MeetingWithSections(1);
        Participants.Add(meeting, "Clara");
        Persons.Create("Anna");
        Persons.Create("Carl");
        Persons.Create("Clara");
        var picker = Open(meeting, 0);

        picker.Name = "c";

        CollectionAssert.AreEqual(new[] { "Clara", "Carl" }, picker.Suggestions.ToArray());
    }

    [TestMethod]
    public void SuggestionsAreFilledOnOpeningWithParticipantsBeforeOtherPersons()
    {
        var meeting = MeetingWithSections(1);
        Participants.Add(meeting, "Clara");
        Persons.Create("Anna");
        Persons.Create("Clara");

        var picker = Open(meeting, 0);

        CollectionAssert.AreEqual(new[] { "Clara", "Anna" }, picker.Suggestions.ToArray());
    }

    [TestMethod]
    public void UnassigningRaisesAssignedOnce()
    {
        var meeting = MeetingWithSections(1);
        Speakers.Assign(SpeakerSaying(meeting, VoiceA, 0).Id, Persons.Create("Anna"));
        var picker = Open(meeting, 0);
        var assigned = 0;
        picker.Assigned += (_, _) => assigned++;

        picker.UnassignCommand.Execute(null);

        Assert.AreEqual(1, assigned);
    }

    [TestMethod]
    public void UnassigningASectionWithoutSpeakerDoesNothing()
    {
        var meeting = MeetingWithSections(1);
        var picker = Open(meeting, 0);
        var assigned = 0;
        picker.Assigned += (_, _) => assigned++;

        picker.UnassignCommand.Execute(null);

        Assert.IsFalse(picker.CanUnassign);
        Assert.AreEqual(0, assigned);
        Assert.IsEmpty(Speakers.GetByMeeting(meeting));
    }

    [TestMethod]
    public void OnlySectionsOfOthersAreMarkedAsPickable()
    {
        var meeting = MeetingWithSegments("Eins", Day1, Seg(Track.Me, 0, "ich"), Seg(Track.Others, 2000, "sie"));

        var lines = Segments.GetByMeeting(meeting)
            .Select(segment => TranscriptLine.Of(segment, ResxStrings.Instance, [], []))
            .ToArray();

        CollectionAssert.AreEqual(new[] { true, false }, lines.Select(line => line.IsMe).ToArray());
    }

    private long MeetingWithSections(int count) =>
        MeetingWithSegments("Eins", Day1, [.. Enumerable.Range(0, count).Select(i => Seg(Track.Others, i * 2000, "t" + i))]);

    private MeetingSpeaker SpeakerSaying(long meeting, float[] voice, params int[] sections)
    {
        var speaker = Speakers.Create(meeting, null, voice);
        var segments = Segments.GetByMeeting(meeting);
        foreach (var section in sections)
        {
            Segments.SetSpeaker(segments[section].Id, speaker.Id);
        }

        return speaker;
    }

    private SpeakerPickerViewModel Open(long meeting, int section) =>
        new(meeting, Segments.GetByMeeting(meeting)[section].Id, Segments, Speakers, Persons, Participants, ResxStrings.Instance);

    private string[] Names(long meeting)
    {
        var speakers = Speakers.GetByMeeting(meeting);
        var persons = Persons.GetAll();
        return [.. Segments.GetByMeeting(meeting).Select(segment => SpeakerNames.Get(ResxStrings.Instance, segment, speakers, persons))];
    }
}
