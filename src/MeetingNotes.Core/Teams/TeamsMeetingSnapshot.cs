namespace MeetingNotes.Core.Teams;

/// <summary>What Teams shows of a running meeting.</summary>
/// <param name="MicrophoneMuted">Whether the own microphone is muted in Teams; null when the meeting controls cannot be read.</param>
public sealed record TeamsMeetingSnapshot(IReadOnlyList<string> Participants, string? ActiveSpeaker, bool? MicrophoneMuted = null);
