using MeetingAssist.Core.Meetings;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.Navigation;
using MeetingAssist.Core.Recording;
using MeetingAssist.Core.Settings;
using MeetingAssist.Core.Shell;
using MeetingAssist.Tests.Meetings;
using MeetingAssist.Tests.Recording;
using MeetingAssist.Tests.Settings;

namespace MeetingAssist.Tests.Shell;

[TestClass]
public sealed class TrayViewModelTests : RecordingServiceTestBase
{
    private readonly FakeDialogs dialogs = new();
    private readonly FakeNavigation navigation = new();
    private readonly FakeShell shell = new();
    private readonly FakeHotkeys hotkeys = new() { Registered = null };
    private readonly FakeClipboard clipboard = new();
    private TrayViewModel viewModel = null!;

    [TestInitialize]
    public void CreateViewModel() => viewModel = CreateViewModel(hotkeys);

    private TrayViewModel CreateViewModel(FakeHotkeys hotkeys)
    {
        var dispatcher = new InlineDispatcher();
        var list = new MeetingListViewModel(Meetings, new FakeQueue(), ResxStrings.Instance, Time, dispatcher, navigation);
        var sidebar = new SidebarRecordingViewModel(Service, dialogs, navigation, list, hotkeys, shell, dispatcher);
        var lifetime = new AppLifetime(Settings, Service, dialogs, shell);
        return new TrayViewModel(Service, sidebar, lifetime, hotkeys, Settings, clipboard, navigation, shell, ResxStrings.Instance, dispatcher);
    }

    [TestMethod]
    public void ReadyOffersStartWithShortcutAndPlainToolTip()
    {
        Assert.IsFalse(viewModel.IsRecording);
        Assert.AreEqual("MeetingAssist", viewModel.ToolTip);
        Assert.AreEqual("Strg + Alt + R", viewModel.HotkeyText);
    }

    [TestMethod]
    public void ShortcutChangedInTheSettingsShowsInTheMenu()
    {
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        hotkeys.TryRegister(Hotkey.Parse("Ctrl+Shift+F9")!);

        Assert.Contains(nameof(TrayViewModel.HotkeyText), changed);
        Assert.AreEqual("Strg + Umschalt + F9", viewModel.HotkeyText);
    }

    [TestMethod]
    public void RegistersTheStoredShortcutAtStart()
    {
        Assert.AreEqual("Ctrl+Alt+R", Assert.ContainsSingle(hotkeys.Tried).ToString());
    }

    [TestMethod]
    public void InvalidStoredShortcutFallsBackToTheDefault()
    {
        Settings.Hotkey = "Ctrl+";
        var invalid = new FakeHotkeys();

        CreateViewModel(invalid);

        Assert.AreEqual("Ctrl+Alt+R", Assert.ContainsSingle(invalid.Tried).ToString());
    }

    [TestMethod]
    public async Task RecordingOffersStopWithElapsedTimeAndConsent()
    {
        await viewModel.StartRecordingCommand.ExecuteAsync(null);
        Session.Elapsed = new TimeSpan(0, 23, 41);
        Session.RaiseLevels(0.1, 0.1);

        Assert.IsTrue(viewModel.IsRecording);
        Assert.AreEqual("Aufnahme stoppen · 00:23:41", viewModel.StopText);
        Assert.AreEqual("Aufnahme läuft · 00:23:41", viewModel.ToolTip);
    }

    [TestMethod]
    public async Task StopFromTheMenuSavesTheMeeting()
    {
        await viewModel.StartRecordingCommand.ExecuteAsync(null);

        await viewModel.StopRecordingCommand.ExecuteAsync(null);

        Assert.IsFalse(viewModel.IsRecording);
        Assert.AreEqual("MeetingAssist", viewModel.ToolTip);
        Assert.AreEqual(MeetingStatus.Queued, Assert.ContainsSingle(Meetings.List()).Status);
    }

    [TestMethod]
    public void CopyConsentPutsTheConsentTextOnTheClipboard()
    {
        Settings.ConsentText = "Bitte kurz zustimmen.";

        viewModel.CopyConsentCommand.Execute(null);

        Assert.AreEqual("Bitte kurz zustimmen.", clipboard.Text);
    }

    [TestMethod]
    public void OpenShowsTheWindow()
    {
        viewModel.OpenCommand.Execute(null);

        Assert.AreEqual("ShowWindow", Assert.ContainsSingle(shell.Calls));
    }

    [TestMethod]
    public void SettingsShowsTheWindowWithTheSettingsPage()
    {
        viewModel.OpenSettingsCommand.Execute(null);

        Assert.AreEqual("ShowWindow", Assert.ContainsSingle(shell.Calls));
        Assert.AreEqual(NavigationTarget.Settings, Assert.ContainsSingle(navigation.Visited).Target);
    }

    [TestMethod]
    public void ShortcutStartsAndThenStopsTheRecording()
    {
        hotkeys.RaisePressed();
        Assert.IsTrue(Service.IsRecording);

        hotkeys.RaisePressed();

        Assert.IsFalse(Service.IsRecording);
        Assert.AreEqual(MeetingStatus.Queued, Assert.ContainsSingle(Meetings.List()).Status);
    }

    [TestMethod]
    public void ShortcutWithoutTeamsShowsTheWindowAndThenTheDialog()
    {
        Locator.ProcessId = null;
        var windowShownFirst = false;
        dialogs.OnShown = () => windowShownFirst = shell.Calls.Contains("ShowWindow");

        hotkeys.RaisePressed();

        Assert.AreEqual(RecordingStartResult.TargetProcessNotFound, Assert.ContainsSingle(dialogs.Shown));
        Assert.IsTrue(windowShownFirst);
        Assert.IsFalse(Service.IsRecording);
    }

    [TestMethod]
    public async Task ExitWhileRecordingAsksFirst()
    {
        await viewModel.StartRecordingCommand.ExecuteAsync(null);

        await viewModel.ExitCommand.ExecuteAsync(null);

        Assert.AreEqual(1, dialogs.ExitPrompts);
        Assert.DoesNotContain("Exit", shell.Calls);
        Assert.IsTrue(Service.IsRecording);
    }
}
