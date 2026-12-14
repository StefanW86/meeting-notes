using MeetingNotes.Core.Model;
using Microsoft.Data.Sqlite;

namespace MeetingNotes.Core.Data;

public sealed class PersonRepository(Database database, TimeProvider time) : IPersonRepository
{
    public IReadOnlyList<Person> GetAll() => Query("SELECT id, name FROM persons ORDER BY name");

    public Person? FindByName(string name) =>
        Query("SELECT id, name FROM persons WHERE name = $name", ("$name", name.Trim())).FirstOrDefault();

    public long Create(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO persons (name, created_at) VALUES ($name, $created) RETURNING id";
        command.Parameters.AddWithValue("$name", name.Trim());
        command.Parameters.AddWithValue("$created", Database.ToText(time.GetUtcNow()));
        return (long)command.ExecuteScalar()!;
    }

    public bool Rename(long id, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            "UPDATE persons SET name = $name WHERE id = $id AND NOT EXISTS (SELECT 1 FROM persons WHERE name = $name AND id <> $id)";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$name", name.Trim());
        return command.ExecuteNonQuery() == 1;
    }

    public void Merge(long sourceId, long targetId)
    {
        if (sourceId == targetId)
        {
            return;
        }

        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        Execute(connection, "UPDATE meeting_speakers SET person_id = $target WHERE person_id = $source", ("$source", sourceId), ("$target", targetId));
        Execute(connection, "UPDATE voiceprints SET person_id = $target WHERE person_id = $source", ("$source", sourceId), ("$target", targetId));
        Execute(connection, "DELETE FROM persons WHERE id = $source", ("$source", sourceId));
        transaction.Commit();
    }

    public void Delete(long id)
    {
        using var connection = database.Open();
        Execute(connection, "DELETE FROM persons WHERE id = $source", ("$source", id));
    }

    public int MeetingCount(long id)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(DISTINCT meeting_id) FROM meeting_speakers WHERE person_id = $id";
        command.Parameters.AddWithValue("$id", id);
        return (int)(long)command.ExecuteScalar()!;
    }

    public IReadOnlyList<Voiceprint> GetVoiceprints()
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT person_id, embedding FROM voiceprints ORDER BY id";
        using var reader = command.ExecuteReader();
        var voiceprints = new List<Voiceprint>();
        while (reader.Read())
        {
            voiceprints.Add(new Voiceprint(reader.GetInt64(0), EmbeddingBlob.FromBytes((byte[])reader[1])));
        }

        return voiceprints;
    }

    private static void Execute(SqliteConnection connection, string sql, params (string Name, object Value)[] parameters)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        command.ExecuteNonQuery();
    }

    private List<Person> Query(string sql, params (string Name, object Value)[] parameters)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        using var reader = command.ExecuteReader();
        var persons = new List<Person>();
        while (reader.Read())
        {
            persons.Add(new Person(reader.GetInt64(0), reader.GetString(1)));
        }

        return persons;
    }
}
