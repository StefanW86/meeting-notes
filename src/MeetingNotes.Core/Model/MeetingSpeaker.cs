namespace MeetingNotes.Core.Model;

/// <summary>A voice in one meeting; Number is the n of "Sprecher n". Embedding is the unit-length centroid of SampleCount samples.</summary>
public sealed record MeetingSpeaker(long Id, long MeetingId, int Number, long? PersonId, string? SuggestedName, float[]? Embedding, int SampleCount);
