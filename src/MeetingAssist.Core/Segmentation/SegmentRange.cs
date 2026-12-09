using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.Segmentation;

/// <summary>A segment of one track to transcribe, in milliseconds from the recording start.</summary>
public sealed record SegmentRange(Track Track, long StartMs, long EndMs);
