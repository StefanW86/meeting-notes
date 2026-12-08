namespace MeetingAssist.Core.Model;

/// <param name="SegmentId">Set for <see cref="SearchHitKind.Segment"/> hits only.</param>
/// <param name="Snippet">Around 80 characters of the matching text.</param>
/// <param name="MatchStart">Position of the first match within <paramref name="Snippet"/>.</param>
public sealed record SearchHit(
    long MeetingId,
    SearchHitKind Kind,
    long? SegmentId,
    string Snippet,
    int MatchStart,
    int MatchLength);
