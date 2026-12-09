using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Data;
using MeetingAssist.Core.Meetings;
using MeetingAssist.Core.Navigation;
using MeetingAssist.Core.Recording;
using MeetingAssist.Core.Settings;

namespace MeetingAssist.Core.Shell;

/// <summary>The icon in the notification area with its menu, and the global shortcut. Start and stop act as the buttons in the window.</summary>
public sealed partial class TrayViewModel : ObservableObject
{
    private readonly RecordingService _recording;
    private readonly SidebarRecordingViewModel _sidebar;
    private readonly AppLifetime _lifetime;
    private readonly IHotkeyService _hotkeys;
    private readonly ISettingsStore _settings;
    private readonly IClipboard _clipboard;
    private readonly INavigationService _navigation;
    private readonly IAppShell _shell;
    private readonly IStrings _strings;

    public TrayViewModel(
        RecordingService recording,
        SidebarRecordingViewModel sidebar,
        AppLifetime lifetime,
        IHotkeyService hotkeys,
        ISettingsStore settings,
        IClipboard clipboard,
        INavigationService navigation,
        IAppShell shell,
        IStrings strings,
        IDispatcher dispatcher)
    {
        _recording = recording;
        _sidebar = sidebar;
        _lifetime = lifetime;
        _hotkeys = hotkeys;
        _settings = settings;
        _clipboard = clipboard;
        _navigation = navigation;
        _shell = shell;
        _strings = strings;

        // Busy at start: the app runs without a shortcut and the settings page says so.
        hotkeys.TryRegister(Hotkey.FromSettings(settings.Hotkey));
        hotkeys.Pressed += async (_, _) => await ToggleRecordingAsync();
        hotkeys.RegisteredChanged += (_, _) => OnPropertyChanged(nameof(HotkeyText));
        recording.RecordingStarted += (_, _) => dispatcher.Post(() => IsRecording = true);
        recording.RecordingStopped += (_, _) => dispatcher.Post(() => IsRecording = false);
        // The level report ticks about ten times per second, which keeps the elapsed time current.
        recording.Levels += (_, _) => dispatcher.Post(() => Elapsed = DurationFormat.Clock(recording.Elapsed));
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToolTip), nameof(StopText))]
    public partial bool IsRecording { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToolTip), nameof(StopText))]
    private partial string Elapsed { get; set; } = DurationFormat.Clock(TimeSpan.Zero);

    public string ToolTip => IsRecording ? _strings.Format("TrayToolTipRecording", Elapsed) : _strings.Get("AppTitle");

    public string StopText => _strings.Format("TrayStopRecordingText", Elapsed);

    public string HotkeyText => _hotkeys.Registered?.Display ?? string.Empty;

    [RelayCommand]
    private Task StartRecordingAsync() => _sidebar.StartCommand.ExecuteAsync(null);

    [RelayCommand]
    private Task StopRecordingAsync() => _sidebar.StopCommand.ExecuteAsync(null);

    [RelayCommand]
    private void CopyConsent() => _clipboard.SetText(_settings.ConsentText);

    [RelayCommand]
    private void Open() => _shell.ShowWindow();

    [RelayCommand]
    private void OpenSettings()
    {
        _shell.ShowWindow();
        _navigation.NavigateTo(NavigationTarget.Settings);
    }

    [RelayCommand]
    private Task ExitAsync() => _lifetime.ExitAsync();

    private Task ToggleRecordingAsync() => _recording.IsRecording ? StopRecordingAsync() : StartRecordingAsync();
}
