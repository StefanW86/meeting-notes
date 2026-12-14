using MeetingNotes.Core.Speakers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;

namespace MeetingNotes.App.Controls;

/// <summary>The content of the flyout that assigns the speaker of a section to a person; Enter in the name field assigns.</summary>
public sealed partial class SpeakerPicker : UserControl
{
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel), typeof(SpeakerPickerViewModel), typeof(SpeakerPicker), new PropertyMetadata(null, (d, _) => ((SpeakerPicker)d).Bindings.Update()));

    public SpeakerPicker()
    {
        InitializeComponent();
        Loaded += (_, _) => NameBox.Focus(FocusState.Programmatic);
        // The box lists nothing for an empty field until the user types; the names should be there when the field gets the focus.
        NameBox.GotFocus += (_, _) => NameBox.IsSuggestionListOpen = true;
    }

    public SpeakerPickerViewModel ViewModel
    {
        get => (SpeakerPickerViewModel)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    /// <summary>Shows the picker in the flyout and closes the flyout when it has assigned.</summary>
    public static void Bind(Flyout flyout, SpeakerPickerViewModel viewModel)
    {
        ((SpeakerPicker)flyout.Content).ViewModel = viewModel;
        viewModel.Assigned += (_, _) => flyout.Hide();
    }

    /// <summary>Whether the element is the speaker link or inside its flyout, whose clicks must not select the section.</summary>
    public static bool IsSpeakerInput(object source)
    {
        for (var element = source as DependencyObject; element is not null; element = VisualTreeHelper.GetParent(element))
        {
            if (element is HyperlinkButton or FlyoutPresenter)
            {
                return true;
            }
        }

        return false;
    }

    private void OnQuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        ViewModel.Name = args.QueryText;
        ViewModel.AssignCommand.Execute(null);
    }
}
