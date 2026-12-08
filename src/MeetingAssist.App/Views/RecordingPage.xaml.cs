using MeetingAssist.Core.Recording;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace MeetingAssist.App.Views;

public sealed partial class RecordingPage : Page
{
    public RecordingPage()
    {
        ViewModel = App.Services.GetRequiredService<RecordingViewModel>();
        InitializeComponent();
    }

    public RecordingViewModel ViewModel { get; }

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
