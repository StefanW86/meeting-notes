namespace MeetingNotes.Core.Teams;

public interface ITeamsMeeting
{
    /// <param name="withWindow">False: only whether a meeting runs; participants and speaker stay empty.</param>
    /// <returns>null when no meeting runs.</returns>
    /// <exception cref="Exception">When it cannot tell, so that a failed read never counts as the end of a meeting.</exception>
    TeamsMeetingSnapshot? Read(bool withWindow);
}
