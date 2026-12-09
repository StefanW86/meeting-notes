using MeetingAssist.Core.Data;

namespace MeetingAssist.Tests.Data;

[TestClass]
public sealed class SettingsStoreTests : DataTestBase
{
    private SettingsStore Settings => new(Db);

    [TestMethod]
    public void WithoutStoredValuesDefaultsApply()
    {
        var settings = Settings;

        Assert.AreEqual("", settings.MicrophoneDeviceId);
        Assert.AreEqual("Ctrl+Alt+R", settings.Hotkey);
        Assert.AreEqual(30, settings.AudioRetentionDays);
        Assert.IsFalse(settings.StartWithWindows);
        Assert.IsTrue(settings.KeepRunningInTray);
        Assert.StartsWith("Hinweis: Ich lasse dieses Meeting", settings.ConsentText);
        Assert.StartsWith("Fasse das Meeting in der Sprache des Transkripts zusammen.", settings.SummaryPrompt);
    }

    [TestMethod]
    public void StoredValuesSurviveReopening()
    {
        var settings = Settings;
        settings.Hotkey = "Ctrl+Shift+M";
        settings.AudioRetentionDays = 90;
        settings.StartWithWindows = true;
        settings.KeepRunningInTray = false;
        settings.MicrophoneDeviceId = "{abc}";

        var reopened = new SettingsStore(new Database(ProfileFolder));

        Assert.AreEqual("Ctrl+Shift+M", reopened.Hotkey);
        Assert.AreEqual(90, reopened.AudioRetentionDays);
        Assert.IsTrue(reopened.StartWithWindows);
        Assert.IsFalse(reopened.KeepRunningInTray);
        Assert.AreEqual("{abc}", reopened.MicrophoneDeviceId);
    }

    [TestMethod]
    public void RetentionOutsideAllowedValuesIsRejected()
    {
        var settings = Settings;

        Assert.Throws<ArgumentOutOfRangeException>(() => settings.AudioRetentionDays = 5);

        Assert.AreEqual(30, settings.AudioRetentionDays);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void BlankPromptAndConsentTextReadAsDefault(string blank)
    {
        var settings = Settings;
        settings.SummaryPrompt = blank;
        settings.ConsentText = blank;

        Assert.AreEqual(SettingsDefaults.SummaryPrompt, settings.SummaryPrompt);
        Assert.AreEqual(SettingsDefaults.ConsentText, settings.ConsentText);
    }

    [TestMethod]
    public void CustomPromptIsStored()
    {
        var settings = Settings;
        settings.SummaryPrompt = "Kurz bitte";

        Assert.AreEqual("Kurz bitte", settings.SummaryPrompt);
    }
}
