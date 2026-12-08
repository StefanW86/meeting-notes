using MeetingAssist.Core.Model;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace MeetingAssist.App.Views;

/// <summary>Placeholder until the meeting view exists.</summary>
public sealed partial class MeetingPage : Page
{
    public MeetingPage() => InitializeComponent();

    protected override void OnNavigatedTo(NavigationEventArgs e) => MeetingTitleText.Text = ((Meeting)e.Parameter).Title;
}
