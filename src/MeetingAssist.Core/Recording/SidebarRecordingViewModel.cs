using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Meetings;
using MeetingAssist.Core.Navigation;

namespace MeetingAssist.Core.Recording;

/// <summary>The start button, or while recording the red block with elapsed time and stop button.</summary>
public sealed partial class SidebarRecordingViewModel : ObservableObject
{
    private readonly RecordingService _service;
    private readonly IDialogService _dialogs;
    private readonly INavigationService _navigation;
    private readonly IAppShell _shell;
    private readonly IHotkeyService _hotkeys;

    [ObservableProperty]
    public partial bool IsRecording { get; private set; }

    [ObservableProperty]
    public partial string ElapsedText { get; private set; } = DurationFormat.Clock(TimeSpan.Zero);

    public SidebarRecordingViewModel(
        RecordingService service,
        IDialogService dialogs,
        INavigationService navigation,
        MeetingListViewModel list,
        IHotkeyService hotkeys,
        IAppShell shell,
        IDispatcher dispatcher)
    {
        _service = service;
        _dialogs = dialogs;
        _navigation = navigation;
        _shell = shell;
        _hotkeys = hotkeys;
        hotkeys.RegisteredChanged += (_, _) => OnPropertyChanged(nameof(HotkeyText));
        service.RecordingStarted += (_, _) => dispatcher.Post(() =>
        {
            ElapsedText = DurationFormat.Clock(TimeSpan.Zero);
            IsRecording = true;
        });
        service.RecordingStopped += (_, _) => dispatcher.Post(() =>
        {
            IsRecording = false;
            list.Refresh();
        });
        // The level report ticks about ten times per second, which keeps the elapsed time current.
        service.Levels += (_, _) => dispatcher.Post(() => ElapsedText = DurationFormat.Clock(service.Elapsed));
    }

    public string HotkeyText => _hotkeys.Registered?.Display ?? string.Empty;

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

            if (result == RecordingStartResult.AlreadyRecording)
            {
                return;
            }

            // Started by the shortcut or the tray menu, the window may be hidden.
            _shell.ShowWindow();
            if (!await _dialogs.ShowStartFailedAsync(result))
            {
                return;
            }
        }
    }

    [RelayCommand]
    private async Task StopAsync()
    {
        if (!_service.IsRecording || _service.IsStopping)
        {
            return;
        }

        try
        {
            var meeting = await _service.StopAsync();
            _navigation.NavigateTo(NavigationTarget.Meeting, meeting);
        }
        catch (Exception)
        {
            _shell.ShowWindow();
            await _dialogs.ShowStopFailedAsync();
        }
    }
}
