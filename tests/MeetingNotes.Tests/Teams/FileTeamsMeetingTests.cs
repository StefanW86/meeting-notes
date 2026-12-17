using MeetingNotes.Platform.Teams;
using MeetingNotes.TestSupport;

namespace MeetingNotes.Tests.Teams;

[TestClass]
public sealed class FileTeamsMeetingTests
{
    [TestMethod]
    public void MissingFileIsNoMeeting()
    {
        using var profile = TestProfile.Create();

        Assert.IsNull(new FileTeamsMeeting(TeamsFile.PathOf(profile)).Read(true));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("{\"inMeeting\":tru")]
    [DataRow("{\"inMeeting\":false,\"participants\":[\"Anna Beispiel\"]}")]
    public void EmptyBrokenOrEndedFileIsNoMeeting(string content)
    {
        using var profile = TestProfile.Create();
        File.WriteAllText(TeamsFile.PathOf(profile), content);

        Assert.IsNull(new FileTeamsMeeting(TeamsFile.PathOf(profile)).Read(true));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    [DataRow(null)]
    public void FileGivesWhetherTheMicrophoneIsMuted(bool? muted)
    {
        using var profile = TestProfile.Create();
        TeamsFile.Write(profile, inMeeting: true, microphoneMuted: muted);

        Assert.AreEqual(muted, new FileTeamsMeeting(TeamsFile.PathOf(profile)).Read(true)!.MicrophoneMuted);
    }

    [TestMethod]
    public void ValidFileGivesParticipantsAndSpeaker()
    {
        using var profile = TestProfile.Create();
        File.WriteAllText(
            TeamsFile.PathOf(profile),
            "{\"inMeeting\":true,\"participants\":[\"Anna Beispiel\",\"Ben Muster\"],\"activeSpeaker\":\"Anna Beispiel\"}");

        var snapshot = new FileTeamsMeeting(TeamsFile.PathOf(profile)).Read(true);

        Assert.IsNotNull(snapshot);
        CollectionAssert.AreEqual(new[] { "Anna Beispiel", "Ben Muster" }, snapshot.Participants.ToArray());
        Assert.AreEqual("Anna Beispiel", snapshot.ActiveSpeaker);
    }

    [TestMethod]
    public void WrittenByTheTestHelperIsReadBack()
    {
        using var profile = TestProfile.Create();
        TeamsFile.Write(profile, inMeeting: true, ["Anna Beispiel"], "Anna Beispiel");

        var snapshot = new FileTeamsMeeting(TeamsFile.PathOf(profile)).Read(true);

        Assert.IsNotNull(snapshot);
        Assert.AreEqual("Anna Beispiel", Assert.ContainsSingle(snapshot.Participants));
        Assert.AreEqual("Anna Beispiel", snapshot.ActiveSpeaker);
    }

    [TestMethod]
    public void MeetingWithoutDetailsHasNoParticipantsAndNoSpeaker()
    {
        using var profile = TestProfile.Create();
        File.WriteAllText(TeamsFile.PathOf(profile), "{\"inMeeting\":true}");

        var snapshot = new FileTeamsMeeting(TeamsFile.PathOf(profile)).Read(true);

        Assert.IsNotNull(snapshot);
        Assert.IsEmpty(snapshot.Participants);
        Assert.IsNull(snapshot.ActiveSpeaker);
    }
}
