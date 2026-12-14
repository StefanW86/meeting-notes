using System.Globalization;
using System.Text.Json;
using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Live;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.OpenAi;
using MeetingNotes.Core.Processing;
using MeetingNotes.Core.Recording;
using MeetingNotes.Core.Segmentation;
using MeetingNotes.Core.Speakers;
using MeetingNotes.Core.Teams;
using MeetingNotes.Tests.Meetings;
using MeetingNotes.Tests.Speakers;
using MeetingNotes.TestSupport;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Time.Testing;

namespace MeetingNotes.Tests.Processing;

public abstract class ProcessingTestBase
{
    protected const string Transcriptions = "/v1/audio/transcriptions";
    protected const string Responses = "/v1/responses";
    protected static readonly DateTimeOffset Start = new(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly List<ProcessingQueue> _queues = [];

    protected TestProfile Profile { get; private set; } = null!;

    protected MemoryApiKeyStore ApiKeys { get; private set; } = null!;

    protected OpenAiStub Stub { get; private set; } = null!;

    protected FakeTimeProvider Time { get; private set; } = null!;

    protected MeetingRepository Meetings { get; private set; } = null!;

    protected SegmentRepository Segments { get; private set; } = null!;

    protected SettingsStore Settings { get; private set; } = null!;

    protected SpeakerRepository Speakers { get; private set; } = null!;

    protected PersonRepository Persons { get; private set; } = null!;

    protected ParticipantRepository Participants { get; private set; } = null!;

    internal FakeEmbedder Embedder { get; } = new();

    internal SpeakerAssigner Assigner => new(Speakers, Persons, Segments, Embedder, Settings);

    internal ActiveSpeakerLog SpeakerLog { get; } = new();

    internal SpeakerSuggester Suggester => new(Speakers, SpeakerLog);

    internal FakeSegmenter Segmenter { get; } = new();

    internal FakeCompressor Compressor { get; } = new();

    protected IEnumerable<StubRequest> TranscriptionRequests => Stub.Requests.Where(request => request.Path == Transcriptions);

    protected IEnumerable<StubRequest> SummaryRequests => Stub.Requests.Where(request => request.Path == Responses);

    [TestInitialize]
    public void CreateProfile()
    {
        Profile = TestProfile.Create();
        ApiKeys = new MemoryApiKeyStore("sk-test");
        Stub = new OpenAiStub();
        Time = new FakeTimeProvider(Start);
        var database = new Database(Profile.Folder);
        Meetings = new MeetingRepository(database);
        Segments = new SegmentRepository(database);
        Settings = new SettingsStore(database);
        Speakers = new SpeakerRepository(database, TimeProvider.System);
        Persons = new PersonRepository(database, TimeProvider.System);
        Participants = new ParticipantRepository(database);
    }

    [TestCleanup]
    public async Task DeleteProfile()
    {
        foreach (var queue in _queues)
        {
            await queue.DisposeAsync();
        }

        Stub.Dispose();
        SqliteConnection.ClearAllPools();
        Profile.Dispose();
    }

    protected static SegmentRange Me(long startMs, long endMs) => new(Track.Me, startMs, endMs);

    protected static SegmentRange Others(long startMs, long endMs) => new(Track.Others, startMs, endMs);

    /// <summary>The file size the stub sees for a segment of this length (16 kHz mono 16 bit plus the 44-byte header).</summary>
    protected static int WavSize(int durationMs) => 44 + (durationMs * 32);

    protected async Task<ProcessingQueue> StartQueueAsync(IApiKeyStore? apiKeys = null, IMeetingRepository? queueMeetings = null, long? recordingMeetingId = null, Func<long?>? busyMeetingId = null)
    {
        apiKeys ??= ApiKeys;
        var processor = CreateProcessor(Segmenter, apiKeys);
        var queue = new ProcessingQueue(processor, queueMeetings ?? Meetings, apiKeys, Time, Profile.Folder, busyMeetingId ?? (() => recordingMeetingId));
        _queues.Add(queue);
        await queue.StartAsync();
        return queue;
    }

    protected MeetingProcessor CreateProcessor(ISegmenter segmenter, IApiKeyStore? apiKeys = null)
    {
        var openAi = new OpenAiClient(Stub.BaseUrl, apiKeys ?? ApiKeys, timeout: null);
        return new MeetingProcessor(Meetings, Segments, new MeetingTranscriber(Segments, segmenter, openAi, Assigner, Suggester, Profile.Folder), openAi, Settings, Compressor, Speakers, Persons, ResxStrings.Instance, Time, Profile.Folder);
    }

    /// <summary>A queued meeting with 10 s WAVs on both tracks; the segmenter returns <paramref name="ranges"/> for it.</summary>
    protected long AddMeeting(DateTimeOffset startedAt, params SegmentRange[] ranges)
    {
        var id = Meetings.Create("Meeting", startedAt);
        Meetings.SetDuration(id, 10_000);
        Meetings.SetStatus(id, MeetingStatus.Queued);
        var folder = AudioFolder(id);
        Directory.CreateDirectory(folder);
        TestAudio.WriteWav(WavPath(id, Track.Me), (440, 10));
        TestAudio.WriteWav(WavPath(id, Track.Others), (1000, 10));
        Segmenter.Ranges[folder] = ranges;
        return id;
    }

    protected string AudioFolder(long id) => Path.Combine(Profile.Folder, "audio", id.ToString(CultureInfo.InvariantCulture));

    protected string WavPath(long id, Track track) => Path.Combine(AudioFolder(id), RecordingFiles.For(track));

    protected string CompressedPath(long id) => Path.Combine(AudioFolder(id), "audio.m4a");

    protected void AnswerTranscription(string text) => Stub.Enqueue(Transcriptions, 200, JsonSerializer.Serialize(new { text }));

    protected void AnswerSummary(string markdown) => Stub.Enqueue(
        Responses, 200, JsonSerializer.Serialize(new { output = new[] { new { type = "message", content = new[] { new { type = "output_text", text = markdown } } } } }));

    protected Meeting Meeting(long id) => Meetings.Get(id)!;

    protected static async Task WaitUntil(Func<bool> condition, string what, int timeoutMs = 10_000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                Assert.Fail($"Timed out waiting for: {what}");
            }

            await Task.Delay(20);
        }
    }

    protected Task WaitForStatus(long id, MeetingStatus status) =>
        WaitUntil(() => Meetings.Get(id)?.Status == status, $"meeting {id} {status}, is {Meetings.Get(id)?.Status}");

    protected Task WaitForAttempt(long id, int attempt) =>
        WaitUntil(() => Meetings.Get(id) is { Status: MeetingStatus.Failed } meeting && meeting.Attempt == attempt, $"meeting {id} failed attempt {attempt}");

    /// <summary>Clears the length fields like a writer that ended before updating the header.</summary>
    protected static void BreakLengthFields(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var dataSizeOffset = bytes.AsSpan().IndexOf("data"u8) + 4;
        bytes.AsSpan(4, 4).Clear();
        bytes.AsSpan(dataSizeOffset, 4).Clear();
        File.WriteAllBytes(path, bytes);
    }
}
