using MeetingNotes.Core.Data;
using MeetingNotes.Core.Model;
using MeetingNotes.TestSupport;
using Microsoft.Data.Sqlite;

namespace MeetingNotes.Tests.Data;

[TestClass]
public sealed class DatabaseTests : DataTestBase
{
    [TestMethod]
    public void NewProfileCreatesDatabaseWithCurrentSchemaVersion()
    {
        Assert.IsTrue(File.Exists(Path.Combine(ProfileFolder, "meetingnotes.db")));
        Assert.AreEqual(2L, Scalar("PRAGMA user_version"));
        Assert.AreEqual("wal", Scalar("PRAGMA journal_mode"));
    }

    [TestMethod]
    public void OpeningAgainKeepsDataAndVersion()
    {
        var id = Meetings.Create("Planung", Day1);

        var reopened = new MeetingRepository(new Database(ProfileFolder));

        Assert.AreEqual("Planung", reopened.Get(id)?.Title);
        Assert.AreEqual(2L, Scalar("PRAGMA user_version"));
    }

    [TestMethod]
    public void DatabaseAtStep1MigratesToStep2KeepingSegments()
    {
        using var old = TestProfile.Create();
        using (var connection = new SqliteConnection($"Data Source={Path.Combine(old.Folder, "meetingnotes.db")}"))
        {
            connection.Open();
            foreach (var sql in Migrations.Steps[0].Concat([
                "INSERT INTO meetings (id, title, started_at, status) VALUES (1, 'Alt', '2026-03-01T09:00:00.0000000+00:00', 'Done')",
                "INSERT INTO segments (meeting_id, track, start_ms, end_ms, text) VALUES (1, 'Me', 0, 1000, 'Hallo'), (1, 'Others', 1000, 2000, 'Hi')",
                "PRAGMA user_version = 1"]))
            {
                using var command = connection.CreateCommand();
                command.CommandText = sql;
                command.ExecuteNonQuery();
            }
        }

        SqliteConnection.ClearAllPools();
        var migrated = new Database(old.Folder);

        using var check = migrated.Open();
        using var version = check.CreateCommand();
        version.CommandText = "PRAGMA user_version";
        Assert.AreEqual(2L, version.ExecuteScalar());
        var segments = new SegmentRepository(migrated).GetByMeeting(1);
        CollectionAssert.AreEqual(new[] { "Hallo", "Hi" }, segments.Select(s => s.Text).ToArray());
        Assert.IsTrue(segments.All(s => s.SpeakerId is null));
        SqliteConnection.ClearAllPools();
    }

    [TestMethod]
    public void TwoProfilesDoNotInfluenceEachOther()
    {
        using var other = TestProfile.Create();
        var otherMeetings = new MeetingRepository(new Database(other.Folder));

        Meetings.Create("Eins", Day1);
        otherMeetings.Create("Zwei", Day1);

        CollectionAssert.AreEqual(new[] { "Eins" }, Meetings.List().Select(m => m.Title).ToArray());
        CollectionAssert.AreEqual(new[] { "Zwei" }, otherMeetings.List().Select(m => m.Title).ToArray());
        SqliteConnection.ClearAllPools();
    }

    private object? Scalar(string sql)
    {
        using var connection = Db.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }
}
