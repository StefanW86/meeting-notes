using MeetingNotes.Core.Model;
using Microsoft.Data.Sqlite;

namespace MeetingNotes.Tests.Data;

[TestClass]
public sealed class PersonRepositoryTests : DataTestBase
{
    [TestMethod]
    public void NamesAreTrimmedAndComparedIgnoringCase()
    {
        var anna = Persons.Create("Anna");

        Assert.Throws<SqliteException>(() => Persons.Create(" anna "));
        Assert.AreEqual(anna, Persons.FindByName(" ANNA ")?.Id);
        Assert.AreEqual("Anna", Persons.FindByName("anna")?.Name);
        Assert.Throws<ArgumentException>(() => Persons.Create("  "));
    }

    [TestMethod]
    public void NamesDifferingOnlyInNonAsciiCaseAreTheSamePerson()
    {
        var oezlem = Persons.Create("Özlem");

        Assert.Throws<SqliteException>(() => Persons.Create("özlem"));
        Assert.AreEqual(oezlem, Persons.FindByName("ÖZLEM")?.Id);
        var other = Persons.Create("Åsa");
        Assert.IsFalse(Persons.Rename(other, "özlem"));
    }

    [TestMethod]
    public void MergeIntoItselfChangesNothing()
    {
        var anna = Persons.Create("Anna");
        var meeting = Meetings.Create("Eins", Day1);
        Assign(meeting, anna);

        Persons.Merge(anna, anna);

        Assert.IsNotNull(Persons.FindByName("Anna"));
        Assert.AreEqual(1, Persons.GetVoiceprints().Count);
        Assert.AreEqual(1, Persons.MeetingCount(anna));
    }

    [TestMethod]
    public void DeleteKeepsTheSegmentsOfTheSpeaker()
    {
        var anna = Persons.Create("Anna");
        var meeting = MeetingWithSegments("Eins", Day1, Seg(Track.Others, 0, "a"));
        var speaker = Assign(meeting, anna);
        var segment = Segments.GetByMeeting(meeting).Single();
        Segments.SetSpeaker(segment.Id, speaker.Id);

        Persons.Delete(anna);

        Assert.AreEqual(speaker.Id, Segments.GetByMeeting(meeting).Single().SpeakerId);
    }

    [TestMethod]
    public void RenameToBlankOrTakenNameFailsAndChangesNothing()
    {
        var anna = Persons.Create("Anna");
        Persons.Create("Ben");

        Assert.IsFalse(Persons.Rename(anna, "  "));
        Assert.IsFalse(Persons.Rename(anna, "ben"));
        Assert.IsTrue(Persons.Rename(anna, " ANNA "));

        CollectionAssert.AreEqual(new[] { "ANNA", "Ben" }, Persons.GetAll().Select(p => p.Name).ToArray());
    }

    [TestMethod]
    public void MergeMovesSpeakersAndVoiceprintsAndRemovesSource()
    {
        var anna = Persons.Create("Anna");
        var ben = Persons.Create("Ben");
        var m1 = Meetings.Create("Eins", Day1);
        var m2 = Meetings.Create("Zwei", Day1);
        Assign(m1, anna);
        Assign(m2, anna);
        Assign(m1, ben);

        Persons.Merge(anna, ben);

        Assert.AreEqual(3, Speakers.GetByMeeting(m1).Count(s => s.PersonId == ben) + Speakers.GetByMeeting(m2).Count(s => s.PersonId == ben));
        Assert.AreEqual(3, Persons.GetVoiceprints().Count(v => v.PersonId == ben));
        Assert.IsNull(Persons.FindByName("Anna"));
        Assert.AreEqual(2, Persons.MeetingCount(ben));
    }

    [TestMethod]
    public void DeleteRemovesVoiceprintsButKeepsSpeakersUnassigned()
    {
        var anna = Persons.Create("Anna");
        var meeting = Meetings.Create("Eins", Day1);
        var speaker = Assign(meeting, anna);

        Persons.Delete(anna);

        Assert.AreEqual(0, Persons.GetVoiceprints().Count);
        var kept = Speakers.GetByMeeting(meeting).Single();
        Assert.AreEqual(speaker.Id, kept.Id);
        Assert.IsNull(kept.PersonId);
        Assert.AreEqual(1, kept.Number);
    }

    [TestMethod]
    public void DeletingMeetingKeepsPersonAndVoiceprintButRemovesItsOwnData()
    {
        var anna = Persons.Create("Anna");
        var meeting = MeetingWithSegments("Eins", Day1, Seg(Track.Others, 0, "a"));
        Assign(meeting, anna);
        Participants.Add(meeting, "Ben");

        Meetings.Delete(meeting);

        Assert.IsNotNull(Persons.FindByName("Anna"));
        Assert.AreEqual(1, Persons.GetVoiceprints().Count);
        Assert.AreEqual(1L, Count("SELECT COUNT(*) FROM voiceprints WHERE meeting_speaker_id IS NULL"));
        Assert.AreEqual(0L, Count("SELECT COUNT(*) FROM segments") + Count("SELECT COUNT(*) FROM meeting_speakers") + Count("SELECT COUNT(*) FROM meeting_participants"));
    }

    private MeetingSpeaker Assign(long meetingId, long personId)
    {
        var speaker = Speakers.Create(meetingId, null, [1f, 0f]);
        Speakers.Assign(speaker.Id, personId);
        return speaker;
    }
}
