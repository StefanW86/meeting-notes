namespace MeetingAssist.Core.Segmentation;

public interface ISpeechDetector
{
    /// <summary>Finds the speech in a WAV file (PCM 16 kHz, mono, 16 bit), in chronological order.</summary>
    IReadOnlyList<SpeechRange> Detect(string wavPath);
}
