using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;
using MeetingNotes.TestSupport;
using MeetingNotes.UITests.Support;

namespace MeetingNotes.UITests;

[TestClass]
public sealed class SettingsTests
{
    private static Dictionary<string, string> Env(OpenAiStub stub) => new() { ["MEETINGNOTES_OPENAI_BASEURL"] = stub.BaseUrl };

    private static void OpenSettings(AppDriver app)
    {
        UiActions.ClickWhenSettled(app.Element("SettingsButton"));
        app.Element("SettingsPage");
    }

    private static string TextOf(AppDriver app, string automationId) => app.Element(automationId).AsTextBox().Text;

    // Below the fold: scrolls with the mouse wheel until the field can be clicked.
    private static AutomationElement Reveal(AppDriver app, string automationId)
    {
        var element = app.Element(automationId);
        var page = app.Element("SettingsPage").BoundingRectangle;
        Mouse.MoveTo(page.Left + 40, page.Bottom + 200);
        Retry.WhileFalse(
            () =>
            {
                if (!element.TryGetClickablePoint(out _))
                {
                    Mouse.Scroll(-3);
                    return false;
                }

                return true;
            },
            TimeSpan.FromSeconds(10),
            TimeSpan.FromMilliseconds(300));
        return element;
    }

    private static string NameOf(AutomationElement element) => element.Properties.Name.ValueOrDefault ?? string.Empty;

    private static void ReplaceText(AppDriver app, string automationId, string text)
    {
        Reveal(app, automationId).Click();
        Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_A);
        Keyboard.Type(text);
    }

    [TestMethod]
    public void SavesTheKeyAndKeepsPromptAndRetentionAfterRestart()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        stub.Enqueue("/v1/models", 200, "{}");
        using (var app = AppDriver.Launch(profile, Env(stub)))
        {
            OpenSettings(app);
            app.Element("ApiKeyBox").Click();
            Keyboard.Type("sk-test");
            UiActions.ClickWhenSettled(app.Element("SaveApiKeyButton"));
            Assert.IsTrue(Retry.WhileFalse(() => NameOf(app.Element("ApiKeyStatus")) == "Gültig", TimeSpan.FromSeconds(10)).Success, "The key is not shown as valid.");

            ReplaceText(app, "SummaryPromptBox", "Kurz zusammenfassen.");
            Keyboard.Type(VirtualKeyShort.TAB);

            Reveal(app, "RetentionComboBox").AsComboBox().Select("14 Tage");
        }

        using var restarted = AppDriver.Launch(profile, Env(stub));
        OpenSettings(restarted);
        Assert.AreEqual("Kurz zusammenfassen.", TextOf(restarted, "SummaryPromptBox"));
        Assert.AreEqual("14 Tage", restarted.Element("RetentionComboBox").AsComboBox().SelectedItem?.Name);
        Assert.IsFalse(restarted.Window.FindAllDescendants().Any(element => NameOf(element).Contains("sk-test")), "The key is shown in clear text.");
        var status = NameOf(restarted.Element("ApiKeyStatus"));
        Assert.IsTrue(string.IsNullOrEmpty(status) || status == "Gültig", $"Unexpected status '{status}'.");
    }

    [TestMethod]
    public void SwitchedOffMicrophoneIsKeptAfterRestartAndDisablesTheChoice()
    {
        using var profile = TestProfile.Create();
        using var stub = new OpenAiStub();
        using (var app = AppDriver.Launch(profile, Env(stub)))
        {
            OpenSettings(app);
            Assert.IsTrue(app.Element("RecordMicrophoneSwitch").AsToggleButton().IsToggled);
            UiActions.ClickWhenSettled(app.Element("RecordMicrophoneSwitch"));
            Assert.IsTrue(Retry.WhileTrue(() => app.Element("MicrophoneComboBox").IsEnabled, TimeSpan.FromSeconds(5)).Success, "The microphone choice stays enabled.");
        }

        using var restarted = AppDriver.Launch(profile, Env(stub));
        OpenSettings(restarted);
        Assert.IsFalse(restarted.Element("RecordMicrophoneSwitch").AsToggleButton().IsToggled);
        Assert.IsFalse(restarted.Element("MicrophoneComboBox").IsEnabled);
    }

    [TestMethod]
    public void VoiceRecognitionSwitchStaysOffAfterRestart()
    {
        using var profile = TestProfile.Create();
        using (var app = AppDriver.Launch(profile))
        {
            OpenSettings(app);
            Assert.IsTrue(app.Element("VoiceRecognitionSwitch").AsToggleButton().IsToggled);
            UiActions.ClickWhenSettled(app.Element("VoiceRecognitionSwitch"));
            Assert.IsTrue(Retry.WhileTrue(() => app.Element("VoiceRecognitionSwitch").AsToggleButton().IsToggled == true, TimeSpan.FromSeconds(5)).Success);
        }

        using var restarted = AppDriver.Launch(profile);
        OpenSettings(restarted);
        Assert.IsFalse(restarted.Element("VoiceRecognitionSwitch").AsToggleButton().IsToggled);
    }

    [TestMethod]
    public void MeetingDetectionOffShowsNoNotificationAndStaysOffAfterRestart()
    {
        using var profile = TestProfile.Create();
        using (var app = AppDriver.Launch(profile))
        {
            OpenSettings(app);
            var detection = Reveal(app, "MeetingDetectionSwitch");
            Assert.IsTrue(detection.AsToggleButton().IsToggled);
            UiActions.ClickWhenSettled(detection);
            Assert.IsTrue(Retry.WhileTrue(() => app.Element("MeetingDetectionSwitch").AsToggleButton().IsToggled == true, TimeSpan.FromSeconds(5)).Success);

            TeamsFile.Write(profile, inMeeting: true);

            Assert.IsNull(app.NotificationButton("Aufnahme starten", TimeSpan.FromSeconds(6)));
        }

        using var restarted = AppDriver.Launch(profile);
        OpenSettings(restarted);
        Assert.IsFalse(restarted.Element("MeetingDetectionSwitch").AsToggleButton().IsToggled);
    }

    [TestMethod]
    public void ClearedPromptShowsTheDefaultAgain()
    {
        using var profile = TestProfile.Create();
        using var app = AppDriver.Launch(profile);
        OpenSettings(app);

        Reveal(app, "SummaryPromptBox").Click();
        Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_A);
        Keyboard.Press(VirtualKeyShort.DELETE);
        Keyboard.Type(VirtualKeyShort.TAB);

        Assert.IsTrue(
            Retry.WhileFalse(() => TextOf(app, "SummaryPromptBox").StartsWith("Fasse das Meeting"), TimeSpan.FromSeconds(10)).Success,
            $"The prompt shows '{TextOf(app, "SummaryPromptBox")}'.");
    }

    [TestMethod]
    public void TakesTheNextCombinationAndRejectsOneWithoutModifier()
    {
        using var profile = TestProfile.Create();
        using var app = AppDriver.Launch(profile);
        OpenSettings(app);

        app.Element("HotkeyBox").Click();
        Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.F9);
        Assert.AreEqual("Strg + Umschalt + F9", TextOf(app, "HotkeyBox"));

        app.Element("HotkeyBox").Click();
        Keyboard.Type(VirtualKeyShort.KEY_R);

        Assert.AreEqual("Mindestens Strg, Alt oder Umschalt und eine weitere Taste.", NameOf(app.Element("HotkeyError").FindFirstDescendant(cf => cf.ByAutomationId("Message"))!));
        Assert.AreEqual("Strg + Umschalt + F9", TextOf(app, "HotkeyBox"));
    }

    [TestMethod]
    public void WithoutMeetingsTheSettingsCanBeLeftByBackButtonEscAndTheSettingsButton()
    {
        using var profile = TestProfile.Create();
        using var app = AppDriver.Launch(profile);
        app.Element("EmptyState");

        OpenSettings(app);
        UiActions.ClickWhenSettled(app.Element("SettingsBackButton"));
        app.Element("EmptyState");

        OpenSettings(app);
        Keyboard.Type(VirtualKeyShort.ESCAPE);
        app.Element("EmptyState");

        OpenSettings(app);
        Assert.IsTrue(app.Element("SettingsButton").AsToggleButton().IsToggled);
        UiActions.ClickWhenSettled(app.Element("SettingsButton"));
        app.Element("EmptyState");
        Assert.IsFalse(app.Element("SettingsButton").AsToggleButton().IsToggled);
    }
}
