namespace MeetingNotes.Core.Speakers;

/// <summary>Computes a voice print locally from a speech section.</summary>
public interface ISpeakerEmbedder
{
    /// <param name="pcm">16 kHz, mono, 16 bit.</param>
    /// <returns>Vektor der Länge 1, oder null bei weniger als 1,5 s Ton.</returns>
    float[]? Embed(ReadOnlySpan<short> pcm);
}
