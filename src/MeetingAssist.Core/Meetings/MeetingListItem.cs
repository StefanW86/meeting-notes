using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.Meetings;

/// <param name="StatusText">Null for finished meetings.</param>
public sealed record MeetingListItem(long Id, string Title, string Detail, string? StatusText, bool IsFailed, Meeting Meeting)
{
    public string ItemAutomationId => $"MeetingItem_{Id}";

    public string StatusAutomationId => $"MeetingStatus_{Id}";

    public bool HasStatus => StatusText is not null;

    public bool HasUnfinishedStatus => HasStatus && !IsFailed;

    public static MeetingListItem Create(Meeting meeting, IStrings strings, TimeProvider time)
    {
        var start = MeetingGrouping.Local(meeting, time);
        var duration = DurationFormat.Format(strings, meeting.DurationMs);
        var detail = start.Date == time.GetLocalNow().Date
            ? strings.Format("Meeting_DetailToday", start, duration)
            : strings.Format("Meeting_DetailOther", start, duration);
        var status = meeting.Status switch
        {
            MeetingStatus.Queued => "Status_Queued",
            MeetingStatus.Transcribing => "Status_Transcribing",
            MeetingStatus.Summarizing => "Status_Summarizing",
            MeetingStatus.Failed => "Status_Failed",
            _ => null,
        };
        return new MeetingListItem(
            meeting.Id, meeting.Title, detail, status is null ? null : strings.Get(status), meeting.Status == MeetingStatus.Failed, meeting);
    }
}
