namespace MeetingNotes.Core.Segmentation;

public interface ISpeechDetector
{
    /// <summary>Finds the speech in a WAV file (PCM 16 kHz, mono, 16 bit) from a start point on, in chronological order and in milliseconds from the file start.</summary>
    IReadOnlyList<SpeechRange> Detect(string wavPath, long fromMs);
}
