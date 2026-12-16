namespace MeetingNotes.Core.Teams;

/// <summary>The Windows notifications about a Teams meeting; a new one replaces the shown one.</summary>
public interface IMeetingNotifications
{
    /// <summary>Raised on a background thread.</summary>
    event EventHandler? StartRequested;

    void ShowMeetingStarted();

    void Clear();
}
