namespace MeetingNotes.Core.Navigation;

/// <summary>Pages of the content area; later tasks add their targets.</summary>
public enum NavigationTarget
{
    /// <summary>The running recording.</summary>
    Recording,

    /// <summary>A meeting; the parameter is its <see cref="Model.Meeting"/>.</summary>
    Meeting,

    /// <summary>The page shown while there is no meeting.</summary>
    Empty,

    Settings,

    People,
}
