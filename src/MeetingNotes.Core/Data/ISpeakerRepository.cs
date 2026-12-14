using MeetingNotes.Core.Model;

namespace MeetingNotes.Core.Data;

public interface ISpeakerRepository
{
    /// <summary>Speakers of the meeting ordered by number.</summary>
    IReadOnlyList<MeetingSpeaker> GetByMeeting(long meetingId);

    /// <summary>Creates a speaker with the next number; an embedding counts as the first sample.</summary>
    MeetingSpeaker Create(long meetingId, long? personId, float[]? embedding);

    /// <summary>Moves the centroid towards the sample (weighted mean, unit length); the voiceprint of this speaker follows.</summary>
    void AddSample(long speakerId, float[] embedding);

    /// <summary>Assigns the person, drops the suggestion and replaces the speaker's voiceprint; a speaker without embedding gets none.</summary>
    void Assign(long speakerId, long personId);

    /// <summary>Clears the person and deletes the speaker's voiceprint.</summary>
    void Unassign(long speakerId);

    void SetSuggestion(long speakerId, string name);
}
