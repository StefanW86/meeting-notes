namespace MeetingNotes.Core.Model;

/// <summary>A transcript section. Text is null until transcribed and empty when no speech was recognised.</summary>
/// <remarks>When passed to <c>ISegmentRepository.Replace</c>, Id and MeetingId are ignored.</remarks>
public sealed record Segment(long Id, long MeetingId, Track Track, int StartMs, int EndMs, string? Text, long? SpeakerId = null);
