using MeetingAssist.Core.Meetings;
using MeetingAssist.Core.Model;
using Microsoft.Extensions.Time.Testing;

namespace MeetingAssist.Tests.Meetings;

[TestClass]
public sealed class MeetingGroupingTests
{
    private static Meeting At(long id, int month, int day, int hour = 10) => new(
        id, $"M{id}", new DateTimeOffset(2026, month, day, hour, 0, 0, TimeSpan.Zero), 0, MeetingStatus.Done, null, 0, null, null, false, null, null);

    [TestMethod]
    public void GroupsTodayThisWeekAndOlderNewestFirst()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero));

        var groups = MeetingGrouping.Group([At(1, 11, 26), At(2, 12, 6), At(3, 12, 7), At(4, 12, 8), At(5, 12, 5)], time);

        CollectionAssert.AreEqual(new[] { MeetingAge.Today, MeetingAge.ThisWeek, MeetingAge.Older }, groups.Select(group => group.Age).ToArray());
        CollectionAssert.AreEqual(new long[] { 4 }, groups[0].Meetings.Select(meeting => meeting.Id).ToArray());
        CollectionAssert.AreEqual(new long[] { 3 }, groups[1].Meetings.Select(meeting => meeting.Id).ToArray());
        CollectionAssert.AreEqual(new long[] { 2, 5, 1 }, groups[2].Meetings.Select(meeting => meeting.Id).ToArray());
    }

    [TestMethod]
    public void NoThisWeekGroupOnMonday()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero));

        var groups = MeetingGrouping.Group([At(1, 12, 7), At(2, 12, 6)], time);

        CollectionAssert.AreEqual(new[] { MeetingAge.Today, MeetingAge.Older }, groups.Select(group => group.Age).ToArray());
    }
}
