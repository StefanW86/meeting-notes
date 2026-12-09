namespace MeetingAssist.Core.Data;

/// <summary>Schema steps; step n takes the database from user_version n-1 to n. Never edit a released step.</summary>
internal static class Migrations
{
    public static readonly IReadOnlyList<string[]> Steps =
    [
        [
            """
            CREATE TABLE meetings (
                id INTEGER PRIMARY KEY,
                title TEXT NOT NULL,
                started_at TEXT NOT NULL,
                duration_ms INTEGER NOT NULL DEFAULT 0,
                status TEXT NOT NULL,
                error TEXT NULL,
                attempt INTEGER NOT NULL DEFAULT 0,
                next_attempt_at TEXT NULL,
                summary TEXT NULL,
                summary_edited INTEGER NOT NULL DEFAULT 0,
                processed_at TEXT NULL,
                audio_deleted_at TEXT NULL)
            """,
            "CREATE INDEX ix_meetings_started_at ON meetings (started_at)",
            """
            CREATE TABLE segments (
                id INTEGER PRIMARY KEY,
                meeting_id INTEGER NOT NULL REFERENCES meetings ON DELETE CASCADE,
                track TEXT NOT NULL,
                start_ms INTEGER NOT NULL,
                end_ms INTEGER NOT NULL,
                text TEXT NULL)
            """,
            "CREATE INDEX ix_segments_meeting_start ON segments (meeting_id, start_ms)",
            "CREATE TABLE settings (key TEXT PRIMARY KEY, value TEXT NOT NULL)",
            """
            CREATE VIRTUAL TABLE search_index USING fts5(
                text, meeting_id UNINDEXED, segment_id UNINDEXED, kind UNINDEXED,
                tokenize = 'unicode61 remove_diacritics 2')
            """,
        ],
    ];
}
