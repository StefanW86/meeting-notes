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
    public MeetingSpeaker? Assign(long meetingId, Segment segment, ReadOnlySpan<short> pcm)
    {
        if (!settings.VoiceRecognition || segment.Track != Track.Others || embedder.Embed(pcm) is not { } embedding)
        {
            return null;
        }

        var inMeeting = speakers.GetByMeeting(meetingId);
        var speaker = MostSimilar(inMeeting.Where(candidate => candidate.Embedding is not null), candidate => candidate.Embedding!, embedding);
        if (speaker is not null)
        {
            speakers.AddSample(speaker.Id, embedding);
        }
        else
        {
            // Only the user's assignment stores a voiceprint; a recognised person just gets a speaker in this meeting.
            var personId = MostSimilar(persons.GetVoiceprints(), voiceprint => voiceprint.Embedding, embedding)?.PersonId;
            speaker = inMeeting.FirstOrDefault(candidate => personId is not null && candidate.PersonId == personId);
            if (speaker is null)
            {
                speaker = speakers.Create(meetingId, personId, embedding);
            }
            else
            {
                speakers.AddSample(speaker.Id, embedding);
            }
        }

        segments.SetSpeaker(segment.Id, speaker.Id);
        return speaker;
    }

    private static T? MostSimilar<T>(IEnumerable<T> candidates, Func<T, float[]> voice, float[] embedding)
        where T : class => candidates
            .Select(candidate => (Candidate: candidate, Score: VoiceSimilarity.Cosine(voice(candidate), embedding)))
            .Where(scored => scored.Score >= VoiceSimilarity.Threshold)
            .OrderByDescending(scored => scored.Score)
            .Select(scored => scored.Candidate)
            .FirstOrDefault();
}
