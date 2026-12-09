namespace MeetingNotes.Core.Navigation;

public interface INavigationService
{
    /// <summary>Raised after each navigation with its target and parameter.</summary>
    event EventHandler<NavigatedEventArgs>? Navigated;

    void NavigateTo(NavigationTarget target, object? parameter = null);
}
