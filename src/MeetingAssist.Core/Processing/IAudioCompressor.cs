namespace MeetingAssist.Core.Processing;

public interface IAudioCompressor
{
    /// <summary>Writes both tracks as one stereo file (left: me, right: others); the output never exists half-written.</summary>
    void Compress(string mePath, string othersPath, string outputPath);
}
