namespace MeetingAssist.Core.Navigation;

public interface INavigationService
{
    void NavigateTo(NavigationTarget target, object? parameter = null);
}
