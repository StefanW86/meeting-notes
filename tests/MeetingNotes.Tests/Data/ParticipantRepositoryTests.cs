namespace MeetingNotes.Tests.Data;

[TestClass]
public sealed class ParticipantRepositoryTests : DataTestBase
{
    [TestMethod]
    public void AddRejectsBlankAndDuplicateNamesAndListIsSorted()
    {
        var meeting = Meetings.Create("Eins", Day1);

        Assert.IsTrue(Participants.Add(meeting, "Ben"));
        Assert.IsTrue(Participants.Add(meeting, "Anna"));
        Assert.IsFalse(Participants.Add(meeting, " anna "));
        Assert.IsFalse(Participants.Add(meeting, "  "));

        CollectionAssert.AreEqual(new[] { "Anna", "Ben" }, Participants.GetByMeeting(meeting).ToArray());
    }

    [TestMethod]
    public void NamesDifferingOnlyInNonAsciiCaseAreTheSameParticipant()
    {
        var meeting = Meetings.Create("Eins", Day1);

        Assert.IsTrue(Participants.Add(meeting, "Özlem"));
        Assert.IsFalse(Participants.Add(meeting, " özlem "));

        Participants.Remove(meeting, "ÖZLEM");
        Assert.AreEqual(0, Participants.GetByMeeting(meeting).Count);
    }

    [TestMethod]
    public void RemoveDeletesTheName()
    {
        var meeting = Meetings.Create("Eins", Day1);
        Participants.Add(meeting, "Anna");

        Participants.Remove(meeting, "ANNA");

        Assert.AreEqual(0, Participants.GetByMeeting(meeting).Count);
    }
}
