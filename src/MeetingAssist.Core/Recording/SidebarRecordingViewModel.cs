using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Data;
using MeetingAssist.Core.Meetings;
using MeetingAssist.Core.Navigation;

namespace MeetingAssist.Core.Recording;

/// <summary>The start button, or while recording the red block with elapsed time and stop button.</summary>
public sealed partial class SidebarRecordingViewModel : ObservableObject
{
    private readonly RecordingService _service;
    private readonly IDialogService _dialogs;
    private readonly INavigationService _navigation;

    [ObservableProperty]
    public partial bool IsRecording { get; private set; }

    [ObservableProperty]
    public partial string ElapsedText { get; private set; } = Format(TimeSpan.Zero);

    public SidebarRecordingViewModel(
        RecordingService service,
        IDialogService dialogs,
        INavigationService navigation,
        MeetingListViewModel list,
        ISettingsStore settings,
        IAppShell shell,
        IDispatcher dispatcher)
    {
        _service = service;
        _dialogs = dialogs;
        _navigation = navigation;
        HotkeyText = settings.Hotkey;
        service.RecordingStarted += (_, _) => dispatcher.Post(() =>
        {
            ElapsedText = Format(TimeSpan.Zero);
            IsRecording = true;
        });
        service.RecordingStopped += (_, _) => dispatcher.Post(() =>
        {
            IsRecording = false;
            list.Refresh();
        });
        // The level report ticks about ten times per second, which keeps the elapsed time current.
        service.Levels += (_, _) => dispatcher.Post(() => ElapsedText = Format(service.Elapsed));
    }

    public string HotkeyText { get; }

    [RelayCommand]
    private async Task StartAsync()
    {
        while (true)
        {
            var result = await _service.StartAsync();
            if (result == RecordingStartResult.Started)
            {
                _navigation.NavigateTo(NavigationTarget.Recording);
                return;
            }

            if (result == RecordingStartResult.AlreadyRecording || !await _dialogs.ShowStartFailedAsync(result))
            {
                return;
            }
        }
    }

    [RelayCommand]
    private async Task StopAsync()
    {
        try
        {
            var meeting = await _service.StopAsync();
            _navigation.NavigateTo(NavigationTarget.Meeting, meeting);
        }
        catch (Exception)
        {
            await _dialogs.ShowStopFailedAsync();
        }
    }

    private static string Format(TimeSpan elapsed) => $"{(int)elapsed.TotalHours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";
}
