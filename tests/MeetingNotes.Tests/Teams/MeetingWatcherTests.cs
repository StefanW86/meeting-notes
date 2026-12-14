using MeetingNotes.Core.Navigation;
using MeetingNotes.Core.Recording;

namespace MeetingNotes.Tests.Teams;

[TestClass]
public sealed class MeetingWatcherTests : MeetingWatcherTestBase
{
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
    public async Task EndedMeetingStopsTheRecordingAfterThirtySeconds()
    {
        Watcher.Start();
        await Service.StartAsync();
        Teams.InMeeting = true;
        Wait(2);

        Teams.InMeeting = false;
        Wait(2);

        CollectionAssert.Contains(Notifications.Calls, "ShowStopCountdown(30)");
        Assert.IsTrue(Watcher.IsStopPending);
        Assert.AreEqual(TimeSpan.FromSeconds(30), Watcher.StopRemaining);

        Wait(28);
        Assert.IsTrue(Service.IsRecording);
        Assert.AreEqual(TimeSpan.FromSeconds(2), Watcher.StopRemaining);

        Notifications.Calls.Clear();
        Wait(2);
        Assert.IsFalse(Service.IsRecording);
        Assert.IsFalse(Watcher.IsStopPending);
        CollectionAssert.Contains(Notifications.Calls, "Clear");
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
        Wait(32);

        Assert.IsFalse(Service.IsRecording);
    }

    [TestMethod]
    public async Task ReturningMeetingEndsTheCountdownAndAnotherEndStartsANewOne()
    {
        Watcher.Start();
        await Service.StartAsync();
        Teams.InMeeting = true;
        Wait(2);
        Teams.InMeeting = false;
        Wait(2);
        Wait(10);

        Teams.InMeeting = true;
        Wait(2);
        Assert.IsFalse(Watcher.IsStopPending);
        Wait(60);
        Assert.IsTrue(Service.IsRecording);

        Notifications.Calls.Clear();
        Teams.InMeeting = false;
        Wait(2);
        CollectionAssert.Contains(Notifications.Calls, "ShowStopCountdown(30)");
        Wait(28);
        Assert.IsTrue(Service.IsRecording);
        Wait(2);
        Assert.IsFalse(Service.IsRecording);
        Assert.ContainsSingle(Meetings.List());
    }

    [TestMethod]
    public async Task ContinueButtonEndsAutomaticStopForThisRecordingOnly()
    {
        Watcher.Start();
        await Service.StartAsync();
        Teams.InMeeting = true;
        Wait(2);
        Teams.InMeeting = false;
        Wait(2);

        Notifications.ClickContinue();
        Assert.IsFalse(Watcher.IsStopPending);
        Wait(40);
        Assert.IsTrue(Service.IsRecording);

        Teams.InMeeting = true;
        Wait(2);
        Teams.InMeeting = false;
        Wait(40);
        Assert.IsTrue(Service.IsRecording);
        Assert.IsFalse(Watcher.IsStopPending);

        await Service.StopAsync();
        await Service.StartAsync();
        Teams.InMeeting = true;
        Wait(2);
        Teams.InMeeting = false;
        Wait(32);
        Assert.IsFalse(Service.IsRecording);
    }

    [TestMethod]
    public async Task ContinueRecordingEndsTheCountdown()
    {
        Watcher.Start();
        await Service.StartAsync();
        Teams.InMeeting = true;
        Wait(2);
        Teams.InMeeting = false;
        Wait(2);

        Watcher.ContinueRecording();
        Wait(40);

        Assert.IsTrue(Service.IsRecording);
        Assert.IsFalse(Watcher.IsStopPending);
    }

    [TestMethod]
    public async Task ManualStopDuringCountdownStopsOnce()
    {
        Watcher.Start();
        await Service.StartAsync();
        Teams.InMeeting = true;
        Wait(2);
        Teams.InMeeting = false;
        Wait(10);

        await Sidebar.StopCommand.ExecuteAsync(null);
        Assert.IsFalse(Watcher.IsStopPending);
        Wait(40);

        Assert.AreEqual(1, Session.StopCalls);
        Assert.ContainsSingle(Meetings.List());
    }

    [TestMethod]
    public async Task RecordingWithoutMeetingNeverStopsByItself()
    {
        Watcher.Start();
        await Service.StartAsync();

        Wait(600);

        Assert.IsTrue(Service.IsRecording);
        Assert.IsFalse(Watcher.IsStopPending);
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
        Assert.IsFalse(Watcher.IsStopPending);
    }

    [TestMethod]
    public async Task SwitchingDetectionOffDuringCountdownEndsItWithoutStop()
    {
        Watcher.Start();
        await Service.StartAsync();
        Teams.InMeeting = true;
        Wait(2);
        Teams.InMeeting = false;
        Wait(2);

        Settings.MeetingDetection = false;
        Wait(2);
        Assert.IsFalse(Watcher.IsStopPending);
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
