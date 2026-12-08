using MeetingAssist.Core.Model;
using MeetingAssist.Core.Navigation;

namespace MeetingAssist.Tests.Meetings;

[TestClass]
public sealed class MeetingListViewModelTests : MeetingsTestBase
{
    [TestMethod]
    public void ShowsGroupsWithDetailAndStatusAndSkipsTheRunningRecording()
    {
        var today = Add("Heute", Now.AddHours(-2), MeetingStatus.Done, 52 * 60_000);
        var failed = Add("Alt", new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero), MeetingStatus.Failed, 47 * 60_000);
        Add("Läuft", Now, MeetingStatus.Recording);

        List.Refresh();

        CollectionAssert.AreEqual(new[] { "Heute", "Diese Woche" }, List.Groups.Select(group => group.Title).ToArray());
        var todayItem = List.Groups[0].Single();
        Assert.AreEqual(today, todayItem.Id);
        Assert.AreEqual("10:00 · 52 Min", todayItem.Detail);
        Assert.IsNull(todayItem.StatusText);
        var failedItem = List.Groups[1].Single();
        Assert.AreEqual(failed, failedItem.Id);
        Assert.AreEqual("Mo., 7. Dez. · 47 Min", failedItem.Detail);
        Assert.AreEqual("Fehlgeschlagen", failedItem.StatusText);
        Assert.IsTrue(failedItem.IsFailed);
    }

    [TestMethod]
    [DataRow(MeetingStatus.Queued, "Wartet")]
    [DataRow(MeetingStatus.Transcribing, "Wird transkribiert")]
    [DataRow(MeetingStatus.Summarizing, "Wird zusammengefasst")]
    public void ShowsStatusOfUnfinishedMeetings(MeetingStatus status, string expected)
    {
        Add("M", Now.AddHours(-1), status);

        List.Refresh();

        Assert.AreEqual(expected, List.Groups.Single().Single().StatusText);
    }

    [TestMethod]
    public void IsEmptyWithoutMeetings()
    {
        List.Refresh();

        Assert.IsTrue(List.IsEmpty);
        Assert.IsEmpty(List.Groups);
    }

    [TestMethod]
    public void RefreshesOnMeetingChanged()
    {
        var id = Add("M", Now.AddHours(-1), MeetingStatus.Queued);
        List.Refresh();

        Meetings.SetStatus(id, MeetingStatus.Transcribing);
        Queue.Raise(id);

        Assert.AreEqual("Wird transkribiert", List.Groups.Single().Single().StatusText);
    }

    [TestMethod]
    public void ChangeOfAKnownMeetingUpdatesItsItemInPlaceAndKeepsTheSelection()
    {
        var id = Add("M", Now.AddHours(-1), MeetingStatus.Queued);
        Add("Alt", Now.AddHours(-3));
        List.Refresh();
        List.Select(id);
        var group = List.Groups[0];
        var item = group[0];

        Meetings.SetStatus(id, MeetingStatus.Transcribing);
        Meetings.SetTitle(id, "Neu");
        Queue.Raise(id);

        Assert.AreSame(group, List.Groups[0]);
        Assert.AreSame(item, group[0]);
        Assert.AreEqual("Wird transkribiert", item.StatusText);
        Assert.AreEqual("Neu", item.Title);
        Assert.AreSame(item, List.Selected);
    }

    [TestMethod]
    public void NewMeetingRebuildsTheList()
    {
        List.Refresh();
        var id = Add("Neu", Now.AddHours(-1), MeetingStatus.Queued);

        Queue.Raise(id);

        Assert.AreEqual(id, List.Groups.Single().Single().Id);
    }

    [TestMethod]
    public void OpenNavigatesToTheMeetingAndSelectsIt()
    {
        var id = Add("M", Now.AddHours(-1));
        List.Refresh();

        List.OpenCommand.Execute(List.Groups.Single().Single());

        var (target, parameter) = Assert.ContainsSingle(Navigation.Visited);
        Assert.AreEqual(NavigationTarget.Meeting, target);
        Assert.AreEqual(id, ((Meeting)parameter!).Id);
        Assert.AreEqual(id, List.Selected?.Id);
    }

    [TestMethod]
    public void SelectRefreshesForAMeetingTheListDoesNotKnowYet()
    {
        List.Refresh();
        var id = Add("Neu", Now.AddHours(-1), MeetingStatus.Queued);

        List.Select(id);

        Assert.AreEqual(id, List.Selected?.Id);
    }

    [TestMethod]
    public void ShowFirstOpensTheNewestMeeting()
    {
        Add("Alt", Now.AddHours(-5));
        var newest = Add("Neu", Now.AddHours(-1));
        List.Refresh();

        List.ShowFirst();

        Assert.AreEqual(newest, ((Meeting)Assert.ContainsSingle(Navigation.Visited).Parameter!).Id);
    }

    [TestMethod]
    public void ShowFirstWithoutMeetingsOpensTheEmptyPage()
    {
        List.ShowFirst();

        Assert.AreEqual((NavigationTarget.Empty, (object?)null), Assert.ContainsSingle(Navigation.Visited));
    }
}
