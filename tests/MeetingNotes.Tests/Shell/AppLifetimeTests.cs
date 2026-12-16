using MeetingNotes.Core.Model;
using MeetingNotes.Core.Shell;
using MeetingNotes.Tests.Recording;

namespace MeetingNotes.Tests.Shell;

[TestClass]
public sealed class AppLifetimeTests : RecordingServiceTestBase
{
    private readonly FakeDialogs dialogs = new();
    private readonly FakeShell shell = new();
    private AppLifetime lifetime = null!;

    [TestInitialize]
    public void CreateLifetime() => lifetime = new AppLifetime(Settings, Service, dialogs, shell, Db);

    [TestMethod]
    public async Task CloseWithKeepRunningHidesTheWindowAndShowsTheNoticeOnce()
    {
        Settings.KeepRunningInTray = true;

        await lifetime.CloseWindowAsync();
        await lifetime.CloseWindowAsync();

        CollectionAssert.AreEqual(new[] { "HideWindow", "ShowTrayNotice", "HideWindow" }, shell.Calls);
    }

    [TestMethod]
    public async Task CloseWithKeepRunningKeepsTheRecording()
    {
        Settings.KeepRunningInTray = true;
        await Service.StartAsync();

        await lifetime.CloseWindowAsync();

        Assert.IsTrue(Service.IsRecording);
        Assert.AreEqual(0, dialogs.ExitPrompts);
        Assert.DoesNotContain("Exit", shell.Calls);
    }

    [TestMethod]
    public async Task CloseWithoutKeepRunningAndWithoutRecordingExits()
    {
        Settings.KeepRunningInTray = false;

        await lifetime.CloseWindowAsync();

        Assert.AreEqual("Exit", Assert.ContainsSingle(shell.Calls));
        Assert.AreEqual(0, dialogs.ExitPrompts);
    }

    [TestMethod]
    public async Task CloseWhileRecordingAndCancelDoesNothing()
    {
        Settings.KeepRunningInTray = false;
        await Service.StartAsync();
        dialogs.ConfirmExit = false;

        await lifetime.CloseWindowAsync();

        Assert.AreEqual(1, dialogs.ExitPrompts);
        Assert.IsTrue(Service.IsRecording);
        Assert.DoesNotContain("Exit", shell.Calls);
        Assert.DoesNotContain("HideWindow", shell.Calls);
    }

    [TestMethod]
    public async Task CloseWhileRecordingAndConfirmStopsBeforeExiting()
    {
        Settings.KeepRunningInTray = false;
        await Service.StartAsync();
        dialogs.ConfirmExit = true;
        MeetingStatus? statusAtExit = null;
        shell.OnExit = () => statusAtExit = Meetings.List().Single().Status;

        await lifetime.CloseWindowAsync();

        Assert.AreEqual(MeetingStatus.Queued, statusAtExit);
        Assert.Contains("Exit", shell.Calls);
    }

    [TestMethod]
    public async Task ExitWhileRecordingAsksWithTheWindowShown()
    {
        await Service.StartAsync();
        var windowShownFirst = false;
        dialogs.OnShown = () => windowShownFirst = shell.Calls.Contains("ShowWindow");

        await lifetime.ExitAsync();

        Assert.AreEqual(1, dialogs.ExitPrompts);
        Assert.IsTrue(windowShownFirst);
        Assert.DoesNotContain("Exit", shell.Calls);
    }

    [TestMethod]
    [Timeout(5000)]
    public async Task ExitWhileThePromptIsOpenDoesNotAskAgain()
    {
        Settings.KeepRunningInTray = false;
        await Service.StartAsync();
        dialogs.ExitAnswer = new TaskCompletionSource<bool>();

        var first = lifetime.ExitAsync();
        await lifetime.ExitAsync();
        await lifetime.CloseWindowAsync();
        dialogs.ExitAnswer.SetResult(false);
        await first;

        Assert.AreEqual(1, dialogs.ExitPrompts);
    }

    [TestMethod]
    public async Task ExitAfterCancelAsksAgain()
    {
        await Service.StartAsync();
        dialogs.ConfirmExit = false;

        await lifetime.ExitAsync();
        await lifetime.ExitAsync();

        Assert.AreEqual(2, dialogs.ExitPrompts);
    }

    [TestMethod]
    public async Task ExitWithoutRecordingExitsAtOnce()
    {
        await lifetime.ExitAsync();

        Assert.AreEqual("Exit", Assert.ContainsSingle(shell.Calls));
        Assert.AreEqual(0, dialogs.ExitPrompts);
    }
    [TestMethod]
    public async Task ExitClosesTheDatabaseSoNoWriteAheadLogStays()
    {
        Settings.KeepRunningInTray = false;
        await Service.StartAsync();
        await Service.StopAsync();
        Assert.IsTrue(File.Exists(Path.Combine(ProfileFolder, "meetingnotes.db-wal")));

        await lifetime.ExitAsync();

        Assert.IsFalse(File.Exists(Path.Combine(ProfileFolder, "meetingnotes.db-wal")));
        Assert.ContainsSingle(Meetings.List());
    }
}