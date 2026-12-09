using MeetingNotes.Core.Recording;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;

namespace MeetingNotes.App.Views;

public sealed partial class RecordingPage : Page
{
    public RecordingPage()
    {
        ViewModel = App.Services.GetRequiredService<RecordingViewModel>();
        InitializeComponent();
    }

    public RecordingViewModel ViewModel { get; }
}
