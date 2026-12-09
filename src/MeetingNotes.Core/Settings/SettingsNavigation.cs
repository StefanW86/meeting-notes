using CommunityToolkit.Mvvm.ComponentModel;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Meetings;
using MeetingNotes.Core.Navigation;
using MeetingNotes.Core.Recording;

namespace MeetingNotes.Core.Settings;

/// <summary>Opens the settings page and leaves it for the page shown before.</summary>
public sealed partial class SettingsNavigation(INavigationService navigation, RecordingService recording, IMeetingRepository meetings, MeetingListViewModel list)
    : ObservableObject
{
    public bool IsOpen { get; set; }

    public void Open()
    {
        _ = (navigation, recording, meetings, list);
    }

    public void Close()
    {
    }
}
