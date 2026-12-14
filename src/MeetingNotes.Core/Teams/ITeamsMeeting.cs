namespace MeetingNotes.Core.Teams;

public interface ITeamsMeeting
{
    /// <param name="withWindow">False: only whether a meeting runs; participants and speaker stay empty.</param>
    /// <returns>null, wenn kein Meeting läuft; wirft nie.</returns>
    TeamsMeetingSnapshot? Read(bool withWindow);
}
