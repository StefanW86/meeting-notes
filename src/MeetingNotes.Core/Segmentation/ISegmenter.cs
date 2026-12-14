namespace MeetingNotes.Core.Segmentation;

public interface ISegmenter
{
    /// <summary>Splits both tracks from their start points on at speech pauses into segments, ordered by start.</summary>
    /// <param name="final">The tracks are complete; otherwise only closed segments are returned.</param>
    IReadOnlyList<SegmentRange> Segment(string mePath, long meFromMs, string othersPath, long othersFromMs, bool final);
}
