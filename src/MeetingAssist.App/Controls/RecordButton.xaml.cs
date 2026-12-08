using MeetingAssist.Core.Recording;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace MeetingAssist.App.Controls;

public sealed partial class RecordButton : UserControl
{
    public RecordButton()
    {
        ViewModel = App.Services.GetRequiredService<SidebarRecordingViewModel>();
        InitializeComponent();
    }

    public SidebarRecordingViewModel ViewModel { get; }
}
