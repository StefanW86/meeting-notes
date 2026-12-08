using MeetingAssist.Core.Data;
using MeetingAssist.Core.Model;
using MeetingAssist.TestSupport;
using Microsoft.Data.Sqlite;

namespace MeetingAssist.Tests.Data;

[TestClass]
public sealed class DatabaseTests : DataTestBase
{
    [TestMethod]
    public void NewProfileCreatesDatabaseWithSchemaVersion1()
    {
        Assert.IsTrue(File.Exists(Path.Combine(ProfileFolder, "meetingassist.db")));
        Assert.AreEqual(1L, Scalar("PRAGMA user_version"));
        Assert.AreEqual("wal", Scalar("PRAGMA journal_mode"));
    }

    [TestMethod]
    public void OpeningAgainKeepsDataAndVersion()
    {
        var id = Meetings.Create("Planung", Day1);

        var reopened = new MeetingRepository(new Database(ProfileFolder));

        Assert.AreEqual("Planung", reopened.Get(id)?.Title);
        Assert.AreEqual(1L, Scalar("PRAGMA user_version"));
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
