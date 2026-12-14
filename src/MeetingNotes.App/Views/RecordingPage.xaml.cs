using MeetingNotes.Core.Recording;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;

namespace MeetingNotes.App.Views;

public sealed partial class RecordingPage : Page
{
    private bool _atEnd = true;

    public RecordingPage()
    {
        ViewModel = App.Services.GetRequiredService<RecordingViewModel>();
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
                LiveScroller.ChangeView(null, LiveScroller.ScrollableHeight, null, disableAnimation: true);
            }
        };
    }

    public RecordingViewModel ViewModel { get; }
}
