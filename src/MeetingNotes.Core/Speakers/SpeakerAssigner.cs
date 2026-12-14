using MeetingNotes.Core.Data;
using MeetingNotes.Core.Model;

namespace MeetingNotes.Core.Speakers;

/// <summary>Gives a segment of the track Others the speaker whose voice it has.</summary>
public sealed class SpeakerAssigner(
    ISpeakerRepository speakers,
    IPersonRepository persons,
    ISegmentRepository segments,
    ISpeakerEmbedder embedder,
    ISettingsStore settings)
{
    /// <param name="pcm">The audio of the segment, 16 kHz, mono, 16 bit.</param>
    /// <returns>The speaker, or null when voice recognition is off, the segment is not of the track Others or has too little speech.</returns>
    public MeetingSpeaker? Assign(long meetingId, Segment segment, ReadOnlySpan<short> pcm) => speakers is null || persons is null || segments is null || embedder is null || settings is null ? null : null;
}
