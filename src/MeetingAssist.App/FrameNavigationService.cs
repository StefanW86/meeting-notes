using MeetingAssist.Core.Navigation;
using Microsoft.UI.Xaml.Controls;

namespace MeetingAssist.App;

public sealed class FrameNavigationService(Frame frame) : INavigationService
{
    public void NavigateTo(NavigationTarget target) => frame.Navigate(PageType(target));

    private static Type PageType(NavigationTarget target) => target switch
    {
        _ => throw new ArgumentOutOfRangeException(nameof(target), target, null),
    };
}
