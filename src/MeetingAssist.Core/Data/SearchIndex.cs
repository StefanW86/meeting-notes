using MeetingAssist.Core.Model;
using Microsoft.Data.Sqlite;

namespace MeetingAssist.Core.Data;

/// <summary>Keeps the FTS table in step with titles, segments and summaries; always called inside the caller's transaction.</summary>
internal static class SearchIndex
{
    public static void SetTitle(SqliteConnection connection, long meetingId, string title) =>
        Replace(connection, "meeting_id = $meeting AND kind = 'Title'", meetingId, null, SearchHitKind.Title, title);

    public static void SetSummary(SqliteConnection connection, long meetingId, string? summary) =>
        Replace(connection, "meeting_id = $meeting AND kind = 'Summary'", meetingId, null, SearchHitKind.Summary, summary);

    public static void SetSegment(SqliteConnection connection, long meetingId, long segmentId, string? text) =>
        Replace(connection, "segment_id = $segment", meetingId, segmentId, SearchHitKind.Segment, text);

    public static void RemoveSegments(SqliteConnection connection, long meetingId) =>
        Remove(connection, "meeting_id = $meeting AND kind = 'Segment'", meetingId, null);

    public static void RemoveMeeting(SqliteConnection connection, long meetingId) =>
        Remove(connection, "meeting_id = $meeting", meetingId, null);

    private static void Replace(
        SqliteConnection connection, string where, long meetingId, long? segmentId, SearchHitKind kind, string? text)
    {
        Remove(connection, where, meetingId, segmentId);
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        using var insert = connection.CreateCommand();
        insert.CommandText = "INSERT INTO search_index (text, meeting_id, segment_id, kind) VALUES ($text, $meeting, $segment, $kind)";
        insert.Parameters.AddWithValue("$text", text);
        insert.Parameters.AddWithValue("$meeting", meetingId);
        insert.Parameters.AddWithValue("$segment", (object?)segmentId ?? DBNull.Value);
        insert.Parameters.AddWithValue("$kind", kind.ToString());
        insert.ExecuteNonQuery();
    }

    private static void Remove(SqliteConnection connection, string where, long meetingId, long? segmentId)
    {
        using var delete = connection.CreateCommand();
        delete.CommandText = $"DELETE FROM search_index WHERE {where}";
        delete.Parameters.AddWithValue("$meeting", meetingId);
        delete.Parameters.AddWithValue("$segment", (object?)segmentId ?? DBNull.Value);
        delete.ExecuteNonQuery();
    }
}
