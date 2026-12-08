using MeetingAssist.Core.Meetings;
using MeetingAssist.Core.Model;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace MeetingAssist.App.Views;

public sealed partial class MeetingPage : Page
{
    public MeetingPage() => InitializeComponent();

    public MeetingViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ViewModel = ActivatorUtilities.CreateInstance<MeetingViewModel>(App.Services, ((Meeting)e.Parameter).Id);
        Bindings.Update();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e) => ViewModel.Dispose();
}
