namespace MeetingAssist.Core.Segmentation;

public interface ISegmenter
{
    /// <summary>Splits both tracks at speech pauses into segments, ordered by start.</summary>
    IReadOnlyList<SegmentRange> Segment(string mePath, string othersPath);
}
