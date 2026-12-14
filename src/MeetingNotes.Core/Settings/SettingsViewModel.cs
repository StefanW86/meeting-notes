using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.OpenAi;
using MeetingNotes.Core.Recording;

namespace MeetingNotes.Core.Settings;

/// <summary>The settings page: every change is stored at once. The key never leaves the store; only its mask is shown.</summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsStore _settings;
    private readonly IApiKeyStore _keys;
    private readonly IOpenAiClient _openAi;
    private readonly IHotkeyService _hotkeys;
    private readonly IStartupService _startup;
    private readonly IStrings _strings;
    private readonly MicrophoneOption? _missingMicrophone;
    private MicrophoneOption _selectedMicrophone;
    private bool _recordMicrophone;
    private bool _voiceRecognition;
    private bool _meetingDetection;
    private RetentionOption _selectedRetention;
    private bool _startWithWindows;
    private bool _keepInTray;
    private string _consentText;
    private string _summaryPrompt;

    public SettingsViewModel(
        ISettingsStore settings,
        IApiKeyStore keys,
        IOpenAiClient openAi,
        IAudioDevices devices,
        IHotkeyService hotkeys,
        IStartupService startup,
        IStrings strings)
    {
        _settings = settings;
        _keys = keys;
        _openAi = openAi;
        _hotkeys = hotkeys;
        _startup = startup;
        _strings = strings;

        StoredKeyMask = _keys.Get() is { } key ? ApiKeyMask.Of(key) : string.Empty;

        var options = new List<MicrophoneOption> { new(string.Empty, strings.Get("DefaultMicrophone")) };
        options.AddRange(devices.GetMicrophones().Select(device => new MicrophoneOption(device.Id, device.Name)));
        var storedId = settings.MicrophoneDeviceId;
        if (storedId.Length > 0 && options.All(option => option.Id != storedId))
        {
            _missingMicrophone = new MicrophoneOption(storedId, strings.Format("MicrophoneNotConnected", settings.MicrophoneDeviceName is { Length: > 0 } name ? name : storedId));
            options.Add(_missingMicrophone);
        }

        Microphones = new ReadOnlyCollection<MicrophoneOption>(options);
        _selectedMicrophone = options.Single(option => option.Id == storedId);

        _recordMicrophone = settings.RecordMicrophone;
        _voiceRecognition = settings.VoiceRecognition;
        _meetingDetection = settings.MeetingDetection;

        HotkeyDisplay = Hotkey.FromSettings(settings.Hotkey).Display;
        HotkeyError = hotkeys.Registered is null ? strings.Get("HotkeyInUse") : string.Empty;

        RetentionOptions = SettingsDefaults.AllowedRetentionDays.Select(days => new RetentionOption(days, strings.Format("RetentionDays", days))).ToList();
        _selectedRetention = RetentionOptions.Single(option => option.Days == settings.AudioRetentionDays);

        var state = startup.GetState();
        IsStartupAvailable = state is StartupState.Enabled or StartupState.Disabled;
        IsStartupDisabledByUser = state == StartupState.DisabledByUser;
        _startWithWindows = state == StartupState.Enabled;
        _keepInTray = settings.KeepRunningInTray;
        _consentText = settings.ConsentText;
        _summaryPrompt = settings.SummaryPrompt;
        AppVersion = strings.Format("AppVersion", typeof(SettingsViewModel).Assembly.GetName().Version!.ToString(3));
    }

    /// <summary>Only what the user has just typed; a stored key shows as <see cref="StoredKeyMask"/>.</summary>
    [ObservableProperty]
    public partial string ApiKeyInput { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StoredKeyMask { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ApiKeyStatus), nameof(IsApiKeyValid), nameof(IsApiKeyInvalid), nameof(IsApiKeyUnreachable))]
    public partial KeyValidationResult? ApiKeyResult { get; private set; }

    public string ApiKeyStatus => ApiKeyResult switch
    {
        KeyValidationResult.Valid => _strings.Get("ApiKeyValid"),
        KeyValidationResult.Invalid => _strings.Get("ApiKeyInvalid"),
        KeyValidationResult.Unreachable => _strings.Get("ApiKeyUnreachable"),
        _ => string.Empty,
    };

    public bool IsApiKeyValid => ApiKeyResult == KeyValidationResult.Valid;

    public bool IsApiKeyInvalid => ApiKeyResult == KeyValidationResult.Invalid;

    public bool IsApiKeyUnreachable => ApiKeyResult == KeyValidationResult.Unreachable;

    public bool RecordMicrophone
    {
        get => _recordMicrophone;
        set
        {
            if (SetProperty(ref _recordMicrophone, value))
            {
                _settings.RecordMicrophone = value;
            }
        }
    }

    public bool VoiceRecognition
    {
        get => _voiceRecognition;
        set
        {
            if (SetProperty(ref _voiceRecognition, value))
            {
                _settings.VoiceRecognition = value;
            }
        }
    }

    public bool MeetingDetection
    {
        get => _meetingDetection;
        set
        {
            if (SetProperty(ref _meetingDetection, value))
            {
                _settings.MeetingDetection = value;
            }
        }
    }

    public IReadOnlyList<MicrophoneOption> Microphones { get; }

    public MicrophoneOption SelectedMicrophone
    {
        get => _selectedMicrophone;
        set
        {
            // The ComboBox briefly reports no selection while its items are replaced.
            if (value is null || !SetProperty(ref _selectedMicrophone, value))
            {
                return;
            }

            _settings.MicrophoneDeviceId = value.Id;
            if (value != _missingMicrophone)
            {
                _settings.MicrophoneDeviceName = value.Id.Length > 0 ? value.Name : string.Empty;
            }

            OnPropertyChanged(nameof(IsMicrophoneMissing));
        }
    }

    public bool IsMicrophoneMissing => _selectedMicrophone == _missingMicrophone;

    [ObservableProperty]
    public partial string HotkeyDisplay { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHotkeyError))]
    public partial string HotkeyError { get; private set; } = string.Empty;

    public bool HasHotkeyError => HotkeyError.Length > 0;

    public IReadOnlyList<RetentionOption> RetentionOptions { get; }

    public RetentionOption SelectedRetention
    {
        get => _selectedRetention;
        set
        {
            if (value is null || !SetProperty(ref _selectedRetention, value))
            {
                return;
            }

            _settings.AudioRetentionDays = value.Days;
        }
    }

    public bool IsStartupAvailable { get; }

    public bool IsStartupDisabledByUser { get; }

    public bool StartWithWindows
    {
        get => _startWithWindows;
        set
        {
            if (!SetProperty(ref _startWithWindows, value))
            {
                return;
            }

            _startup.SetEnabled(value);
            _settings.StartWithWindows = value;
        }
    }

    public bool KeepInTray
    {
        get => _keepInTray;
        set
        {
            if (SetProperty(ref _keepInTray, value))
            {
                _settings.KeepRunningInTray = value;
            }
        }
    }

    public string ConsentText
    {
        get => _consentText;
        set
        {
            _settings.ConsentText = value;
            _consentText = _settings.ConsentText;
            OnPropertyChanged();
        }
    }

    public string SummaryPrompt
    {
        get => _summaryPrompt;
        set
        {
            _settings.SummaryPrompt = value;
            _summaryPrompt = _settings.SummaryPrompt;
            OnPropertyChanged();
        }
    }

    public string AppVersion { get; }

    [RelayCommand]
    private async Task SaveApiKeyAsync()
    {
        var key = ApiKeyInput.Trim();
        if (key.Length == 0)
        {
            return;
        }

        _keys.Set(key);
        ApiKeyInput = string.Empty;
        StoredKeyMask = ApiKeyMask.Of(key);
        await ValidateAsync(key);
    }

    [RelayCommand]
    private async Task ValidateApiKeyAsync()
    {
        if (_keys.Get() is { } key)
        {
            await ValidateAsync(key);
        }
    }

    [RelayCommand]
    private void RemoveApiKey()
    {
        _keys.Clear();
        ApiKeyInput = string.Empty;
        StoredKeyMask = string.Empty;
        ApiKeyResult = null;
    }

    /// <param name="combination">The pressed keys, e.g. <c>Ctrl+Shift+F9</c>.</param>
    [RelayCommand]
    private void ChangeHotkey(string combination)
    {
        var hotkey = Hotkey.Parse(combination);
        if (hotkey is null)
        {
            HotkeyError = _strings.Get("HotkeyTooFewKeys");
        }
        else if (hotkey != _hotkeys.Registered && _hotkeys.TryRegister(hotkey) == HotkeyRegistration.InUse)
        {
            HotkeyError = _strings.Get("HotkeyInUse");
        }
        else
        {
            _settings.Hotkey = hotkey.ToString();
            HotkeyDisplay = hotkey.Display;
            HotkeyError = string.Empty;
        }
    }

    [RelayCommand]
    private void DismissHotkeyError() => HotkeyError = string.Empty;

    [RelayCommand]
    private void ResetConsent() => ConsentText = SettingsDefaults.ConsentText;

    [RelayCommand]
    private void ResetPrompt() => SummaryPrompt = SettingsDefaults.SummaryPrompt;

    private async Task ValidateAsync(string key)
    {
        ApiKeyResult = null;
        ApiKeyResult = await _openAi.ValidateKeyAsync(key);
    }
}
