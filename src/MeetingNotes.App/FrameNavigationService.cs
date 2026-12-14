using MeetingNotes.App.Views;
using MeetingNotes.Core.Navigation;
using Microsoft.UI.Xaml.Controls;

namespace MeetingNotes.App;

/// <param name="frame">Resolved on use: the window that owns the frame creates this service's consumers while it is built.</param>
public sealed class FrameNavigationService(Func<Frame> frame) : INavigationService
{
    public event EventHandler<NavigatedEventArgs>? Navigated;

    public void NavigateTo(NavigationTarget target, object? parameter = null)
    {
        frame().Navigate(PageType(target), parameter);
        Navigated?.Invoke(this, new NavigatedEventArgs(target, parameter));
    }

    private static Type PageType(NavigationTarget target) => target switch
    {
        NavigationTarget.Recording => typeof(RecordingPage),
        NavigationTarget.Meeting => typeof(MeetingPage),
        NavigationTarget.Empty => typeof(EmptyPage),
        NavigationTarget.Settings => typeof(SettingsPage),
        NavigationTarget.People => typeof(PeoplePage),
        _ => throw new ArgumentOutOfRangeException(nameof(target), target, null),
    };
}
