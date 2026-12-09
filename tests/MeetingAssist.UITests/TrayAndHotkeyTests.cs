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

        app.Element("Close").Click();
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

        app.Element("Close").Click();
        app.Element("ConfirmExitDialog");
        UiActions.ClickWhenSettled(app.Window.FindFirstDescendant(cf => cf.ByName("Abbrechen"))!);
        Assert.IsTrue(Wait(() => app.Window.FindFirstDescendant(cf => cf.ByAutomationId("ConfirmExitDialog")) is null));
        Thread.Sleep(2500);
        Assert.IsFalse(app.HasExited);
        Assert.AreEqual(MeetingStatus.Recording, UiActions.Meetings(profile).Single().Status);
        app.Element("StopRecordingButton");

        app.Element("Close").Click();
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
        app.Element("Close").Click();
        Assert.IsTrue(Wait(() => !app.IsWindowVisible));

        TrayIcon(app).RightClick();
        UiActions.ClickWhenSettled(app.ElementInAnyWindow("TrayStartRecording"));
        Assert.IsTrue(Wait(() => UiActions.Meetings(profile).SingleOrDefault()?.Status == MeetingStatus.Recording));

        TrayIcon(app, "Aufnahme läuft · 00:00:").Click();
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

    /// <summary>The icon in the taskbar, or, when Windows hides it, in the overflow (opened if needed).</summary>
    /// <param name="name">Part of the icon's name: Windows puts the app name before the tooltip.</param>
    private static AutomationElement TrayIcon(AppDriver app, string name = "Meeting Notes")
    {
        var taskbar = app.Desktop.FindFirstChild(cf => cf.ByClassName("Shell_TrayWnd"))!;
        AutomationElement? Visible() =>
            FindIcon(taskbar, name) ?? app.Desktop.FindAllChildren(cf => cf.ByClassName("TopLevelWindowForOverflowXamlIsland"))
                .Where(overflow => AppDriver.IsVisible(overflow.Properties.NativeWindowHandle.Value))
                .Select(overflow => FindIcon(overflow, name))
                .FirstOrDefault(icon => icon is not null);
        if (Visible() is { } icon)
        {
            return icon;
        }

        taskbar.FindFirstDescendant(cf => cf.ByClassName("SystemTray.NormalButton").And(cf.ByAutomationId("SystemTrayIcon")))!.Click();
        return FlaUI.Core.Tools.Retry.WhileNull(Visible, TimeSpan.FromSeconds(5)).Result
            ?? throw new InvalidOperationException("Icon not found in the notification area.");
    }

    private static AutomationElement? FindIcon(AutomationElement container, string name) =>
        container.FindAllDescendants(cf => cf.ByAutomationId("NotifyItemIcon").And(cf.ByControlType(ControlType.Button)))
            .FirstOrDefault(button => button.Properties.Name.ValueOrDefault?.Contains(name, StringComparison.Ordinal) ?? false);

    private static void AssertSaved(TestProfile profile)
    {
        // Stopping stores "Queued" (RecordingServiceTests); processing picks the meeting up at once. The test tones hold no
        // speech, so it may already be Done; without a key, a request would fail with MissingKey.
        var meeting = UiActions.Meetings(profile).Single();
        Assert.AreNotEqual(MeetingStatus.Recording, meeting.Status);
        Assert.IsTrue(meeting.Status != MeetingStatus.Failed || meeting.Error == ProcessingError.MissingKey, meeting.Error.ToString());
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
