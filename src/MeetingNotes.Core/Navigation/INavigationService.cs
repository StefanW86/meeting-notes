namespace MeetingNotes.Core.Navigation;

public interface INavigationService
{
    void NavigateTo(NavigationTarget target, object? parameter = null);
}
