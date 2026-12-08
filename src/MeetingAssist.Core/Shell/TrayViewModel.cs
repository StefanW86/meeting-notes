using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Data;
using MeetingAssist.Core.Navigation;
using MeetingAssist.Core.Recording;

namespace MeetingAssist.Core.Shell;

/// <summary>The icon in the notification area, its tooltip and its menu.</summary>
public sealed partial class TrayViewModel : ObservableObject
{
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
    }

    public bool IsRecording => false;

    public string ToolTip => string.Empty;

    public string StopText => string.Empty;

    public string HotkeyText => string.Empty;

    [RelayCommand]
    private Task StartRecordingAsync() => Task.CompletedTask;

    [RelayCommand]
    private Task StopRecordingAsync() => Task.CompletedTask;

    [RelayCommand]
    private void CopyConsent()
    {
    }

    [RelayCommand]
    private void Open()
    {
    }

    [RelayCommand]
    private void OpenSettings()
    {
    }

    [RelayCommand]
    private Task ExitAsync() => Task.CompletedTask;
}
