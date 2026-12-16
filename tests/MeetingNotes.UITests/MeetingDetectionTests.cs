using System.Diagnostics;
using System.Text.RegularExpressions;
using FlaUI.Core.Tools;
using MeetingNotes.TestSupport;
using MeetingNotes.UITests.Support;

namespace MeetingNotes.UITests;

[TestClass]
public sealed class MeetingDetectionTests
{
    private static Dictionary<string, string> AudioEnv(TestProfile audio)
    {
        TestAudio.WriteWav(Path.Combine(audio.Folder, "me.wav"), (440, 8));
        TestAudio.WriteWav(Path.Combine(audio.Folder, "others.wav"), (1000, 8));
        return new()
        {
            ["MEETINGNOTES_AUDIO_FILES"] = audio.Folder,
            ["MEETINGNOTES_TARGET_PROCESS"] = Process.GetCurrentProcess().ProcessName,
        };
    }

    private static void StartRecordingInMeetingThatEnds(AppDriver app, TestProfile profile)
    {
        app.Element("StartRecordingButton").Click();
        app.Element("StopRecordingButton");
        TeamsFile.Write(profile, inMeeting: true);
        Thread.Sleep(5000);
        TeamsFile.Write(profile, inMeeting: false);
    }

    [TestMethod]
    public void ContinueKeepsTheRecordingAfterTheMeetingEnds()
    {
        using var profile = TestProfile.Create();
        using var audio = TestProfile.Create();
        using var app = AppDriver.Launch(profile, AudioEnv(audio));

        StartRecordingInMeetingThatEnds(app, profile);

        var info = app.Element("StopCountdownInfo");
        Assert.IsTrue(
            Retry.WhileFalse(() => Regex.IsMatch(AllText(info), @"stoppt in \d+ s\."), TimeSpan.FromSeconds(10)).Result,
            $"Remaining time missing: '{AllText(info)}'");
        app.Element("ContinueRecordingButton").Click();
        Assert.IsTrue(Retry.WhileFalse(() => app.Window.FindFirstDescendant(cf => cf.ByAutomationId("StopCountdownInfo")) is null, TimeSpan.FromSeconds(5)).Result);

        Thread.Sleep(35_000);
        Assert.IsNotNull(app.Window.FindFirstDescendant(cf => cf.ByAutomationId("StopRecordingButton")));
        Assert.IsNull(app.Window.FindFirstDescendant(cf => cf.ByAutomationId("StopCountdownInfo")));
    }

    [TestMethod]
    public void RecordingStopsByItselfAfterTheMeetingEnds()
    {
        using var profile = TestProfile.Create();
        using var audio = TestProfile.Create();
        using var app = AppDriver.Launch(profile, AudioEnv(audio));

        StartRecordingInMeetingThatEnds(app, profile);

        Assert.IsTrue(
            Retry.WhileNull(() => app.Window.FindFirstDescendant(cf => cf.ByAutomationId("MeetingTitle")), TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(500)).Success,
            "The saved meeting did not open.");
        Assert.IsNotNull(app.Window.FindFirstDescendant(cf => cf.ByAutomationId("StartRecordingButton")));
        Assert.ContainsSingle(UiActions.Meetings(profile));
    }

    [TestMethod]
    public void NotificationStartsTheRecording()
    {
        using var profile = TestProfile.Create();
        using var audio = TestProfile.Create();
        using var app = AppDriver.Launch(profile, AudioEnv(audio));

        TeamsFile.Write(profile, inMeeting: true);

        var start = app.NotificationButton("Aufnahme starten", TimeSpan.FromSeconds(15))
            ?? throw new AssertInconclusiveException("The Windows notification did not appear (notifications off or Do not disturb on?).");
        start.Click();

        app.Element("StopRecordingButton");
        app.Element("RecordingTitle");
    }

    private static string AllText(FlaUI.Core.AutomationElements.AutomationElement element) =>
        string.Join(" ", element.FindAllDescendants().Select(child => child.Properties.Name.ValueOrDefault).Prepend(element.Properties.Name.ValueOrDefault));
}
