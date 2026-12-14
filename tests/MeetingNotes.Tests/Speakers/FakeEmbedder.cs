using MeetingNotes.Core.Speakers;

namespace MeetingNotes.Tests.Speakers;

/// <summary>Answers with the queued voice prints, then with null (too little speech).</summary>
internal sealed class FakeEmbedder : ISpeakerEmbedder
{
    public Queue<float[]?> Answers { get; } = new();

    public int Calls { get; private set; }

    public float[]? Embed(ReadOnlySpan<short> pcm)
    {
        Calls++;
        return Answers.TryDequeue(out var answer) ? answer : null;
    }
}
