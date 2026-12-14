using MeetingNotes.Core.Model;
using Microsoft.Data.Sqlite;

namespace MeetingNotes.Core.Data;

public sealed class SpeakerRepository(Database database, TimeProvider time) : ISpeakerRepository
{
    private const string Columns = "id, meeting_id, number, person_id, suggested_name, embedding, sample_count";

    public IReadOnlyList<MeetingSpeaker> GetByMeeting(long meetingId)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM meeting_speakers WHERE meeting_id = $meeting ORDER BY number";
        command.Parameters.AddWithValue("$meeting", meetingId);
        using var reader = command.ExecuteReader();
        var speakers = new List<MeetingSpeaker>();
        while (reader.Read())
        {
            speakers.Add(Read(reader));
        }

        return speakers;
    }

    public MeetingSpeaker Create(long meetingId, long? personId, float[]? embedding)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            INSERT INTO meeting_speakers (meeting_id, number, person_id, embedding, sample_count)
            VALUES ($meeting, (SELECT COALESCE(MAX(number), 0) + 1 FROM meeting_speakers WHERE meeting_id = $meeting),
                    $person, $embedding, $count)
            RETURNING {Columns}
            """;
        command.Parameters.AddWithValue("$meeting", meetingId);
        command.Parameters.AddWithValue("$person", (object?)personId ?? DBNull.Value);
        command.Parameters.AddWithValue("$embedding", embedding is null ? DBNull.Value : EmbeddingBlob.ToBytes(Normalize(embedding)));
        command.Parameters.AddWithValue("$count", embedding is null ? 0 : 1);
        using var reader = command.ExecuteReader();
        reader.Read();
        return Read(reader);
    }

    public void AddSample(long speakerId, float[] embedding)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        using var select = connection.CreateCommand();
        select.CommandText = "SELECT embedding, sample_count FROM meeting_speakers WHERE id = $id";
        select.Parameters.AddWithValue("$id", speakerId);
        float[]? current = null;
        var count = 0;
        using (var reader = select.ExecuteReader())
        {
            if (!reader.Read())
            {
                return;
            }

            current = reader.IsDBNull(0) ? null : EmbeddingBlob.FromBytes((byte[])reader[0]);
            count = reader.GetInt32(1);
        }

        var sum = current is null ? embedding : current.Select((value, i) => (value * count) + embedding[i]).ToArray();
        var blob = EmbeddingBlob.ToBytes(Normalize(sum));
        using var update = connection.CreateCommand();
        update.CommandText = """
            UPDATE meeting_speakers SET embedding = $embedding, sample_count = sample_count + 1 WHERE id = $id;
            UPDATE voiceprints SET embedding = $embedding WHERE meeting_speaker_id = $id;
            """;
        update.Parameters.AddWithValue("$id", speakerId);
        update.Parameters.AddWithValue("$embedding", blob);
        update.ExecuteNonQuery();
        transaction.Commit();
    }

    public void Assign(long speakerId, long personId)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        Run(connection, "UPDATE meeting_speakers SET person_id = $person, suggested_name = NULL WHERE id = $id", speakerId, personId);
        Run(connection, "DELETE FROM voiceprints WHERE meeting_speaker_id = $id", speakerId, personId);
        using var insert = connection.CreateCommand();
        insert.CommandText = """
            INSERT INTO voiceprints (person_id, meeting_speaker_id, embedding, created_at)
            SELECT $person, id, embedding, $created FROM meeting_speakers WHERE id = $id AND embedding IS NOT NULL
            """;
        insert.Parameters.AddWithValue("$id", speakerId);
        insert.Parameters.AddWithValue("$person", personId);
        insert.Parameters.AddWithValue("$created", Database.ToText(time.GetUtcNow()));
        insert.ExecuteNonQuery();
        transaction.Commit();
    }

    public void Unassign(long speakerId)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        Run(connection, "UPDATE meeting_speakers SET person_id = NULL WHERE id = $id", speakerId, 0);
        Run(connection, "DELETE FROM voiceprints WHERE meeting_speaker_id = $id", speakerId, 0);
        transaction.Commit();
    }

    public void SetSuggestion(long speakerId, string name)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE meeting_speakers SET suggested_name = $name WHERE id = $id";
        command.Parameters.AddWithValue("$id", speakerId);
        command.Parameters.AddWithValue("$name", name);
        command.ExecuteNonQuery();
    }

    private static void Run(SqliteConnection connection, string sql, long id, long person)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$id", id);
        if (sql.Contains("$person", StringComparison.Ordinal))
        {
            command.Parameters.AddWithValue("$person", person);
        }

        command.ExecuteNonQuery();
    }

    private static float[] Normalize(float[] vector)
    {
        var length = MathF.Sqrt(vector.Sum(v => v * v));
        return length == 0 ? vector : vector.Select(v => v / length).ToArray();
    }

    private static MeetingSpeaker Read(SqliteDataReader reader) => new(
        reader.GetInt64(0),
        reader.GetInt64(1),
        reader.GetInt32(2),
        reader.IsDBNull(3) ? null : reader.GetInt64(3),
        reader.IsDBNull(4) ? null : reader.GetString(4),
        reader.IsDBNull(5) ? null : EmbeddingBlob.FromBytes((byte[])reader[5]),
        reader.GetInt32(6));
}
