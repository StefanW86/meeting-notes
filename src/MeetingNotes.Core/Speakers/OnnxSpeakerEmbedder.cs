namespace MeetingNotes.Core.Speakers;

public sealed class OnnxSpeakerEmbedder : ISpeakerEmbedder, IDisposable
{
    public float[]? Embed(ReadOnlySpan<short> pcm) => throw new NotImplementedException();

    public void Dispose()
    {
    }
}
