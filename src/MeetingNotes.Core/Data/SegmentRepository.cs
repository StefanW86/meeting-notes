using MeetingNotes.Core.Model;
using Microsoft.Data.Sqlite;

namespace MeetingNotes.Core.Data;

public sealed class SegmentRepository(Database database) : ISegmentRepository
{
    private const string Columns = "id, meeting_id, track, start_ms, end_ms, text, speaker_id";

    public void Replace(long meetingId, IEnumerable<Segment> segments)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        using (var delete = connection.CreateCommand())
        {
            delete.CommandText = "DELETE FROM segments WHERE meeting_id = $meeting";
            delete.Parameters.AddWithValue("$meeting", meetingId);
            delete.ExecuteNonQuery();
        }

        SearchIndex.RemoveSegments(connection, meetingId);
        Insert(connection, meetingId, segments);

        transaction.Commit();
    }

    public IReadOnlyList<Segment> Add(long meetingId, IEnumerable<Segment> segments)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        var added = Insert(connection, meetingId, segments);
        transaction.Commit();
        return added;
    }

    public void SetSpeaker(long segmentId, long? speakerId)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE segments SET speaker_id = $speaker WHERE id = $id";
        command.Parameters.AddWithValue("$id", segmentId);
        command.Parameters.AddWithValue("$speaker", (object?)speakerId ?? DBNull.Value);
        command.ExecuteNonQuery();
    }

    private static List<Segment> Insert(SqliteConnection connection, long meetingId, IEnumerable<Segment> segments)
    {
        var inserted = new List<Segment>();
        foreach (var segment in segments)
        {
            using var insert = connection.CreateCommand();
            insert.CommandText =
                "INSERT INTO segments (meeting_id, track, start_ms, end_ms, text, speaker_id) VALUES ($meeting, $track, $start, $end, $text, $speaker) RETURNING id";
            insert.Parameters.AddWithValue("$meeting", meetingId);
            insert.Parameters.AddWithValue("$track", segment.Track.ToString());
            insert.Parameters.AddWithValue("$start", segment.StartMs);
            insert.Parameters.AddWithValue("$end", segment.EndMs);
            insert.Parameters.AddWithValue("$text", (object?)segment.Text ?? DBNull.Value);
            insert.Parameters.AddWithValue("$speaker", (object?)segment.SpeakerId ?? DBNull.Value);
            var id = (long)insert.ExecuteScalar()!;
            SearchIndex.SetSegment(connection, meetingId, id, segment.Text);
            inserted.Add(segment with { Id = id, MeetingId = meetingId });
        }

        return inserted;
    }

    public void SetText(long segmentId, string? text) => SetTexts([(segmentId, text)]);

    public void SetTexts(IEnumerable<(long SegmentId, string? Text)> texts)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        foreach (var (segmentId, text) in texts)
        {
            SetText(connection, segmentId, text);
        }

        transaction.Commit();
    }

    private static void SetText(SqliteConnection connection, long segmentId, string? text)
    {
        using var update = connection.CreateCommand();
        update.CommandText = "UPDATE segments SET text = $text WHERE id = $id RETURNING meeting_id";
        update.Parameters.AddWithValue("$id", segmentId);
        update.Parameters.AddWithValue("$text", (object?)text ?? DBNull.Value);
        if (update.ExecuteScalar() is long meetingId)
        {
            SearchIndex.SetSegment(connection, meetingId, segmentId, text);
        }
    }

    public IReadOnlyList<Segment> GetByMeeting(long meetingId) =>
        Query($"SELECT {Columns} FROM segments WHERE meeting_id = $meeting ORDER BY start_ms, id", meetingId);

    public Segment? FirstWithoutText(long meetingId) =>
        Query($"SELECT {Columns} FROM segments WHERE meeting_id = $meeting AND text IS NULL ORDER BY start_ms, id LIMIT 1", meetingId)
            .FirstOrDefault();

    private List<Segment> Query(string sql, long meetingId)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$meeting", meetingId);
        using var reader = command.ExecuteReader();
        var segments = new List<Segment>();
        while (reader.Read())
        {
            segments.Add(new Segment(
                reader.GetInt64(0),
                reader.GetInt64(1),
                Enum.Parse<Track>(reader.GetString(2)),
                reader.GetInt32(3),
                reader.GetInt32(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.IsDBNull(6) ? null : reader.GetInt64(6)));
        }

        return segments;
    }
}
