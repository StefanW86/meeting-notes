using MeetingNotes.Platform.Teams;

namespace MeetingNotes.Tests.Teams;

[TestClass]
public sealed class TeamsWindowReaderTests
{
    private static UiNode Node(string type, string name, params UiNode[] children) => new(type, string.Empty, name, children);

    private static UiNode Window(params UiNode[] children) => Node("Window", "Teams", children);

    private static UiNode Roster(params UiNode[] items) => Node("List", "Teilnehmer", items);

    private static UiNode Tiles(params UiNode[] items) => Node("List", "Videogalerie", items);

    private static UiNode Item(string name) => Node("ListItem", name);

    [TestMethod]
    public void ReadsParticipantsAndActiveSpeakerFromTheRoster()
    {
        var window = Window(Node("Pane", "Meeting", Roster(Item("Anna Beispiel, Organisator, spricht"), Item("Ben Test (Gast), stummgeschaltet"))));

        var snapshot = TeamsWindowReader.Read([window]);

        CollectionAssert.AreEqual(new[] { "Anna Beispiel", "Ben Test" }, snapshot.Participants.ToArray());
        Assert.AreEqual("Anna Beispiel", snapshot.ActiveSpeaker);
    }

    [TestMethod]
    public void RecognizesTheEnglishUi()
    {
        var window = Window(Node("List", "Participants", Item("Anna Beispiel, Organizer, speaking"), Item("Ben Test (External), muted")));

        var snapshot = TeamsWindowReader.Read([window]);

        CollectionAssert.AreEqual(new[] { "Anna Beispiel", "Ben Test" }, snapshot.Participants.ToArray());
        Assert.AreEqual("Anna Beispiel", snapshot.ActiveSpeaker);
    }

    [TestMethod]
    public void IgnoresGroupHeadersInTheRoster()
    {
        var window = Window(Roster(Node("TreeItem", "Im Meeting (2)", Node("TreeItem", "Anna Beispiel"), Node("TreeItem", "Ben Test"))));

        CollectionAssert.AreEqual(new[] { "Anna Beispiel", "Ben Test" }, TeamsWindowReader.Read([window]).Participants.ToArray());
    }

    [TestMethod]
    public void FallsBackToTheTilesWithoutAnOpenRoster()
    {
        var window = Window(Tiles(Item("Anna Beispiel, spricht"), Item("Ben Test (Gast)")));

        var snapshot = TeamsWindowReader.Read([window]);

        CollectionAssert.AreEqual(new[] { "Anna Beispiel", "Ben Test" }, snapshot.Participants.ToArray());
        Assert.AreEqual("Anna Beispiel", snapshot.ActiveSpeaker);
    }

    [TestMethod]
    public void TakesTheSpeakerFromTheTilesWhenTheRosterShowsNone()
    {
        var window = Window(Roster(Item("Anna Beispiel"), Item("Ben Test")), Tiles(Item("Anna Beispiel"), Item("Ben Test, spricht")));

        var snapshot = TeamsWindowReader.Read([window]);

        CollectionAssert.AreEqual(new[] { "Anna Beispiel", "Ben Test" }, snapshot.Participants.ToArray());
        Assert.AreEqual("Ben Test", snapshot.ActiveSpeaker);
    }

    [TestMethod]
    public void HasNoSpeakerWhenNobodySpeaks()
    {
        var window = Window(Roster(Item("Anna Beispiel, Organisator"), Item("Ben Test, stummgeschaltet")));

        Assert.IsNull(TeamsWindowReader.Read([window]).ActiveSpeaker);
    }

    [TestMethod]
    public void ReturnsNothingWithoutAMeetingWindow()
    {
        var chat = Window(Node("List", "Chats", Item("Anna Beispiel, spricht")));

        var snapshot = TeamsWindowReader.Read([chat]);

        Assert.AreEqual(0, snapshot.Participants.Count);
        Assert.IsNull(snapshot.ActiveSpeaker);
    }

    [TestMethod]
    public void AdditionIsOnlyCutOffAsAWholeWord()
    {
        var window = Window(Roster(Item("Schmidt, Gastón, stummgeschaltet"), Item("Meyer, Mutedine"), Item("Wolf, Gast (extern), spricht")));

        var snapshot = TeamsWindowReader.Read([window]);

        CollectionAssert.AreEqual(new[] { "Schmidt, Gastón", "Meyer, Mutedine", "Wolf" }, snapshot.Participants.ToArray());
        Assert.AreEqual("Wolf", snapshot.ActiveSpeaker);
    }

    [TestMethod]
    public void KeepsACommaInsideTheNameAndStripsOnlyKnownAdditions()
    {
        var window = Window(Roster(Item("Beispiel, Anna, Gast, stummgeschaltet"), Item("Test, Ben, Organizer, speaking"), Item("Test, Carl")));

        var snapshot = TeamsWindowReader.Read([window]);

        CollectionAssert.AreEqual(new[] { "Beispiel, Anna", "Test, Ben", "Test, Carl" }, snapshot.Participants.ToArray());
        Assert.AreEqual("Test, Ben", snapshot.ActiveSpeaker);
    }
}
