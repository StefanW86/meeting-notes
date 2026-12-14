using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.OpenAi;
using MeetingNotes.Core.Settings;
using MeetingNotes.Tests.Meetings;
using MeetingNotes.Tests.Recording;
using MeetingNotes.TestSupport;

namespace MeetingNotes.Tests.Settings;

[TestClass]
public sealed class SettingsViewModelTests : MeetingsTestBase
{
    private const string Models = "/v1/models";

    private FakeHotkeys _hotkeys = null!;

    private SettingsViewModel Create(StartupState startup = StartupState.Disabled, FakeStartup? service = null, string? baseUrl = null, bool hotkeyInUseAtStart = false)
    {
        _hotkeys = new FakeHotkeys();
        if (hotkeyInUseAtStart)
        {
            _hotkeys.Registered = null;
        }

        return new SettingsViewModel(
            Settings,
            Keys,
            new OpenAiClient(baseUrl ?? Stub.BaseUrl, Keys, timeout: null),
            new FakeDevices(),
            _hotkeys,
            service ?? new FakeStartup(startup),
            ResxStrings.Instance);
    }

    [TestMethod]
    public async Task SavingTheTrimmedKeyStoresItAndShowsValid()
    {
        Keys.Clear();
        Stub.Enqueue(Models, 200, "{}");
        var viewModel = Create();
        viewModel.ApiKeyInput = "  sk-test  ";

        await viewModel.SaveApiKeyCommand.ExecuteAsync(null);

        Assert.AreEqual("sk-test", Keys.Get());
        Assert.AreEqual("Gültig", viewModel.ApiKeyStatus);
        Assert.AreEqual(string.Empty, viewModel.ApiKeyInput);
        Assert.AreEqual("••••••••", viewModel.StoredKeyMask);
    }

    [TestMethod]
    public async Task RejectedKeyStaysStoredAndShowsInvalid()
    {
        Keys.Clear();
        Stub.Enqueue(Models, 401, "{}");
        var viewModel = Create();
        viewModel.ApiKeyInput = "sk-test";

        await viewModel.SaveApiKeyCommand.ExecuteAsync(null);

        Assert.AreEqual("sk-test", Keys.Get());
        Assert.AreEqual("Ungültig", viewModel.ApiKeyStatus);
    }

    [TestMethod]
    public async Task UnreachableOpenAiKeepsTheKeyAndShowsTheWarning()
    {
        Keys.Clear();
        var stopped = new OpenAiStub();
        var baseUrl = stopped.BaseUrl;
        stopped.Dispose();
        var viewModel = Create(baseUrl: baseUrl);
        viewModel.ApiKeyInput = "sk-test";

        await viewModel.SaveApiKeyCommand.ExecuteAsync(null);

        Assert.AreEqual("sk-test", Keys.Get());
        Assert.AreEqual("OpenAI nicht erreichbar", viewModel.ApiKeyStatus);
    }

    [TestMethod]
    public async Task BlankInputIsNotSaved()
    {
        Keys.Set("sk-old");
        var viewModel = Create();
        viewModel.ApiKeyInput = "   ";

        await viewModel.SaveApiKeyCommand.ExecuteAsync(null);

        Assert.AreEqual("sk-old", Keys.Get());
        Assert.AreEqual(string.Empty, viewModel.ApiKeyStatus);
        Assert.IsEmpty(Stub.Requests);
    }

    [TestMethod]
    public async Task ValidatingChecksTheStoredKey()
    {
        Keys.Set("sk-stored");
        Stub.Enqueue(Models, 200, "{}");
        var viewModel = Create();

        await viewModel.ValidateApiKeyCommand.ExecuteAsync(null);

        Assert.AreEqual("Gültig", viewModel.ApiKeyStatus);
        Assert.AreEqual("Bearer sk-stored", Stub.Requests.Single().Authorization);
    }

    [TestMethod]
    public void ShowsOnlyTheMaskOfAStoredKeyAndRemovingEmptiesTheVault()
    {
        Keys.Set("sk-abcdefgh3fQa");
        var viewModel = Create();
        Assert.AreEqual("••••••••3fQa", viewModel.StoredKeyMask);
        Assert.AreEqual(string.Empty, viewModel.ApiKeyInput);

        viewModel.RemoveApiKeyCommand.Execute(null);

        Assert.IsNull(Keys.Get());
        Assert.AreEqual(string.Empty, viewModel.StoredKeyMask);
        Assert.AreEqual(string.Empty, viewModel.ApiKeyInput);
        Assert.AreEqual(string.Empty, viewModel.ApiKeyStatus);
    }

    [TestMethod]
    public void MissingMicrophoneIsListedAsNotConnectedAndSelectedWithHint()
    {
        Settings.MicrophoneDeviceId = "mic-gone";

        var viewModel = Create();

        Assert.AreEqual("mic-gone (nicht verbunden)", viewModel.SelectedMicrophone.Name);
        Assert.IsTrue(viewModel.IsMicrophoneMissing);
        CollectionAssert.AreEqual(
            new[] { "Standard-Kommunikationsgerät", "Headset", "mic-gone (nicht verbunden)" },
            viewModel.Microphones.Select(microphone => microphone.Name).ToArray());
    }

    [TestMethod]
    public void MissingMicrophoneIsListedWithItsStoredName()
    {
        Settings.MicrophoneDeviceId = "mic-gone";
        Settings.MicrophoneDeviceName = "USB-Mikrofon";

        var viewModel = Create();

        Assert.AreEqual("USB-Mikrofon (nicht verbunden)", viewModel.SelectedMicrophone.Name);
    }

    [TestMethod]
    public void ChosenMicrophoneIsStored()
    {
        var viewModel = Create();
        Assert.AreEqual("Standard-Kommunikationsgerät", viewModel.SelectedMicrophone.Name);
        Assert.IsFalse(viewModel.IsMicrophoneMissing);

        viewModel.SelectedMicrophone = viewModel.Microphones.Single(microphone => microphone.Name == "Headset");

        Assert.AreEqual("mic-1", Settings.MicrophoneDeviceId);
        Assert.AreEqual("Headset", Settings.MicrophoneDeviceName);
    }

    [TestMethod]
    public void ValidFreeCombinationIsStoredAndShown()
    {
        var viewModel = Create();

        viewModel.ChangeHotkeyCommand.Execute("Ctrl+Shift+F9");

        Assert.AreEqual("Ctrl+Shift+F9", Settings.Hotkey);
        Assert.AreEqual("Strg + Umschalt + F9", viewModel.HotkeyDisplay);
        Assert.AreEqual(string.Empty, viewModel.HotkeyError);
    }

    [TestMethod]
    public void CombinationWithoutModifierIsRejectedAndOldOneStays()
    {
        var viewModel = Create();

        viewModel.ChangeHotkeyCommand.Execute("R");

        Assert.AreEqual("Ctrl+Alt+R", Settings.Hotkey);
        Assert.AreEqual("Strg + Alt + R", viewModel.HotkeyDisplay);
        Assert.AreEqual("Mindestens Strg, Alt oder Umschalt und eine weitere Taste.", viewModel.HotkeyError);
        Assert.IsEmpty(_hotkeys.Tried);
    }

    [TestMethod]
    public void CombinationInUseIsRejectedAndOldOneStays()
    {
        var viewModel = Create();
        _hotkeys.Answer = HotkeyRegistration.InUse;

        viewModel.ChangeHotkeyCommand.Execute("Ctrl+Shift+F9");

        Assert.AreEqual("Ctrl+Alt+R", Settings.Hotkey);
        Assert.AreEqual("Strg + Alt + R", viewModel.HotkeyDisplay);
        Assert.AreEqual("Diese Kombination wird schon von einem anderen Programm verwendet.", viewModel.HotkeyError);
    }

    [TestMethod]
    public void StoredCombinationInUseAtStartShowsErrorAtTheField()
    {
        var viewModel = Create(hotkeyInUseAtStart: true);

        Assert.AreEqual("Strg + Alt + R", viewModel.HotkeyDisplay);
        Assert.AreEqual("Diese Kombination wird schon von einem anderen Programm verwendet.", viewModel.HotkeyError);
    }

    [TestMethod]
    public void StoredCombinationThatIsFreeAgainCanBeChosenAgain()
    {
        var viewModel = Create(hotkeyInUseAtStart: true);

        viewModel.ChangeHotkeyCommand.Execute("Ctrl+Alt+R");

        Assert.AreEqual("Ctrl+Alt+R", Assert.ContainsSingle(_hotkeys.Tried).ToString());
        Assert.AreEqual(string.Empty, viewModel.HotkeyError);
    }

    [TestMethod]
    public void AcceptedCombinationClearsEarlierError()
    {
        var viewModel = Create();
        viewModel.ChangeHotkeyCommand.Execute("R");

        viewModel.ChangeHotkeyCommand.Execute("Ctrl+Shift+F9");

        Assert.AreEqual(string.Empty, viewModel.HotkeyError);
    }

    [TestMethod]
    public void ChosenRetentionIsStored()
    {
        var viewModel = Create();
        CollectionAssert.AreEqual(new[] { "7 Tage", "14 Tage", "30 Tage", "90 Tage" }, viewModel.RetentionOptions.Select(option => option.Label).ToArray());
        Assert.AreEqual("30 Tage", viewModel.SelectedRetention.Label);

        viewModel.SelectedRetention = viewModel.RetentionOptions.Single(option => option.Days == 14);

        Assert.AreEqual(14, Settings.AudioRetentionDays);
    }

    [TestMethod]
    public void ClearedPromptShowsTheDefaultAfterLeavingTheField()
    {
        var viewModel = Create();
        viewModel.SummaryPrompt = "Kurz.";
        Assert.AreEqual("Kurz.", Settings.SummaryPrompt);

        viewModel.SummaryPrompt = string.Empty;

        Assert.AreEqual(SettingsDefaults.SummaryPrompt, viewModel.SummaryPrompt);
    }

    [TestMethod]
    public void ClearedPromptRaisesChangeEvenWhenItWasTheDefault()
    {
        var viewModel = Create();
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        viewModel.SummaryPrompt = string.Empty;

        CollectionAssert.Contains(raised, nameof(SettingsViewModel.SummaryPrompt));
    }

    [TestMethod]
    public void ResetRestoresTheDefaultTexts()
    {
        var viewModel = Create();
        viewModel.SummaryPrompt = "Kurz.";
        viewModel.ConsentText = "Hallo.";

        viewModel.ResetPromptCommand.Execute(null);
        viewModel.ResetConsentCommand.Execute(null);

        Assert.AreEqual(SettingsDefaults.SummaryPrompt, viewModel.SummaryPrompt);
        Assert.AreEqual(SettingsDefaults.SummaryPrompt, Settings.SummaryPrompt);
        Assert.AreEqual(SettingsDefaults.ConsentText, viewModel.ConsentText);
        Assert.AreEqual(SettingsDefaults.ConsentText, Settings.ConsentText);
    }

    [TestMethod]
    public void MicrophoneSwitchIsStored()
    {
        var viewModel = Create();
        Assert.IsTrue(viewModel.RecordMicrophone);

        viewModel.RecordMicrophone = false;

        Assert.IsFalse(Settings.RecordMicrophone);
    }

    [TestMethod]
    public void VoiceRecognitionSwitchIsStored()
    {
        var viewModel = Create();
        Assert.IsTrue(viewModel.VoiceRecognition);

        viewModel.VoiceRecognition = false;

        Assert.IsFalse(Settings.VoiceRecognition);
    }

    [TestMethod]
    public void MeetingDetectionSwitchIsStored()
    {
        var viewModel = Create();
        Assert.IsTrue(viewModel.MeetingDetection);

        viewModel.MeetingDetection = false;

        Assert.IsFalse(Settings.MeetingDetection);
        Assert.IsFalse(Create().MeetingDetection);
    }

    [TestMethod]
    public void DefaultConsentTextMentionsTheVoiceRecognition()
    {
        StringAssert.Contains(SettingsDefaults.ConsentText, "Stimmen den Sprechern zugeordnet");
    }

    [TestMethod]
    public void TrayChoiceIsStored()
    {
        var viewModel = Create();
        Assert.IsTrue(viewModel.KeepInTray);

        viewModel.KeepInTray = false;

        Assert.IsFalse(Settings.KeepRunningInTray);
    }

    [TestMethod]
    public void StartupDisabledByUserShowsSwitchOffAndDisabledWithHint()
    {
        var viewModel = Create(StartupState.DisabledByUser);

        Assert.IsFalse(viewModel.StartWithWindows);
        Assert.IsFalse(viewModel.IsStartupAvailable);
        Assert.IsTrue(viewModel.IsStartupDisabledByUser);
    }

    [TestMethod]
    public void UnavailableStartupDisablesTheSwitchWithoutHint()
    {
        var viewModel = Create(StartupState.Unavailable);

        Assert.IsFalse(viewModel.IsStartupAvailable);
        Assert.IsFalse(viewModel.IsStartupDisabledByUser);
    }

    [TestMethod]
    public void SwitchingStartupOnCallsTheService()
    {
        var service = new FakeStartup(StartupState.Disabled);
        var viewModel = Create(service: service);
        Assert.IsTrue(viewModel.IsStartupAvailable);

        viewModel.StartWithWindows = true;

        CollectionAssert.AreEqual(new[] { true }, service.Set);
        Assert.IsTrue(Settings.StartWithWindows);
    }

    [TestMethod]
    public void ShowsEnabledStartupAsOn() => Assert.IsTrue(Create(StartupState.Enabled).StartWithWindows);
}
