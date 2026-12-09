using MeetingAssist.Core.Recording;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;

namespace MeetingAssist.App.Views;

public sealed partial class RecordingPage : Page
{
    public RecordingPage()
    {
        ViewModel = App.Services.GetRequiredService<RecordingViewModel>();
        InitializeComponent();
    }

    public RecordingViewModel ViewModel { get; }
}
