namespace MeetingAssist.Core.Segmentation;

/// <summary>A stretch of speech in a WAV file, in milliseconds from the file start.</summary>
public sealed record SpeechRange(long StartMs, long EndMs);
