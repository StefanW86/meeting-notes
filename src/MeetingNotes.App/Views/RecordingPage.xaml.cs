using MeetingNotes.App.Controls;
using MeetingNotes.Core.Recording;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Navigation;

namespace MeetingNotes.App.Views;

public sealed partial class RecordingPage : Page
{
    private bool _atEnd = true;

    public RecordingPage()
    {
        ViewModel = App.Services.GetRequiredService<RecordingViewModel>();
        // One page for the one view model: a page per navigation would leave the old ones subscribed to its live lines.
        NavigationCacheMode = NavigationCacheMode.Required;
        InitializeComponent();
        LiveScroller.ViewChanged += (_, e) =>
        {
            if (!e.IsIntermediate)
            {
                _atEnd = LiveScroller.VerticalOffset >= LiveScroller.ScrollableHeight - 1;
            }
        };
        // Follows the newest segment unless the user has scrolled up.
        LiveRepeater.SizeChanged += (_, _) =>
        {
            if (_atEnd)
            {
                // The scroller learns the new height of its content only in its own layout pass; without it, it would
                // scroll to the old end, and the view-changed handler would then take that for the user scrolling up.
                LiveScroller.UpdateLayout();
                LiveScroller.ChangeView(null, LiveScroller.ScrollableHeight, null, disableAnimation: true);
            }
        };
    }

    public RecordingViewModel ViewModel { get; }


    private void OnConfirmSpeakerClick(object sender, RoutedEventArgs e) => ViewModel.ConfirmSpeaker((long)((FrameworkElement)sender).Tag);

    private void OnSpeakerClick(object sender, RoutedEventArgs e) => FlyoutBase.ShowAttachedFlyout((FrameworkElement)sender);

    private void OnSpeakerFlyoutOpening(object sender, object e)
    {
        var flyout = (Flyout)sender;
        SpeakerPicker.Bind(flyout, ViewModel.OpenSpeakerPicker((long)((FrameworkElement)flyout.Target).Tag));
    }
}
