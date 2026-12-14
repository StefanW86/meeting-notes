namespace MeetingNotes.Core.Teams;

/// <summary>The Windows notifications about a Teams meeting; a new one replaces the shown one.</summary>
public interface IMeetingNotifications
{
    /// <summary>Raised on a background thread.</summary>
    event EventHandler? StartRequested;

    /// <summary>Raised on a background thread.</summary>
    event EventHandler? ContinueRequested;

    void ShowMeetingStarted();

    void ShowStopCountdown(int seconds);

    void Clear();
}
