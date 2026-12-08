namespace MeetingAssist.Core.Segmentation;

public sealed class Segmenter(ISpeechDetector detector) : ISegmenter
{
    public static IReadOnlyList<SegmentRange> FromSpeech(IReadOnlyList<SpeechRange> me, long meLengthMs, IReadOnlyList<SpeechRange> others, long othersLengthMs) => throw new NotImplementedException();

    public IReadOnlyList<SegmentRange> Segment(string mePath, string othersPath) => throw new NotImplementedException(detector.ToString());
}
