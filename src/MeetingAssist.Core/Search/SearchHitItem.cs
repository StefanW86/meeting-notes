using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.Search;

/// <summary>One row of the hit list.</summary>
/// <param name="Location">Where it was found, e.g. "Heute · 00:01:04 · Andere".</param>
/// <param name="Highlights">The query in <paramref name="Snippet"/>.</param>
public sealed record SearchHitItem(
    Meeting Meeting,
    SearchHitKind Kind,
    long? SegmentId,
    string Location,
    string Snippet,
    IReadOnlyList<TextRange> Highlights,
    int Index)
{
    public string Title => Meeting.Title;

    public string AutomationId => $"SearchHit_{Index}";
}
