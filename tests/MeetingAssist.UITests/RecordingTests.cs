using System.Diagnostics;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using MeetingAssist.Core.Data;
using MeetingAssist.Core.Model;
using MeetingAssist.TestSupport;
using MeetingAssist.UITests.Support;
using Microsoft.Data.Sqlite;

namespace MeetingAssist.UITests;

[TestClass]
public sealed class RecordingTests
{
    [TestMethod]
    public void RecordsWithTitleAndNoticeAndSavesMeeting()
    {
        using var profile = TestProfile.Create();
        using var audio = TestProfile.Create();
        TestAudio.WriteWav(Path.Combine(audio.Folder, "me.wav"), (440, 8));
        TestAudio.WriteWav(Path.Combine(audio.Folder, "others.wav"), (1000, 8));
        using var app = AppDriver.Launch(profile, new Dictionary<string, string>
        {
            ["MEETINGASSIST_AUDIO_FILES"] = audio.Folder,
            ["MEETINGASSIST_TARGET_PROCESS"] = Process.GetCurrentProcess().ProcessName,
        });

        // Click next to the label, on the edge of the button.
        var start = app.Element("StartRecordingButton");
        var bounds = start.BoundingRectangle;
        Mouse.Click(new System.Drawing.Point(bounds.Left + 4, bounds.Top + (bounds.Height / 2)));

        app.Element("StopRecordingButton");
        Thread.Sleep(3000);
        StringAssert.Matches(app.Element("RecordingElapsed").Name, new System.Text.RegularExpressions.Regex("^00:00:0[2-9]$"));
        Assert.IsGreaterThan(0, app.Element("LevelMe").AsProgressBar().Value);

        app.Element("CopyConsentButton").Click();
        Assert.AreEqual(SettingsDefaults.ConsentText, Clipboard());

        app.Element("EditTitleButton").Click();
        var box = app.Element("TitleTextBox").AsTextBox();
        box.Focus();
        box.Text = "E2E-Meeting";
        Keyboard.Type(FlaUI.Core.WindowsAPI.VirtualKeyShort.ENTER);
        Assert.AreEqual("E2E-Meeting", app.Element("RecordingTitle").Name);

        app.Element("StopRecordingButton").Click();
        app.Element("StartRecordingButton");

        // Processing starts at once, so the status and the files depend on how far it got.
        Assert.AreEqual("E2E-Meeting", app.Element("MeetingTitle").Name);
        var meeting = Assert.ContainsSingle(Meetings(profile));
        Assert.AreEqual("E2E-Meeting", meeting.Title);
        Assert.AreNotEqual(MeetingStatus.Recording, meeting.Status);
        Assert.IsGreaterThanOrEqualTo(2000, meeting.DurationMs);
        Assert.IsTrue(HasAudio(Path.Combine(profile.Folder, "audio", meeting.Id.ToString())));
    }

    /// <summary>The raw WAVs of at least 2 s, or, once processing replaced them, the compressed file.</summary>
    private static bool HasAudio(string folder)
    {
        try
        {
            return new[] { "me.wav", "others.wav" }.All(file => TestAudio.Duration(Path.Combine(folder, file)).TotalSeconds >= 2.0);
        }
        catch (IOException)
        {
            // The compressed file exists before the WAVs are deleted.
            return File.Exists(Path.Combine(folder, "audio.m4a"));
        }
    }

    [TestMethod]
    public void MissingTeamsShowsDialogAndCancelRecordsNothing()
    {
        using var profile = TestProfile.Create();
        using var app = AppDriver.Launch(profile, new Dictionary<string, string>
        {
            ["MEETINGASSIST_TARGET_PROCESS"] = "gibt-es-nicht",
        });

        app.Element("StartRecordingButton").Click();

        app.Element("TeamsNotFoundDialog");
        app.Window.FindFirstDescendant(cf => cf.ByName("Abbrechen"))!.AsButton().Click();
        Retry(() => app.Window.FindFirstDescendant(cf => cf.ByAutomationId("TeamsNotFoundDialog")) is null);
        Assert.IsNull(app.Window.FindFirstDescendant(cf => cf.ByAutomationId("StopRecordingButton")));
        Assert.IsEmpty(Meetings(profile));
    }

    private static IReadOnlyList<Meeting> Meetings(TestProfile profile)
    {
        try
        {
            return new MeetingRepository(new Database(profile.Folder)).List();
        }
        finally
        {
            SqliteConnection.ClearAllPools();
        }
    }

    private static string Clipboard()
    {
        var info = new ProcessStartInfo("powershell", "-NoProfile -Command Get-Clipboard -Raw")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        using var process = Process.Start(info)!;
        var text = process.StandardOutput.ReadToEnd().TrimEnd();
        process.WaitForExit();
        return text;
    }

    private static void Retry(Func<bool> condition) =>
        Assert.IsTrue(FlaUI.Core.Tools.Retry.WhileFalse(condition, TimeSpan.FromSeconds(5)).Success);
}
