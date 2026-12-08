using CommunityToolkit.Mvvm.ComponentModel;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.Meetings;

/// <summary>One row of the meeting list; follows changes of its meeting in place.</summary>
public sealed partial class MeetingListItem : ObservableObject
{
    private readonly IStrings _strings;
    private readonly TimeProvider _time;

    private MeetingListItem(Meeting meeting, IStrings strings, TimeProvider time)
    {
        Id = meeting.Id;
        _strings = strings;
        _time = time;
        Meeting = meeting;
        Update(meeting);
    }

    public long Id { get; }

    public Meeting Meeting { get; private set; }

    [ObservableProperty]
    public partial string Title { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Detail { get; private set; } = string.Empty;

    /// <summary>Null for finished meetings.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatus), nameof(HasUnfinishedStatus))]
    public partial string? StatusText { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUnfinishedStatus))]
    public partial bool IsFailed { get; private set; }

    public string ItemAutomationId => $"MeetingItem_{Id}";

    public string StatusAutomationId => $"MeetingStatus_{Id}";

    public bool HasStatus => StatusText is not null;

    public bool HasUnfinishedStatus => HasStatus && !IsFailed;

    public static MeetingListItem Create(Meeting meeting, IStrings strings, TimeProvider time) => new(meeting, strings, time);

    public void Update(Meeting meeting)
    {
        Meeting = meeting;
        var start = MeetingGrouping.Local(meeting, _time);
        var duration = DurationFormat.Format(_strings, meeting.DurationMs);
        Title = meeting.Title;
        Detail = start.Date == _time.GetLocalNow().Date
            ? _strings.Format("Meeting_DetailToday", start, duration)
            : _strings.Format("Meeting_DetailOther", start, duration);
        var status = meeting.Status switch
        {
            MeetingStatus.Queued => "Status_Queued",
            MeetingStatus.Transcribing => "Status_Transcribing",
            MeetingStatus.Summarizing => "Status_Summarizing",
            MeetingStatus.Failed => "Status_Failed",
            _ => null,
        };
        StatusText = status is null ? null : _strings.Get(status);
        IsFailed = meeting.Status == MeetingStatus.Failed;
    }
}
