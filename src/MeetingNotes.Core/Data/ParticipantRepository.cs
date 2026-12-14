namespace MeetingNotes.Core.Data;

public sealed class ParticipantRepository(Database database) : IParticipantRepository
{
    public IReadOnlyList<string> GetByMeeting(long meetingId)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM meeting_participants WHERE meeting_id = $meeting ORDER BY name";
        command.Parameters.AddWithValue("$meeting", meetingId);
        using var reader = command.ExecuteReader();
        var names = new List<string>();
        while (reader.Read())
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }

    public bool Add(long meetingId, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        return Run("INSERT OR IGNORE INTO meeting_participants (meeting_id, name) VALUES ($meeting, $name)", meetingId, name) == 1;
    }

    public void Remove(long meetingId, string name) =>
        Run("DELETE FROM meeting_participants WHERE meeting_id = $meeting AND name = $name", meetingId, name);

    private int Run(string sql, long meetingId, string name)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$meeting", meetingId);
        command.Parameters.AddWithValue("$name", name.Trim());
        return command.ExecuteNonQuery();
    }
}
