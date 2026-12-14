namespace MeetingNotes.Core.Data;

public interface IParticipantRepository
{
    /// <summary>Participant names of the meeting ordered by name.</summary>
    IReadOnlyList<string> GetByMeeting(long meetingId);

    /// <summary>False when the trimmed name is blank or already present (ignoring case).</summary>
    bool Add(long meetingId, string name);

    void Remove(long meetingId, string name);
}
