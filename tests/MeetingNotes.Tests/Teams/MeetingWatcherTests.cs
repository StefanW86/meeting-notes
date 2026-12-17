using MeetingNotes.Core.Navigation;
using MeetingNotes.Core.Recording;
using MeetingNotes.Core.Teams;

namespace MeetingNotes.Tests.Teams;

[TestClass]
public sealed class MeetingWatcherTests : MeetingWatcherTestBase
{
    [TestMethod]
    public async Task MutingInTeamsMutesTheOwnTrackUntilTeamsShowsItUnmuted()
    {
        Teams.InMeeting = true;
        Watcher.Start();
        await Service.StartAsync();

        Teams.Snapshot = new TeamsMeetingSnapshot([], null, MicrophoneMuted: true);
        Wait(2);
        Assert.IsTrue(Session.MicrophoneMuted);
        Assert.IsTrue(Service.MicrophoneMuted);

        Teams.Snapshot = new TeamsMeetingSnapshot([], null, MicrophoneMuted: null);
        Wait(2);
        Assert.IsTrue(Session.MicrophoneMuted, "A read without the meeting controls changed the state.");

        Teams.Snapshot = new TeamsMeetingSnapshot([], null, MicrophoneMuted: false);
        Wait(2);
        Assert.IsFalse(Session.MicrophoneMuted);
        Assert.IsFalse(Service.MicrophoneMuted);
    }

    [TestMethod]
    public void BeginningMeetingIsAnnouncedOnce()
    {
        Watcher.Start();
        Wait(2);
        Teams.InMeeting = true;
        Wait(2);
        Wait(2);

        Assert.AreEqual(1, Notifications.MeetingStartedShown);
    }

    [TestMethod]
    public void AnnouncementGoesWhenTheMeetingEndsWithoutRecording()
    {
        Watcher.Start();
        Teams.InMeeting = true;
        Wait(2);

        Teams.InMeeting = false;
        Wait(2);

        CollectionAssert.AreEqual(new[] { "ShowMeetingStarted", "Clear" }, Notifications.Calls.ToArray());
    }

    [TestMethod]
    public void MeetingRunningAtStartIsAnnounced()
    {
        Teams.InMeeting = true;

        Watcher.Start();
        Wait(4);

        Assert.AreEqual(1, Notifications.MeetingStartedShown);
    }

    [TestMethod]
    public void EachNewMeetingIsAnnounced()
    {
        Teams.InMeeting = true;
        Watcher.Start();
        Teams.InMeeting = false;
        Wait(2);
        Teams.InMeeting = true;
        Wait(2);

        Assert.AreEqual(2, Notifications.MeetingStartedShown);
    }

    [TestMethod]
    public void SnapshotReadReportsEveryResult()
    {
        var read = new List<bool>();
        Watcher.SnapshotRead += (_, snapshot) => read.Add(snapshot is not null);
        Watcher.Start();
        Teams.InMeeting = true;
        Wait(2);

        CollectionAssert.AreEqual(new[] { false, true }, read);
    }

    [TestMethod]
    public async Task MeetingDuringRecordingIsNotAnnounced()
    {
        Watcher.Start();
        await Service.StartAsync();

        Teams.InMeeting = true;
        Wait(2);

        Assert.AreEqual(0, Notifications.MeetingStartedShown);
    }

    [TestMethod]
    public void NoRecordingWithoutClick()
    {
        Teams.InMeeting = true;
        Watcher.Start();
        Wait(60);

        Assert.IsFalse(Service.IsRecording);
    }

    [TestMethod]
    public void StartButtonRecordsAndShowsTheRecordingView()
    {
        Teams.InMeeting = true;
        Watcher.Start();

        Notifications.ClickStart();

        Assert.IsTrue(Service.IsRecording);
        CollectionAssert.Contains(Shell.Calls, "ShowWindow");
        Assert.AreEqual(NavigationTarget.Recording, Navigation.Visited.Last().Target);
    }

    [TestMethod]
    public void FailedStartShowsTheDialog()
    {
        Locator.ProcessId = null;
        Teams.InMeeting = true;
        Watcher.Start();

        Notifications.ClickStart();

        Assert.AreEqual(RecordingStartResult.TargetProcessNotFound, Assert.ContainsSingle(Dialogs.Shown));
        Assert.IsFalse(Service.IsRecording);
    }

    [TestMethod]
    public async Task EndedMeetingStopsTheRecordingAtOnce()
    {
        Watcher.Start();
        await Service.StartAsync();
        Teams.InMeeting = true;
        Wait(2);
        Notifications.Calls.Clear();

        Teams.InMeeting = false;
        Wait(2);

        Assert.IsFalse(Service.IsRecording);
        Assert.IsEmpty(Notifications.Calls);
        Assert.AreEqual(NavigationTarget.Meeting, Navigation.Visited.Last().Target);
    }

    [TestMethod]
    public async Task MeetingRunningAtManualStartCountsForTheAutomaticStop()
    {
        Teams.InMeeting = true;
        Watcher.Start();
        await Service.StartAsync();
        Wait(2);

        Teams.InMeeting = false;
        Wait(2);

        Assert.IsFalse(Service.IsRecording);
    }

    [TestMethod]
    public async Task RecordingWithoutMeetingNeverStopsByItself()
    {
        Watcher.Start();
        await Service.StartAsync();

        Wait(600);

        Assert.IsTrue(Service.IsRecording);
    }

    [TestMethod]
    public async Task DetectionOffNeitherAnnouncesNorStops()
    {
        Settings.MeetingDetection = false;
        Watcher.Start();
        Teams.InMeeting = true;
        Wait(2);
        Assert.AreEqual(0, Notifications.MeetingStartedShown);

        await Service.StartAsync();
        Wait(2);
        Teams.InMeeting = false;
        Wait(40);

        Assert.IsTrue(Service.IsRecording);
    }

    [TestMethod]
    public void FailingReadOfTeamsDoesNotEndThePollingLoop()
    {
        Watcher.Start();
        Teams.Failure = new InvalidOperationException();
        Wait(2);
        Teams.Failure = null;
        Teams.InMeeting = true;
        Wait(2);

        Assert.AreEqual(1, Notifications.MeetingStartedShown);
    }

    [TestMethod]
    public void FailingSubscriberDoesNotEndThePollingLoopNorTheDetection()
    {
        Watcher.SnapshotRead += (_, _) => throw new InvalidOperationException();
        Watcher.Start();
        Teams.InMeeting = true;
        Wait(4);

        Assert.AreEqual(1, Notifications.MeetingStartedShown);
        Assert.IsGreaterThan(2, Teams.Reads.Count);
    }

    [TestMethod]
    public void DetectionOffReadsNothingFromTeamsAndSwitchingItOnTakesEffectWithoutRestart()
    {
        Settings.MeetingDetection = false;
        Watcher.Start();
        Wait(4);
        Assert.IsEmpty(Teams.Reads);

        Settings.MeetingDetection = true;
        Teams.InMeeting = true;
        Wait(2);
        Assert.IsNotEmpty(Teams.Reads);
        Assert.AreEqual(1, Notifications.MeetingStartedShown);

        Settings.MeetingDetection = false;
        Teams.Reads.Clear();
        Wait(4);
        Assert.IsEmpty(Teams.Reads);
    }

    [TestMethod]
    public async Task TheTeamsWindowIsReadOnlyWhileRecording()
    {
        Teams.InMeeting = true;
        Watcher.Start();
        Wait(2);
        CollectionAssert.DoesNotContain(Teams.Reads, true);

        await Service.StartAsync();
        Wait(2);

        Assert.IsTrue(Teams.Reads[^1]);
    }
}
