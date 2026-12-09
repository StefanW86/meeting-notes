using MeetingAssist.Core.Meetings;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace MeetingAssist.App.Controls;

/// <summary>The title with the pencil: Enter confirms, Esc discards.</summary>
public sealed partial class EditableTitle : UserControl
{
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel), typeof(EditableTitleViewModel), typeof(EditableTitle), new PropertyMetadata(null, (d, _) => ((EditableTitle)d).Bindings.Update()));

    public static readonly DependencyProperty TitleAutomationIdProperty = DependencyProperty.Register(
        nameof(TitleAutomationId), typeof(string), typeof(EditableTitle), new PropertyMetadata(string.Empty, (d, e) =>
            AutomationProperties.SetAutomationId(((EditableTitle)d).TitleText, (string)e.NewValue)));

    public EditableTitle() => InitializeComponent();

    public EditableTitleViewModel ViewModel
    {
        get => (EditableTitleViewModel)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    public string TitleAutomationId
    {
        get => (string)GetValue(TitleAutomationIdProperty);
        set => SetValue(TitleAutomationIdProperty, value);
    }

    private void OnEditTitle(object sender, RoutedEventArgs e)
    {
        ViewModel.BeginEditTitleCommand.Execute(null);
        TitleTextBox.UpdateLayout();
        TitleTextBox.Focus(FocusState.Programmatic);
        TitleTextBox.SelectAll();
    }

    private void OnTitleKeyDown(object sender, KeyRoutedEventArgs e)
    {
        switch (e.Key)
        {
            case VirtualKey.Enter:
                ViewModel.CommitTitleCommand.Execute(null);
                e.Handled = true;
                break;
            case VirtualKey.Escape:
                ViewModel.CancelEditTitleCommand.Execute(null);
                e.Handled = true;
                break;
        }
    }
}
