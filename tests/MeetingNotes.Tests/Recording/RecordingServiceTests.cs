using MeetingNotes.Core.Model;
using MeetingNotes.Core.Recording;

namespace MeetingNotes.Tests.Recording;

[TestClass]
public sealed class RecordingServiceTests : RecordingServiceTestBase
{
    [TestMethod]
    public async Task StartWithoutTargetProcessCreatesNoMeeting()
    {
        Locator.ProcessId = null;

        var result = await Service.StartAsync();

        Assert.AreEqual(RecordingStartResult.TargetProcessNotFound, result);
        Assert.IsFalse(Service.IsRecording);
        Assert.IsEmpty(Meetings.List());
    }

    [TestMethod]
    public async Task StartWithoutMicrophoneCreatesNoMeeting()
    {
        Recorder.FailWith = new MicrophoneNotFoundException();

        var result = await Service.StartAsync();

        Assert.AreEqual(RecordingStartResult.MicrophoneNotFound, result);
        Assert.IsFalse(Service.IsRecording);
        Assert.IsEmpty(Meetings.List());
    }

    [TestMethod]
    public async Task StartFailingWithAnyErrorRollsBackMeetingAndFolder()
    {
        Recorder.FailWith = new IOException("device busy");

        var result = await Service.StartAsync();

        Assert.AreEqual(RecordingStartResult.Failed, result);
        Assert.IsFalse(Service.IsRecording);
        Assert.IsEmpty(Meetings.List());
        Assert.IsFalse(Directory.Exists(Recorder.Folder));
        Recorder.FailWith = null;
        Assert.AreEqual(RecordingStartResult.Started, await Service.StartAsync());
    }

    [TestMethod]
    public async Task ActiveMeetingIdCoversTheStartAndEndsWithTheStopOrAFailedStart()
    {
        Recorder.StartGate = new TaskCompletionSource();
        Assert.IsNull(Service.ActiveMeetingId);

        var starting = Service.StartAsync();

        Assert.IsNotNull(Service.ActiveMeetingId);
        var id = Service.ActiveMeetingId.Value;
        Assert.AreEqual(id, Assert.ContainsSingle(Meetings.List()).Id);
        Recorder.StartGate.SetResult();
        await starting;
        Assert.AreEqual(id, Service.ActiveMeetingId);
        await Service.StopAsync();
        Assert.IsNull(Service.ActiveMeetingId);

        Recorder.FailWith = new IOException("device busy");
        await Service.StartAsync();
        Assert.IsNull(Service.ActiveMeetingId);
    }

    [TestMethod]
    public async Task StopFailingStillEndsTheRecordingAndRethrows()
    {
        var stopped = new List<long>();
        Service.RecordingStopped += (_, id) => stopped.Add(id);
        await Service.StartAsync();
        var id = Service.Current!.MeetingId;
        Session.StopFailWith = new IOException("disk full");

        await Assert.ThrowsExactlyAsync<IOException>(Service.StopAsync);

        Assert.IsFalse(Service.IsRecording);
        Assert.AreEqual(id, Assert.ContainsSingle(stopped));
        Assert.AreEqual(MeetingStatus.Failed, Meetings.Get(id)!.Status);
    }

    [TestMethod]
    public async Task SecondStopWhileStoppingJoinsTheFirstAndStopsTheSessionOnce()
    {
        var stopped = new List<long>();
        Service.RecordingStopped += (_, id) => stopped.Add(id);
        await Service.StartAsync();
        Session.StopGate = new TaskCompletionSource();

        var first = Service.StopAsync();
        var second = Service.StopAsync();
        Session.StopGate.SetResult();

        Assert.AreEqual((await first).Id, (await second).Id);
        Assert.AreEqual(1, Session.StopCalls);
        Assert.AreEqual(1, stopped.Count);
        Assert.AreEqual(MeetingStatus.Queued, Meetings.Get(stopped[0])!.Status);
    }

    [TestMethod]
    public async Task StartWhileRecordingIsRejected()
    {
        await Service.StartAsync();

        var result = await Service.StartAsync();

        Assert.AreEqual(RecordingStartResult.AlreadyRecording, result);
        var meeting = Assert.ContainsSingle(Meetings.List());
        Assert.AreEqual(MeetingStatus.Recording, meeting.Status);
    }

    [TestMethod]
    public async Task StartRecordsIntoAudioFolderOfTheMeeting()
    {
        await Service.StartAsync();

        var id = Service.Current!.MeetingId;
        Assert.AreEqual(Path.Combine(ProfileFolder, "audio", id.ToString()), Recorder.Folder);
        Assert.IsTrue(Recorder.FolderExisted);
    }

    [TestMethod]
    public async Task StopSavesDurationAndQueuesMeetingAndReportsStopOnce()
    {
        var stopped = new List<long>();
        Service.RecordingStopped += (_, id) => stopped.Add(id);
        await Service.StartAsync();
        Session.Elapsed = TimeSpan.FromSeconds(65);

        var meeting = await Service.StopAsync();

        var stored = Meetings.Get(meeting.Id)!;
        Assert.AreEqual(MeetingStatus.Queued, stored.Status);
        Assert.AreEqual(65_000, stored.DurationMs, 100);
        Assert.AreEqual(meeting.Id, Assert.ContainsSingle(stopped));
        Assert.IsFalse(Service.IsRecording);
    }

    [TestMethod]
    [DataRow("Sprint-Planung | Microsoft Teams", "Sprint-Planung", true)]
    [DataRow("Microsoft Teams", "Meeting vom 08.12.2026, 10:00", false)]
    public async Task TitleComesFromTeamsWindowOrDefaultsToStartTime(string windowTitle, string expected, bool fromTeams)
    {
        WindowTitle.Titles.Add(windowTitle);

        await Service.StartAsync();

        Assert.AreEqual(expected, Service.Current!.Title);
        Assert.AreEqual(fromTeams, Service.Current.TitleFromTeams);
        Assert.AreEqual(expected, Meetings.Get(Service.Current.MeetingId)!.Title);
    }

    [TestMethod]
    public async Task NoTeamsWindowDefaultsTitleToStartTime()
    {
        await Service.StartAsync();

        Assert.AreEqual("Meeting vom 08.12.2026, 10:00", Service.Current!.Title);
    }

    [TestMethod]
    public async Task OfSeveralWindowsTheTopmostWithAMeetingNameWins()
    {
        WindowTitle.Titles.AddRange(["Microsoft Teams", "Daily | Microsoft Teams", "Anderes | Microsoft Teams"]);

        await Service.StartAsync();

        Assert.AreEqual("Daily", Service.Current!.Title);
    }

    [TestMethod]
    public async Task MicrophoneNameIsTheDeviceActuallyUsed()
    {
        await Service.StartAsync();
        Assert.AreEqual("Standardmikrofon", Service.Current!.MicrophoneName);
        await Service.StopAsync();

        Settings.MicrophoneDeviceId = "mic-1";
        await Service.StartAsync();

        Assert.AreEqual("Headset", Service.Current!.MicrophoneName);
    }

    [TestMethod]
    public async Task SwitchedOffMicrophoneIsNotRecordedAndHasNoName()
    {
        await Service.StartAsync();
        Assert.IsTrue(Recorder.Target!.RecordMicrophone);
        await Service.StopAsync();

        Settings.RecordMicrophone = false;
        await Service.StartAsync();

        Assert.IsFalse(Recorder.Target!.RecordMicrophone);
        Assert.AreEqual(string.Empty, Service.Current!.MicrophoneName);
    }
}
