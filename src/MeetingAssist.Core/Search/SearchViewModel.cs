using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Data;
using MeetingAssist.Core.Meetings;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.Navigation;
using MeetingAssist.Core.Processing;

namespace MeetingAssist.Core.Search;

/// <summary>The search field of the sidebar and its hit list; while a search is active, the hit list takes the place of the meeting list.</summary>
public sealed partial class SearchViewModel : ObservableObject
{
    private const int MinLength = 2;
    private const int MaxHits = 200;
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(300);

    private readonly ISearchService _search;
    private readonly IMeetingRepository _meetings;
    private readonly ISegmentRepository _segments;
    private readonly IStrings _strings;
    private readonly TimeProvider _time;
    private readonly IDispatcher _dispatcher;
    private readonly INavigationService _navigation;
    private ITimer? _timer;
    private (long MeetingId, long? SegmentId)? _jump;

    public SearchViewModel(
        ISearchService search,
        IMeetingRepository meetings,
        ISegmentRepository segments,
        IProcessingQueue queue,
        IStrings strings,
        TimeProvider time,
        IDispatcher dispatcher,
        INavigationService navigation)
    {
        _search = search;
        _meetings = meetings;
        _segments = segments;
        _strings = strings;
        _time = time;
        _dispatcher = dispatcher;
        _navigation = navigation;
        queue.MeetingChanged += (_, _) => dispatcher.Post(Refresh);
    }

    [ObservableProperty]
    public partial string Query { get; set; } = string.Empty;

    /// <summary>What the hits are for; null when no search is active.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsActive))]
    public partial string? ActiveQuery { get; private set; }

    [ObservableProperty]
    public partial string SummaryText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool ShowNoResults { get; private set; }

    [ObservableProperty]
    public partial string NoResultsText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool ShowMore { get; private set; }

    public bool IsActive => ActiveQuery is not null;

    public string MoreText => _strings.Get("Search_More");

    public ObservableCollection<SearchHitItem> Hits { get; } = [];

    /// <summary>Searches again if a search is active, e.g. after a meeting changed.</summary>
    public void Refresh()
    {
        if (IsActive)
        {
            Run();
        }
    }

    /// <summary>The section that the opened hit points to; handed over once, to the view model of the meeting that was opened.</summary>
    public long? TakeJumpSegment(long meetingId)
    {
        var jump = _jump;
        _jump = null;
        return jump?.MeetingId == meetingId ? jump.Value.SegmentId : null;
    }

    partial void OnQueryChanged(string value)
    {
        _timer?.Dispose();
        _timer = null;
        if (value.Trim().Length < MinLength)
        {
            Deactivate();
            return;
        }

        _timer = _time.CreateTimer(_ => _dispatcher.Post(Run), null, Pause, Timeout.InfiniteTimeSpan);
    }

    [RelayCommand]
    private void Clear() => Query = string.Empty;

    [RelayCommand]
    private void Open(SearchHitItem hit)
    {
        _jump = (hit.Meeting.Id, hit.SegmentId);
        _navigation.NavigateTo(NavigationTarget.Meeting, hit.Meeting);
    }

    private void Run()
    {
        var query = Query.Trim();
        if (query.Length < MinLength)
        {
            Deactivate();
            return;
        }

        var meetings = _meetings.List().Where(meeting => meeting.Status != MeetingStatus.Recording).ToDictionary(meeting => meeting.Id);
        var found = _search.Search(query).Where(hit => meetings.ContainsKey(hit.MeetingId)).ToList();
        var segments = new Dictionary<long, IReadOnlyList<Segment>>();
        Hits.Clear();
        foreach (var hit in found.Take(MaxHits))
        {
            var meeting = meetings[hit.MeetingId];
            // A segment that was replaced since the search is skipped.
            if (Location(meeting, hit, segments) is { } location)
            {
                Hits.Add(new SearchHitItem(meeting, hit.Kind, hit.SegmentId, location, hit.Snippet, SearchHighlighter.FindRanges(hit.Snippet, query), Hits.Count));
            }
        }

        var meetingCount = Hits.Select(hit => hit.Meeting.Id).Distinct().Count();
        SummaryText = Hits.Count == 0 ? string.Empty : _strings.Format(meetingCount == 1 ? "Search_CountOneMeeting" : "Search_CountMeetings", Hits.Count, meetingCount);
        ShowNoResults = Hits.Count == 0;
        NoResultsText = _strings.Format("Search_NoResults", query);
        ShowMore = found.Count > MaxHits;
        ActiveQuery = query;
    }

    private void Deactivate()
    {
        Hits.Clear();
        ShowNoResults = false;
        ShowMore = false;
        ActiveQuery = null;
    }

    private string? Location(Meeting meeting, SearchHit hit, Dictionary<long, IReadOnlyList<Segment>> segments)
    {
        var start = MeetingGrouping.Local(meeting, _time);
        var date = start.Date == _time.GetLocalNow().Date ? _strings.Get("Group_Today") : _strings.Format("Search_Date", start);
        switch (hit.Kind)
        {
            case SearchHitKind.Segment:
                if (!segments.TryGetValue(meeting.Id, out var all))
                {
                    segments[meeting.Id] = all = _segments.GetByMeeting(meeting.Id);
                }

                return all.FirstOrDefault(candidate => candidate.Id == hit.SegmentId) is { } segment
                    ? _strings.Format("Search_LocationSegment", date, DurationFormat.Clock(TimeSpan.FromMilliseconds(segment.StartMs)), SpeakerNames.Get(_strings, segment.Track))
                    : null;
            case SearchHitKind.Summary:
                return _strings.Format("Search_LocationSummary", date);
            default:
                return _strings.Format("Search_LocationTitle", date);
        }
    }
}
