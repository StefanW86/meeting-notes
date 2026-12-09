using MeetingAssist.Core.Model;
using Microsoft.Data.Sqlite;

namespace MeetingAssist.Core.Data;

public sealed class MeetingRepository(Database database) : IMeetingRepository
{
    private const string Columns =
        "id, title, started_at, duration_ms, status, error, attempt, next_attempt_at, summary, summary_edited, processed_at, audio_deleted_at";

    public long Create(string title, DateTimeOffset startedAt)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        using var insert = connection.CreateCommand();
        insert.CommandText = "INSERT INTO meetings (title, started_at, status) VALUES ($title, $started, $status) RETURNING id";
        insert.Parameters.AddWithValue("$title", title);
        insert.Parameters.AddWithValue("$started", Database.ToText(startedAt));
        insert.Parameters.AddWithValue("$status", MeetingStatus.Recording.ToString());
        var id = (long)insert.ExecuteScalar()!;
        SearchIndex.SetTitle(connection, id, title);
        transaction.Commit();
        return id;
    }

    public Meeting? Get(long id)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM meetings WHERE id = $id";
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        return reader.Read() ? Read(reader) : null;
    }

    public IReadOnlyList<Meeting> List()
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM meetings ORDER BY started_at DESC, id DESC";
        using var reader = command.ExecuteReader();
        var meetings = new List<Meeting>();
        while (reader.Read())
        {
            meetings.Add(Read(reader));
        }

        return meetings;
    }

    public bool SetTitle(long id, string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return false;
        }

        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        title = title.Trim();
        if (Update(connection, "title = $value", id, title) == 0)
        {
            return false;
        }

        SearchIndex.SetTitle(connection, id, title);
        transaction.Commit();
        return true;
    }

    public void SetStatus(long id, MeetingStatus status, ProcessingError? error = null)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE meetings SET status = $status, error = $error WHERE id = $id";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$status", status.ToString());
        command.Parameters.AddWithValue("$error", error?.ToString() ?? (object)DBNull.Value);
        command.ExecuteNonQuery();
    }

    public void SetDuration(long id, long durationMs)
    {
        using var connection = database.Open();
        Update(connection, "duration_ms = $value", id, durationMs);
    }

    public void SetSummary(long id, string? summary, bool edited = false)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        if (Update(connection, "summary = $value", id, summary) == 0)
        {
            return;
        }

        Update(connection, "summary_edited = $value", id, edited ? 1 : 0);

        SearchIndex.SetSummary(connection, id, summary);
        transaction.Commit();
    }

    public void SetRetry(long id, int attempt, DateTimeOffset? nextAttemptAt)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE meetings SET attempt = $attempt, next_attempt_at = $next WHERE id = $id";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$attempt", attempt);
        command.Parameters.AddWithValue("$next", nextAttemptAt is { } next ? Database.ToText(next) : DBNull.Value);
        command.ExecuteNonQuery();
    }

    public void MarkDone(long id, DateTimeOffset processedAt)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            "UPDATE meetings SET status = $status, error = NULL, attempt = 0, next_attempt_at = NULL, processed_at = $processed WHERE id = $id";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$status", MeetingStatus.Done.ToString());
        command.Parameters.AddWithValue("$processed", Database.ToText(processedAt));
        command.ExecuteNonQuery();
    }

    public void MarkAudioDeleted(long id, DateTimeOffset deletedAt)
    {
        using var connection = database.Open();
        Update(connection, "audio_deleted_at = $value", id, Database.ToText(deletedAt));
    }

    public void Delete(long id)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        SearchIndex.RemoveMeeting(connection, id);
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM meetings WHERE id = $id";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
        transaction.Commit();
    }

    private static int Update(SqliteConnection connection, string set, long id, object? value)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"UPDATE meetings SET {set} WHERE id = $id";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$value", value ?? DBNull.Value);
        return command.ExecuteNonQuery();
    }

    private static Meeting Read(SqliteDataReader reader) => new(
        reader.GetInt64(0),
        reader.GetString(1),
        Database.FromText(reader.GetString(2)),
        reader.GetInt64(3),
        Enum.Parse<MeetingStatus>(reader.GetString(4)),
        reader.IsDBNull(5) ? null : Enum.Parse<ProcessingError>(reader.GetString(5)),
        reader.GetInt32(6),
        reader.IsDBNull(7) ? null : Database.FromText(reader.GetString(7)),
        reader.IsDBNull(8) ? null : reader.GetString(8),
        reader.GetInt32(9) != 0,
        reader.IsDBNull(10) ? null : Database.FromText(reader.GetString(10)),
        reader.IsDBNull(11) ? null : Database.FromText(reader.GetString(11)));
}
