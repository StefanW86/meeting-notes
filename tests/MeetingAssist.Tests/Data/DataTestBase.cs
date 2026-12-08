using MeetingAssist.Core.Data;
using MeetingAssist.Core.Model;
using MeetingAssist.TestSupport;
using Microsoft.Data.Sqlite;

namespace MeetingAssist.Tests.Data;

public abstract class DataTestBase
{
    protected static readonly DateTimeOffset Day1 = new(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

    private TestProfile _profile = null!;

    protected Database Db { get; private set; } = null!;

    protected MeetingRepository Meetings { get; private set; } = null!;

    protected SegmentRepository Segments { get; private set; } = null!;

    protected SearchService Search { get; private set; } = null!;

    protected string ProfileFolder => _profile.Folder;

    [TestInitialize]
    public void CreateProfile()
    {
        _profile = TestProfile.Create();
        Db = new Database(_profile.Folder);
        Meetings = new MeetingRepository(Db);
        Segments = new SegmentRepository(Db);
        Search = new SearchService(Db);
    }

    [TestCleanup]
    public void DeleteProfile()
    {
        SqliteConnection.ClearAllPools();
        _profile.Dispose();
    }

    protected static Segment Seg(Track track, int startMs, string? text) =>
        new(0, 0, track, startMs, startMs + 1000, text);

    protected long MeetingWithSegments(string title, DateTimeOffset startedAt, params Segment[] segments)
    {
        var id = Meetings.Create(title, startedAt);
        Segments.Replace(id, segments);
        return id;
    }
}
