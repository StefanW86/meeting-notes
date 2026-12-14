namespace MeetingNotes.Core.Teams;

public interface ITeamsMeeting
{
    /// <returns>null, wenn kein Meeting läuft; wirft nie.</returns>
    TeamsMeetingSnapshot? Read(bool withWindow);
}
