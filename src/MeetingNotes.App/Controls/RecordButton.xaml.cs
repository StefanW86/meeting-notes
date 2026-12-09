using MeetingNotes.Core.Recording;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace MeetingNotes.App.Controls;

public sealed partial class RecordButton : UserControl
{
    public RecordButton()
    {
        ViewModel = App.Services.GetRequiredService<SidebarRecordingViewModel>();
        InitializeComponent();
    }

    public SidebarRecordingViewModel ViewModel { get; }
}
