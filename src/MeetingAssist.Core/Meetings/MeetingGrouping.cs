using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.Meetings;

public static class MeetingGrouping
{
    /// <returns>The non-empty groups in the order Today, ThisWeek, Older; each newest first.</returns>
    public static IReadOnlyList<MeetingGroup> Group(IEnumerable<Meeting> meetings, TimeProvider time)
    {
        var today = time.GetLocalNow().Date;
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        return meetings
            .OrderByDescending(meeting => meeting.StartedAt)
            .GroupBy(meeting => AgeOf(Local(meeting, time).Date, today, monday))
            .OrderBy(group => group.Key)
            .Select(group => new MeetingGroup(group.Key, [.. group]))
            .ToList();
    }

    public static DateTimeOffset Local(Meeting meeting, TimeProvider time) => TimeZoneInfo.ConvertTime(meeting.StartedAt, time.LocalTimeZone);

    private static MeetingAge AgeOf(DateTime day, DateTime today, DateTime monday) =>
        day == today ? MeetingAge.Today : day >= monday && day < today ? MeetingAge.ThisWeek : MeetingAge.Older;
}
