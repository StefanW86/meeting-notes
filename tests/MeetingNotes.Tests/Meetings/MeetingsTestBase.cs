using MeetingNotes.Core;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Meetings;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.OpenAi;
using MeetingNotes.Core.Recording;
using MeetingNotes.Core.Search;
using MeetingNotes.Tests.Audio;
using MeetingNotes.Tests.Recording;
using MeetingNotes.Tests.Search;
using MeetingNotes.TestSupport;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Time.Testing;

namespace MeetingNotes.Tests.Meetings;

/// <summary>The clock stands at Tuesday 08.12.2026 12:00 (UTC is the local zone).</summary>
public abstract class MeetingsTestBase
{
    protected static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    private TestProfile _profile = null!;

    protected MeetingRepository Meetings { get; private set; } = null!;

    protected SegmentRepository Segments { get; private set; } = null!;

    protected FakeTimeProvider Time { get; private set; } = null!;

    internal FakeQueue Queue { get; private set; } = null!;

    internal FakeDialogs Dialogs { get; private set; } = null!;

    internal FakeNavigation Navigation { get; private set; } = null!;

    internal MemoryApiKeyStore Keys { get; private set; } = null!;

    internal MissingKeyViewModel MissingKey { get; private set; } = null!;

    internal MeetingListViewModel List { get; private set; } = null!;

    internal OpenAiStub Stub { get; private set; } = null!;

    internal FakeClipboard Clipboard { get; private set; } = null!;

    internal FakeFileSaveDialog SaveDialog { get; private set; } = null!;

    protected string ProfileFolder => _profile.Folder;

    protected SpeakerRepository Speakers { get; private set; } = null!;

    protected PersonRepository Persons { get; private set; } = null!;

    internal SettingsStore Settings { get; private set; } = null!;

    internal FakeAudioPlayer Player { get; private set; } = null!;

    internal RecordingService Recording { get; private set; } = null!;

    protected ParticipantRepository Participants { get; private set; } = null!;

    internal CountingSearchService SearchCalls { get; private set; } = null!;

    internal SearchViewModel Search { get; private set; } = null!;

    [TestInitialize]
    public void CreateProfile()
    {
        _profile = TestProfile.Create();
        var database = new Database(_profile.Folder);
        Meetings = new MeetingRepository(database);
        Segments = new SegmentRepository(database);
        Settings = new SettingsStore(database);
        Speakers = new SpeakerRepository(database, TimeProvider.System);
        Persons = new PersonRepository(database, TimeProvider.System);
        Participants = new ParticipantRepository(database);
        Time = new FakeTimeProvider(Now);
        Player = new FakeAudioPlayer();
        Recording = new RecordingService(Meetings, Settings, new FakeRecorder(), new FakeLocator(), new FakeWindowTitle(), new FakeDevices(), Time, _profile.Folder);
        Queue = new FakeQueue();
        Dialogs = new FakeDialogs();
        Navigation = new FakeNavigation();
        Keys = new MemoryApiKeyStore("sk-test");
        Stub = new OpenAiStub();
        Clipboard = new FakeClipboard();
        SaveDialog = new FakeFileSaveDialog();
        MissingKey = new MissingKeyViewModel(Keys, Navigation, new InlineDispatcher());
        List = new MeetingListViewModel(Meetings, Queue, ResxStrings.Instance, Time, new InlineDispatcher(), Navigation);
        SearchCalls = new CountingSearchService(new SearchService(database));
        Search = new SearchViewModel(SearchCalls, Meetings, Segments, Queue, ResxStrings.Instance, Time, new InlineDispatcher(), Navigation);
    }

    [TestCleanup]
    public void DeleteProfile()
    {
        Stub.Dispose();
        SqliteConnection.ClearAllPools();
        _profile.Dispose();
    }

    protected long Add(string title, DateTimeOffset startedAt, MeetingStatus status = MeetingStatus.Done, long durationMs = 52 * 60_000)
    {
        var id = Meetings.Create(title, startedAt);
        Meetings.SetDuration(id, durationMs);
        Meetings.SetStatus(id, status);
        return id;
    }

    protected static Segment Seg(Track track, int startMs, string? text) => new(0, 0, track, startMs, startMs + 1000, text);

    internal MeetingViewModel Open(long id) => new(
        id,
        Meetings,
        Segments,
        Speakers,
        Persons,
        Participants,
        Queue,
        Dialogs,
        List,
        MissingKey,
        Settings,
        ResxStrings.Instance,
        new InlineDispatcher(),
        Time,
        new AppEnvironment(_profile.Folder, null, "x", null, "x", null),
        new OpenAiClient(Stub.BaseUrl, Keys, timeout: null),
        Clipboard,
        SaveDialog,
        Player,
        Recording,
        Search);
}
