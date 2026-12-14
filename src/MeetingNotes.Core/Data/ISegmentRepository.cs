using MeetingNotes.Core.Model;

namespace MeetingNotes.Core.Data;

public interface ISegmentRepository
{
    /// <summary>Replaces all segments of the meeting in one transaction.</summary>
    void Replace(long meetingId, IEnumerable<Segment> segments);

    /// <summary>Appends segments in one transaction and returns them with their ids.</summary>
    IReadOnlyList<Segment> Add(long meetingId, IEnumerable<Segment> segments);

    void SetSpeaker(long segmentId, long? speakerId);

    void SetText(long segmentId, string? text);

    /// <summary>Sets several texts in one transaction.</summary>
    void SetTexts(IEnumerable<(long SegmentId, string? Text)> texts);

    /// <summary>Segments ordered by StartMs.</summary>
    IReadOnlyList<Segment> GetByMeeting(long meetingId);

    /// <summary>The earliest segment whose text is still null.</summary>
    Segment? FirstWithoutText(long meetingId);
}
