namespace MeetingNotes.Core.Segmentation;

/// <summary>The speech of one track found from <paramref name="FromMs"/> on, in milliseconds from the recording start.</summary>
public sealed record TrackSpeech(IReadOnlyList<SpeechRange> Speech, long FromMs, long LengthMs);
