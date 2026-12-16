using MeetingNotes.Core.Teams;

namespace MeetingNotes.Tests.Teams;

[TestClass]
public sealed class ParticipantCollectorTests : MeetingWatcherTestBase
{
    private readonly ActiveSpeakerLog _log = new();
    private ParticipantCollector _collector = null!;

    [TestInitialize]
    public void CreateCollector()
    {
        _collector = new ParticipantCollector(Service, Watcher, Participants, _log);
        Watcher.Start();
    }

    [TestMethod]
    public async Task NamesOverTheWholeRecordingAreStoredOnceEach()
    {
        await Service.StartAsync();

        Probe(2, null, "Anna", "Ben");
        Probe(4, null, "Anna", "Ben", "Clara");
        Probe(6, null, "Ben");

        CollectionAssert.AreEqual(new[] { "Anna", "Ben", "Clara" }, Participants.GetByMeeting(Service.Current!.MeetingId).ToArray());
    }

    [TestMethod]
    public async Task NothingIsStoredWithoutARunningRecording()
    {
        Probe(2, null, "Anna");
        await Service.StartAsync();

        Assert.IsEmpty(Participants.GetByMeeting(Service.Current!.MeetingId));
    }

    [TestMethod]
    public async Task NoSnapshotOrNoParticipantsLeavesTheListAsItIs()
    {
        await Service.StartAsync();
        var meeting = Service.Current!.MeetingId;
        Probe(2, null, "Anna");
        Probe(4, null);

        // No snapshot means the meeting ended, which also stops the recording.
        Teams.Snapshot = null;
        Wait(2);

        CollectionAssert.AreEqual(new[] { "Anna" }, Participants.GetByMeeting(meeting).ToArray());
    }

    [TestMethod]
    public async Task NameRemovedByHandDoesNotComeBackWhileTeamsStillReportsIt()
    {
        await Service.StartAsync();
        var meeting = Service.Current!.MeetingId;
        Probe(2, null, "Anna", "Clara");

        Participants.Remove(meeting, "Clara");
        Probe(4, null, "Anna", "Clara");

        CollectionAssert.AreEqual(new[] { "Anna" }, Participants.GetByMeeting(meeting).ToArray());
    }

    [TestMethod]
    public async Task AddedRaisesChangedOnlyForNewNames()
    {
        var changes = 0;
        _collector.Changed += (_, _) => changes++;
        await Service.StartAsync();

        Probe(2, null, "Anna");
        Probe(4, null, "Anna");
        Probe(6, null, "Anna", "Ben");

        Assert.AreEqual(2, changes);
    }

    [TestMethod]
    public async Task ActiveSpeakerOfTheRecordingGoesToTheLogOnTheRecordingTimeline()
    {
        await Service.StartAsync();
        var meeting = Service.Current!.MeetingId;

        Probe(11, "Anna");
        Probe(13, "Anna");
        Probe(15, "Ben");

        Assert.AreEqual("Anna", _log.Majority(meeting, 10_000, 20_000));
        Assert.IsNull(_log.Majority(meeting, 0, 10_000));
    }
}
