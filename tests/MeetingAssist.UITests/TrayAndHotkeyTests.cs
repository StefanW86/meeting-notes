using System.Diagnostics;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using MeetingAssist.Core.Data;
using MeetingAssist.Core.Model;
using MeetingAssist.TestSupport;
using MeetingAssist.UITests.Support;
using Microsoft.Data.Sqlite;

namespace MeetingAssist.UITests;

/// <summary>The shortcut is exotic so it does not clash with an installed app (Ctrl+Alt+R).</summary>
[TestClass]
public sealed class TrayAndHotkeyTests
{
    [TestMethod]
    public void ShortcutRecordsWithHiddenWindowAndSecondStartShowsTheWindow()
    {
        using var profile = TestProfile.Create();
        using var audio = Audio();
        Configure(profile, settings => settings.Hotkey = "Ctrl+Alt+Shift+F10");
        var env = Env(audio);
        using var app = AppDriver.Launch(profile, env);

        app.Window.Close();
        Assert.IsTrue(Wait(() => !app.IsWindowVisible));
        Assert.IsFalse(app.HasExited);

        PressShortcut();
        Thread.Sleep(3000);
        var folder = Directory.GetDirectories(Path.Combine(profile.Folder, "audio")).Single();
        var sizes = WavSizes(folder);
        Assert.IsTrue(Wait(() => WavSizes(folder).Zip(sizes).All(pair => pair.First > pair.Second)));
        Assert.IsFalse(app.IsWindowVisible);

        PressShortcut();
        Assert.IsTrue(Wait(() => UiActions.Meetings(profile).Single().Status != MeetingStatus.Recording));
        AssertSaved(profile);

        Assert.IsTrue(AppDriver.LaunchSecondInstance(profile, env));
        Assert.IsTrue(Wait(() => app.IsWindowVisible));
        app.Element($"MeetingItem_{UiActions.Meetings(profile).Single().Id}");
        Assert.IsFalse(app.HasExited);
    }

    [TestMethod]
    public void ClosingWithoutTrayWhileRecordingAsksBeforeStoppingAndExiting()
    {
        using var profile = TestProfile.Create();
        using var audio = Audio();
        Configure(profile, settings => settings.KeepRunningInTray = false);
        using var app = AppDriver.Launch(profile, Env(audio));
        app.Element("StartRecordingButton").Click();
        app.Element("StopRecordingButton");

        app.Window.Close();
        app.Element("ConfirmExitDialog");
        UiActions.ClickWhenSettled(app.Window.FindFirstDescendant(cf => cf.ByName("Abbrechen"))!);
        Assert.IsTrue(Wait(() => app.Window.FindFirstDescendant(cf => cf.ByAutomationId("ConfirmExitDialog")) is null));
        Thread.Sleep(2500);
        Assert.IsFalse(app.HasExited);
        Assert.AreEqual(MeetingStatus.Recording, UiActions.Meetings(profile).Single().Status);
        app.Element("StopRecordingButton");

        app.Window.Close();
        app.Element("ConfirmExitDialog");
        UiActions.ClickWhenSettled(app.Window.FindFirstDescendant(cf => cf.ByName("Stoppen und beenden"))!);

        Assert.IsTrue(app.WaitForExit(TimeSpan.FromSeconds(15)));
        AssertSaved(profile);
    }

    [TestMethod]
    public void TrayMenuStartsTheRecording()
    {
        using var profile = TestProfile.Create();
        using var audio = Audio();
        using var app = AppDriver.Launch(profile, Env(audio));
        app.Window.Close();
        Assert.IsTrue(Wait(() => !app.IsWindowVisible));

        TrayIcon(app).RightClick();
        UiActions.ClickWhenSettled(app.ElementInAnyWindow("TrayStartRecording"));
        Assert.IsTrue(Wait(() => UiActions.Meetings(profile).SingleOrDefault()?.Status == MeetingStatus.Recording));

        TrayIcon(app).Click();
        Assert.IsTrue(Wait(() => app.IsWindowVisible));
        app.Element("StopRecordingButton");
    }

    [TestMethod]
    public void StartWithWindowsIsUnavailableUnpackaged()
    {
        using var profile = TestProfile.Create();
        using var app = AppDriver.Launch(profile);

        UiActions.ClickWhenSettled(app.Element("SettingsButton"));

        Assert.IsFalse(app.Element("StartWithWindowsSwitch").IsEnabled);
    }

    /// <summary>The icon in the taskbar, or, when Windows hides it, in the overflow.</summary>
    private static AutomationElement TrayIcon(AppDriver app)
    {
        var taskbar = app.Desktop.FindFirstChild(cf => cf.ByClassName("Shell_TrayWnd"))!;
        var icon = FindIcon(taskbar);
        if (icon is not null)
        {
            return icon;
        }

        taskbar.FindFirstDescendant(cf => cf.ByClassName("SystemTray.NormalButton").And(cf.ByAutomationId("SystemTrayIcon")))!.Click();
        var found = FlaUI.Core.Tools.Retry.WhileNull(
            () => FindIcon(app.Desktop.FindFirstChild(cf => cf.ByClassName("TopLevelWindowForOverflowXamlIsland"))),
            TimeSpan.FromSeconds(5)).Result;
        return found ?? throw new InvalidOperationException("Icon not found in the notification area.");
    }

    private static AutomationElement? FindIcon(AutomationElement? container) =>
        container?.FindAllDescendants(cf => cf.ByAutomationId("NotifyItemIcon").And(cf.ByControlType(ControlType.Button)))
            .FirstOrDefault(button => button.Name.Trim() == "MeetingAssist");

    private static void AssertSaved(TestProfile profile)
    {
        // Processing picks the meeting up at once; without a key it fails right away.
        var meeting = UiActions.Meetings(profile).Single();
        Assert.IsTrue(meeting.Status == MeetingStatus.Queued || meeting is { Status: MeetingStatus.Failed, Error: ProcessingError.MissingKey }, meeting.Status.ToString());
        Assert.IsGreaterThanOrEqualTo(2000, meeting.DurationMs);
        Assert.IsTrue(UiActions.HasAudio(Path.Combine(profile.Folder, "audio", meeting.Id.ToString())));
    }

    private static TestProfile Audio()
    {
        var audio = TestProfile.Create();
        TestAudio.WriteWav(Path.Combine(audio.Folder, "me.wav"), (440, 30));
        TestAudio.WriteWav(Path.Combine(audio.Folder, "others.wav"), (1000, 30));
        return audio;
    }

    private static Dictionary<string, string> Env(TestProfile audio) => new()
    {
        ["MEETINGASSIST_AUDIO_FILES"] = audio.Folder,
        ["MEETINGASSIST_TARGET_PROCESS"] = Process.GetCurrentProcess().ProcessName,
    };

    private static void Configure(TestProfile profile, Action<SettingsStore> change)
    {
        try
        {
            change(new SettingsStore(new Database(profile.Folder)));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
        }
    }

    private static void PressShortcut() =>
        Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.SHIFT, VirtualKeyShort.F10);

    private static long[] WavSizes(string folder) =>
        [.. new[] { "me.wav", "others.wav" }.Select(file => new FileInfo(Path.Combine(folder, file)).Length)];

    private static bool Wait(Func<bool> condition) =>
        FlaUI.Core.Tools.Retry.WhileFalse(condition, TimeSpan.FromSeconds(10)).Success;
}
