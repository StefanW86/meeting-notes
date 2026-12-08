using MeetingAssist.Core.Meetings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;

namespace MeetingAssist.App.Controls;

public sealed partial class MeetingListView : UserControl
{
    public MeetingListView()
    {
        ViewModel = App.Services.GetRequiredService<MeetingListViewModel>();
        InitializeComponent();
    }

    public MeetingListViewModel ViewModel { get; }

    private void OnItemClick(object sender, ItemClickEventArgs e) => ViewModel.OpenCommand.Execute(e.ClickedItem);
}
