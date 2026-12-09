using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Meetings;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.Navigation;
using MeetingNotes.Core.Recording;

namespace MeetingNotes.Core.Settings;

/// <summary>Opens the settings page and leaves it for the page shown before: the list alone gives no way back when it is empty.</summary>
public sealed partial class SettingsNavigation : ObservableObject
{
    private readonly INavigationService _navigation;
    private readonly RecordingService _recording;
    private readonly IMeetingRepository _meetings;
    private readonly MeetingListViewModel _list;
    private long? _previousMeetingId;
    private bool _isOpen;

    public SettingsNavigation(INavigationService navigation, RecordingService recording, IMeetingRepository meetings, MeetingListViewModel list)
    {
        _navigation = navigation;
        _recording = recording;
        _meetings = meetings;
        _list = list;
        navigation.Navigated += OnNavigated;
    }

    /// <summary>Bound two-way to the settings button, which toggles the page.</summary>
    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (value)
            {
                Open();
            }
            else
            {
                Close();
            }
        }
    }

    public void Open()
    {
        if (!_isOpen)
        {
            _navigation.NavigateTo(NavigationTarget.Settings);
        }
    }

    [RelayCommand]
    public void Close()
    {
        if (!_isOpen)
        {
            return;
        }

        if (_recording.IsRecording)
        {
            _navigation.NavigateTo(NavigationTarget.Recording);
        }
        else if (_previousMeetingId is { } id && _meetings.Get(id) is { } meeting)
        {
            _navigation.NavigateTo(NavigationTarget.Meeting, meeting);
        }
        else
        {
            _list.Refresh();
            _list.ShowFirst();
        }
    }

    private void OnNavigated(object? sender, NavigatedEventArgs e)
    {
        if (e.Target != NavigationTarget.Settings)
        {
            _previousMeetingId = (e.Parameter as Meeting)?.Id;
        }

        SetProperty(ref _isOpen, e.Target == NavigationTarget.Settings, nameof(IsOpen));
    }
}
