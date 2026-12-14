using MeetingNotes.Core.Meetings;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace MeetingNotes.App.Controls;

/// <summary>The participants of a meeting with the field to add one; Enter adds, the cross removes.</summary>
public sealed partial class ParticipantsView : UserControl
{
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel), typeof(ParticipantsViewModel), typeof(ParticipantsView), new PropertyMetadata(null, (d, _) => ((ParticipantsView)d).Bindings.Update()));

    public ParticipantsView() => InitializeComponent();

    /// <summary>Null while there is no meeting to show.</summary>
    public ParticipantsViewModel? ViewModel
    {
        get => (ParticipantsViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    // The id of the cross carries the name, which a template cannot compose.
    private void OnContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        var button = ((Grid)args.ItemContainer.ContentTemplateRoot).Children.OfType<Button>().Single();
        AutomationProperties.SetAutomationId(button, $"RemoveParticipant_{args.Item}");
    }

    private void OnRemoveClick(object sender, RoutedEventArgs e) => ViewModel!.RemoveCommand.Execute(((FrameworkElement)sender).Tag);

    private void OnQuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        ViewModel!.NewName = args.QueryText;
        ViewModel.AddCommand.Execute(null);
        if (ViewModel.Error is not null)
        {
            // The card can sit below the visible part of the page, where the user would not see why nothing was added.
            ErrorText.UpdateLayout();
            ErrorText.StartBringIntoView();
        }
    }
}
