namespace MeetingNotes.Core.Data;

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
        [
            $"CREATE TABLE persons (id INTEGER PRIMARY KEY, name TEXT NOT NULL UNIQUE COLLATE {Database.NameCollation}, created_at TEXT NOT NULL)",
            """
            CREATE TABLE meeting_speakers (
                id INTEGER PRIMARY KEY,
                meeting_id INTEGER NOT NULL REFERENCES meetings ON DELETE CASCADE,
                number INTEGER NOT NULL,
                person_id INTEGER NULL REFERENCES persons ON DELETE SET NULL,
                suggested_name TEXT NULL,
                embedding BLOB NULL,
                sample_count INTEGER NOT NULL DEFAULT 0,
                UNIQUE (meeting_id, number))
            """,
            """
            CREATE TABLE voiceprints (
                id INTEGER PRIMARY KEY,
                person_id INTEGER NOT NULL REFERENCES persons ON DELETE CASCADE,
                meeting_speaker_id INTEGER NULL UNIQUE REFERENCES meeting_speakers ON DELETE SET NULL,
                embedding BLOB NOT NULL,
                created_at TEXT NOT NULL)
            """,
            $"""
            CREATE TABLE meeting_participants (
                id INTEGER PRIMARY KEY,
                meeting_id INTEGER NOT NULL REFERENCES meetings ON DELETE CASCADE,
                name TEXT NOT NULL COLLATE {Database.NameCollation},
                UNIQUE (meeting_id, name))
            """,
            "ALTER TABLE segments ADD COLUMN speaker_id INTEGER NULL REFERENCES meeting_speakers ON DELETE SET NULL",
        ],
    ];
}
