namespace MeetingNotes.Core.Model;

public sealed record Voiceprint(long PersonId, float[] Embedding);
