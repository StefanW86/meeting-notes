using MeetingAssist.Core.Meetings;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.Navigation;
using MeetingAssist.Core.Recording;
using MeetingAssist.Core.Settings;
using MeetingAssist.Tests.Meetings;
using MeetingAssist.Tests.Settings;
using MeetingAssist.Tests.Shell;

namespace MeetingAssist.Tests.Recording;

[TestClass]
public sealed class SidebarRecordingViewModelTests : RecordingServiceTestBase
{
    private readonly FakeDialogs dialogs = new();
    private readonly FakeNavigation navigation = new();
    private readonly FakeHotkeys hotkeys = new();
    private MeetingListViewModel list = null!;
    private SidebarRecordingViewModel viewModel = null!;

    [TestInitialize]
    public void CreateViewModel()
    {
        list = new MeetingListViewModel(Meetings, new FakeQueue(), ResxStrings.Instance, Time, new InlineDispatcher(), navigation);
        viewModel = new SidebarRecordingViewModel(Service, dialogs, navigation, list, hotkeys, new FakeShell(), new InlineDispatcher());
    }

    [TestMethod]
    public async Task StopListsTheMeeting()
    {
        await viewModel.StartCommand.ExecuteAsync(null);
        Assert.IsTrue(list.IsEmpty);

        await Service.StopAsync();

        Assert.IsFalse(list.IsEmpty);
        Assert.AreEqual("Wartet", list.Groups.Single().Single().StatusText);
    }

    [TestMethod]
    public async Task FailedStopListsTheFailedMeeting()
    {
        await viewModel.StartCommand.ExecuteAsync(null);
        Session.StopFailWith = new IOException("disk full");

        await Assert.ThrowsAsync<IOException>(Service.StopAsync);

        Assert.IsTrue(list.Groups.Single().Single().IsFailed);
    }

    [TestMethod]
    public async Task StartOpensRecordingViewAndShowsRecordingBlock()
    {
        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.IsTrue(viewModel.IsRecording);
        Assert.AreEqual((NavigationTarget.Recording, (object?)null), Assert.ContainsSingle(navigation.Visited));
    }

    [TestMethod]
    public async Task MissingTeamsShowsDialogAndCancelStartsNothing()
    {
        Locator.ProcessId = null;
        dialogs.Retry = false;

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.AreEqual(RecordingStartResult.TargetProcessNotFound, Assert.ContainsSingle(dialogs.Shown));
        Assert.IsFalse(viewModel.IsRecording);
        Assert.IsEmpty(navigation.Visited);
        Assert.IsEmpty(Meetings.List());
    }

    [TestMethod]
    public async Task RetryAfterMissingMicrophoneStartsRecording()
    {
        Recorder.FailWith = new MicrophoneNotFoundException();
        dialogs.Retry = true;
        dialogs.OnShown = () => Recorder.FailWith = null;

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.AreEqual(RecordingStartResult.MicrophoneNotFound, Assert.ContainsSingle(dialogs.Shown));
        Assert.IsTrue(viewModel.IsRecording);
        Assert.AreEqual(NavigationTarget.Recording, Assert.ContainsSingle(navigation.Visited).Target);
    }

    [TestMethod]
    public async Task StopOpensTheMeetingAndShowsElapsedTime()
    {
        await viewModel.StartCommand.ExecuteAsync(null);
        Session.Elapsed = TimeSpan.FromSeconds(65);
        Session.RaiseLevels(0, 0);
        Assert.AreEqual("00:01:05", viewModel.ElapsedText);

        await viewModel.StopCommand.ExecuteAsync(null);

        Assert.IsFalse(viewModel.IsRecording);
        var (target, parameter) = navigation.Visited[^1];
        Assert.AreEqual(NavigationTarget.Meeting, target);
        Assert.AreEqual("Meeting vom 08.12.2026, 10:00", ((Meeting)parameter!).Title);
    }

    [TestMethod]
    public async Task SecondStopWhileStoppingDoesNothing()
    {
        await viewModel.StartCommand.ExecuteAsync(null);
        Session.StopGate = new TaskCompletionSource();
        var first = viewModel.StopCommand.ExecuteAsync(null);

        var second = viewModel.StopCommand.ExecuteAsync(null);
        Session.StopGate.SetResult();
        await first;
        await second;
        await viewModel.StopCommand.ExecuteAsync(null);

        Assert.AreEqual(0, dialogs.StopFailedShown);
        Assert.AreEqual(1, Session.StopCalls);
        Assert.AreEqual(1, navigation.Visited.Count(visit => visit.Target == NavigationTarget.Meeting));
    }

    [TestMethod]
    public async Task FailedStopShowsMessageAndEndsRecordingState()
    {
        await viewModel.StartCommand.ExecuteAsync(null);
        Session.StopFailWith = new IOException("disk full");

        await viewModel.StopCommand.ExecuteAsync(null);

        Assert.AreEqual(1, dialogs.StopFailedShown);
        Assert.IsFalse(viewModel.IsRecording);
        Assert.AreEqual(NavigationTarget.Recording, navigation.Visited[^1].Target);
    }

    [TestMethod]
    public async Task FailedStartShowsTheStartFailedDialog()
    {
        Recorder.FailWith = new IOException("device busy");

        await viewModel.StartCommand.ExecuteAsync(null);

        Assert.AreEqual(RecordingStartResult.Failed, Assert.ContainsSingle(dialogs.Shown));
        Assert.IsFalse(viewModel.IsRecording);
    }

    [TestMethod]
    public void ShowsTheRegisteredHotkeyAndFollowsChanges()
    {
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        Assert.AreEqual("Strg + Alt + R", viewModel.HotkeyText);

        hotkeys.TryRegister(Hotkey.Parse("Ctrl+Shift+F9")!);

        Assert.Contains(nameof(SidebarRecordingViewModel.HotkeyText), changed);
        Assert.AreEqual("Strg + Umschalt + F9", viewModel.HotkeyText);
    }
}
