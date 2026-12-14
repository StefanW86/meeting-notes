namespace MeetingNotes.Core.Teams;

/// <summary>What Teams shows of a running meeting.</summary>
public sealed record TeamsMeetingSnapshot(IReadOnlyList<string> Participants, string? ActiveSpeaker);
