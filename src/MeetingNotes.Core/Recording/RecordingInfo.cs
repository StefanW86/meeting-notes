namespace MeetingNotes.Core.Recording;

/// <param name="MicrophoneName">The device actually recorded; empty when unknown or switched off.</param>
public sealed record RecordingInfo(
    long MeetingId,
    string Title,
    bool TitleFromTeams,
    DateTimeOffset StartedAt,
    string MicrophoneName,
    bool UsedFallbackMicrophone);
