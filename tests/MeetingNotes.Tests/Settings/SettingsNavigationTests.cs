using MeetingNotes.Core.Meetings;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.Navigation;
using MeetingNotes.Core.Settings;
using MeetingNotes.Tests.Meetings;
using MeetingNotes.Tests.Recording;

namespace MeetingNotes.Tests.Settings;

[TestClass]
public sealed class SettingsNavigationTests : RecordingServiceTestBase
{
    private readonly FakeNavigation navigation = new();
    private SettingsNavigation settings = null!;

    [TestInitialize]
    public void CreateNavigation()
    {
        var list = new MeetingListViewModel(Meetings, new FakeQueue(), ResxStrings.Instance, Time, new InlineDispatcher(), navigation);
        settings = new SettingsNavigation(navigation, Service, Meetings, list);
    }

    private (NavigationTarget Target, object? Parameter) Shown => navigation.Visited[^1];

    [TestMethod]
    public void ClosingReturnsToTheMeetingShownBefore()
    {
        var id = Meetings.Create("Jour fixe", Day1);
        navigation.NavigateTo(NavigationTarget.Meeting, Meetings.Get(id));

        settings.Open();
        Assert.AreEqual(NavigationTarget.Settings, Shown.Target);
        Assert.IsTrue(settings.IsOpen);

        settings.Close();
        Assert.AreEqual(NavigationTarget.Meeting, Shown.Target);
        Assert.AreEqual(id, ((Meeting)Shown.Parameter!).Id);
        Assert.IsFalse(settings.IsOpen);
    }

    [TestMethod]
    public void ClosingWithoutMeetingsShowsTheStartPage()
    {
        navigation.NavigateTo(NavigationTarget.Empty);

        settings.Open();
        Assert.AreEqual(NavigationTarget.Settings, Shown.Target);
        settings.Close();

        Assert.AreEqual(NavigationTarget.Empty, Shown.Target);
    }

    [TestMethod]
    public async Task ClosingDuringARecordingShowsTheRecording()
    {
        await Service.StartAsync();
        navigation.NavigateTo(NavigationTarget.Recording);

        settings.Open();
        Assert.AreEqual(NavigationTarget.Settings, Shown.Target);
        settings.Close();

        Assert.AreEqual(NavigationTarget.Recording, Shown.Target);
    }

    [TestMethod]
    public void ClosingAfterTheShownMeetingWasDeletedShowsTheFirstMeeting()
    {
        var gone = Meetings.Create("Gelöscht", Day1);
        var left = Meetings.Create("Bleibt", Day1.AddHours(1));
        Meetings.SetStatus(left, MeetingStatus.Done);
        navigation.NavigateTo(NavigationTarget.Meeting, Meetings.Get(gone));

        settings.Open();
        Meetings.Delete(gone);
        settings.Close();

        Assert.AreEqual(NavigationTarget.Meeting, Shown.Target);
        Assert.AreEqual(left, ((Meeting)Shown.Parameter!).Id);
    }

    [TestMethod]
    public void TheSettingsButtonTogglesThePage()
    {
        navigation.NavigateTo(NavigationTarget.Empty);

        settings.IsOpen = true;
        Assert.AreEqual(NavigationTarget.Settings, Shown.Target);

        settings.IsOpen = false;
        Assert.AreEqual(NavigationTarget.Empty, Shown.Target);
    }

    [TestMethod]
    public void LeavingTheSettingsElsewhereMarksThemClosed()
    {
        var id = Meetings.Create("Jour fixe", Day1);
        settings.Open();
        var changed = new List<string?>();
        settings.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        navigation.NavigateTo(NavigationTarget.Meeting, Meetings.Get(id));

        Assert.IsFalse(settings.IsOpen);
        CollectionAssert.Contains(changed, nameof(SettingsNavigation.IsOpen));
    }

    [TestMethod]
    public void ClosingWhenNotOpenDoesNothing()
    {
        navigation.NavigateTo(NavigationTarget.Empty);
        var before = navigation.Visited.Count;

        settings.Close();

        Assert.HasCount(before, navigation.Visited);
    }
}
