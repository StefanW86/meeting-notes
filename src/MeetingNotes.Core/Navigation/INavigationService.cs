namespace MeetingNotes.Core.Navigation;

public interface INavigationService
{
    /// <summary>Raised after each navigation with its target.</summary>
    event EventHandler<NavigationTarget>? Navigated;

    void NavigateTo(NavigationTarget target, object? parameter = null);
}
