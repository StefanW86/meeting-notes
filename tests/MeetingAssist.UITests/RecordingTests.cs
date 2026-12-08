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
    public void RecordsWithTitleAndNoticeAndQueuesMeeting()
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

        var meeting = Assert.ContainsSingle(Meetings(profile));
        Assert.AreEqual("E2E-Meeting", meeting.Title);
        Assert.AreEqual(MeetingStatus.Queued, meeting.Status);
        foreach (var file in new[] { "me.wav", "others.wav" })
        {
            var path = Path.Combine(profile.Folder, "audio", meeting.Id.ToString(), file);
            Assert.IsGreaterThanOrEqualTo(2.0, TestAudio.Duration(path).TotalSeconds, file);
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
