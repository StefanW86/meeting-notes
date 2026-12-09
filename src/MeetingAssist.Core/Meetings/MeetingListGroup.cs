namespace MeetingAssist.Core.Meetings;

/// <summary>A group header with its rows, in the shape a grouped list view binds to.</summary>
public sealed class MeetingListGroup(string title, IEnumerable<MeetingListItem> items) : List<MeetingListItem>(items)
{
    public string Title { get; } = title;
}
