using MeetingNotes.App.Controls;
using MeetingNotes.Core.Meetings;
using MeetingNotes.Core.Model;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

namespace MeetingNotes.App.Views;

public sealed partial class MeetingPage : Page
{
    private readonly TappedEventHandler _lineTapped;

    public MeetingPage()
    {
        _lineTapped = OnLineTapped;
        InitializeComponent();
    }

    public MeetingViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ViewModel = ActivatorUtilities.CreateInstance<MeetingViewModel>(App.Services, ((Meeting)e.Parameter).Id);
        Bindings.Update();
        if (ViewModel.JumpSegmentId is { } segmentId)
        {
            ScrollToSection(segmentId);
        }
    }

    // The sections are realized on demand; the layout has to know the section before it can be brought into view.
    private void ScrollToSection(long segmentId)
    {
        var index = ViewModel.Lines.ToList().FindIndex(line => line.Id == segmentId);
        if (index < 0)
        {
            return;
        }

        UpdateLayout();
        var section = TranscriptRepeater.GetOrCreateElement(index);
        TranscriptRepeater.UpdateLayout();
        section.StartBringIntoView(new BringIntoViewOptions { AnimationDesired = false });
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

    // Selectable text marks Tapped as handled; a plain click must still select the section, a drag to select must not.
    // Loaded fires again when the repeater reuses the element: replace the handler instead of adding another.
    private void OnLineLoaded(object sender, RoutedEventArgs e)
    {
        var line = (UIElement)sender;
        line.RemoveHandler(TappedEvent, _lineTapped);
        line.AddHandler(TappedEvent, _lineTapped, handledEventsToo: true);
    }

    private void OnLineTapped(object sender, TappedRoutedEventArgs e)
    {
        if (!SpeakerPicker.IsSpeakerInput(e.OriginalSource))
        {
            ViewModel.Audio.Select((long)((FrameworkElement)sender).Tag);
        }
    }

    private void OnConfirmSpeakerClick(object sender, RoutedEventArgs e) => ViewModel.ConfirmSpeaker((long)((FrameworkElement)sender).Tag);

    private void OnEditParticipantsClick(object sender, RoutedEventArgs e) => FlyoutBase.ShowAttachedFlyout((FrameworkElement)sender);

    private void OnSpeakerClick(object sender, RoutedEventArgs e) => FlyoutBase.ShowAttachedFlyout((FrameworkElement)sender);

    private void OnSpeakerFlyoutOpening(object sender, object e)
    {
        var flyout = (Flyout)sender;
        SpeakerPicker.Bind(flyout, ViewModel.OpenSpeakerPicker((long)((FrameworkElement)flyout.Target).Tag));
    }

    private void OnPlaySegmentClick(object sender, RoutedEventArgs e) => ViewModel.Audio.PlaySegment((long)((FrameworkElement)sender).Tag);

    protected override void OnNavigatedFrom(NavigationEventArgs e) => ViewModel.Dispose();
}
