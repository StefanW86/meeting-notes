using MeetingNotes.Core.People;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace MeetingNotes.App.Views;

public sealed partial class PeoplePage : Page
{
    public PeoplePage()
    {
        ViewModel = App.Services.GetRequiredService<PeopleViewModel>();
        InitializeComponent();
    }

    public PeopleViewModel ViewModel { get; }

    public static string AutomationId(string prefix, long id) => prefix + id;

    private void OnRename(object sender, RoutedEventArgs e) => ViewModel.RenameCommand.Execute(Person(sender));

    private void OnMerge(object sender, RoutedEventArgs e) => ViewModel.MergeCommand.Execute(Person(sender));

    private void OnDelete(object sender, RoutedEventArgs e) => ViewModel.DeleteCommand.Execute(Person(sender));

    private static PersonItem Person(object sender) => (PersonItem)((MenuFlyoutItem)sender).CommandParameter;
}
