using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.Data;

public interface ISegmentRepository
{
    /// <summary>Replaces all segments of the meeting in one transaction.</summary>
    void Replace(long meetingId, IEnumerable<Segment> segments);

    void SetText(long segmentId, string? text);

    /// <summary>Sets several texts in one transaction.</summary>
    void SetTexts(IEnumerable<(long SegmentId, string? Text)> texts);

    /// <summary>Segments ordered by StartMs.</summary>
    IReadOnlyList<Segment> GetByMeeting(long meetingId);

    /// <summary>The earliest segment whose text is still null.</summary>
    Segment? FirstWithoutText(long meetingId);
}
