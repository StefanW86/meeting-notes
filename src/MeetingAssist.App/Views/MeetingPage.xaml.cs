using MeetingAssist.Core.Meetings;
using MeetingAssist.Core.Model;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

namespace MeetingAssist.App.Views;

public sealed partial class MeetingPage : Page
{
    public MeetingPage() => InitializeComponent();

    public MeetingViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ViewModel = ActivatorUtilities.CreateInstance<MeetingViewModel>(App.Services, ((Meeting)e.Parameter).Id);
        Bindings.Update();
    }

    protected override async void OnNavigatingFrom(NavigatingCancelEventArgs e)
    {
        if (!ViewModel.HasUnsavedChanges)
        {
            return;
        }

        // A dialog cannot be awaited here: stop this navigation, and repeat it once the user agreed.
        e.Cancel = true;
        if (await ViewModel.ConfirmLeaveAsync())
        {
            Frame.Navigate(e.SourcePageType, e.Parameter);
        }
    }

    private void OnLineTapped(object sender, TappedRoutedEventArgs e) => ViewModel.Audio.Select((long)((FrameworkElement)sender).Tag);

    private void OnPlaySegmentClick(object sender, RoutedEventArgs e) => ViewModel.Audio.PlaySegment((long)((FrameworkElement)sender).Tag);

    protected override void OnNavigatedFrom(NavigationEventArgs e) => ViewModel.Dispose();
}
