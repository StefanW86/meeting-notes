using MeetingNotes.Core.Data;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.Recording;
using MeetingNotes.Platform.Audio;
using MeetingNotes.TestSupport;
using Microsoft.Data.Sqlite;

namespace MeetingNotes.UITests.Support;

/// <summary>Creates meetings with their sections in a test profile, before the app starts.</summary>
public static class Seed
{
    public static Segment Section(Track track, int startMs, string? text) => new(0, 0, track, startMs, startMs + 1000, text);

    /// <summary>A finished meeting with summary and sections.</summary>
    public static long Done(TestProfile profile, string title, DateTimeOffset startedAt, string summary, params Segment[] sections) =>
        Create(profile, title, startedAt, 52 * 60_000, sections, id => (summary, MeetingStatus.Done));

    /// <summary>The person with this name, created when there is none.</summary>
    public static long Person(TestProfile profile, string name) => WithDatabase(profile, database =>
    {
        var persons = new PersonRepository(database, TimeProvider.System);
        return persons.FindByName(name)?.Id ?? persons.Create(name);
    });

    /// <summary>A speaker with the next number in the meeting, optionally of a person.</summary>
    public static long Speaker(TestProfile profile, long meetingId, long? personId = null) =>
        WithDatabase(profile, database => new SpeakerRepository(database, TimeProvider.System).Create(meetingId, personId, null).Id);

    /// <summary>Lets the speaker say the section that starts at <paramref name="startMs"/>.</summary>
    public static void Says(TestProfile profile, long meetingId, long speakerId, int startMs) => WithDatabase(profile, database =>
    {
        var segments = new SegmentRepository(database);
        segments.SetSpeaker(segments.GetByMeeting(meetingId).Single(segment => segment.StartMs == startMs).Id, speakerId);
        return 0;
    });

    /// <summary>A meeting that failed with a network error; has 10 s of audio for the sections to resume on.</summary>
    public static long Failed(TestProfile profile, string title, DateTimeOffset startedAt, params Segment[] sections) =>
        Create(profile, title, startedAt, 10_000, sections, id => (null, MeetingStatus.Failed));

    /// <summary>Gives the meeting a real audio.m4a of 10 s (left 440 Hz, right 1000 Hz), as the processing leaves it.</summary>
    public static void Audio(TestProfile profile, long meetingId)
    {
        var audio = new MeetingAudio(profile.Folder, meetingId);
        Directory.CreateDirectory(audio.Folder);
        TestAudio.WriteWav(audio.Wav(Track.Me), (440, 10));
        TestAudio.WriteWav(audio.Wav(Track.Others), (1000, 10));
        new AacAudioCompressor().Compress(audio.Wav(Track.Me), audio.Wav(Track.Others), audio.Compressed);
        audio.DeleteWavs();
    }

    /// <summary>Marks the audio of the meeting as deleted, as the retention does.</summary>
    public static void AudioDeleted(TestProfile profile, long meetingId, DateTimeOffset deletedAt)
    {
        try
        {
            new MeetingRepository(new Database(profile.Folder)).MarkAudioDeleted(meetingId, deletedAt);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
        }
    }

    private static T WithDatabase<T>(TestProfile profile, Func<Database, T> action)
    {
        try
        {
            return action(new Database(profile.Folder));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
        }
    }

    private static long Create(
        TestProfile profile, string title, DateTimeOffset startedAt, long durationMs, Segment[] sections, Func<long, (string? Summary, MeetingStatus Status)> outcome)
    {
        try
        {
            var database = new Database(profile.Folder);
            var meetings = new MeetingRepository(database);
            var id = meetings.Create(title, startedAt);
            meetings.SetDuration(id, durationMs);
            new SegmentRepository(database).Replace(id, sections);
            var (summary, status) = outcome(id);
            if (status == MeetingStatus.Done)
            {
                meetings.SetSummary(id, summary);
                meetings.MarkDone(id, startedAt.AddHours(1));
            }
            else
            {
                meetings.SetStatus(id, status, ProcessingError.Network);
                meetings.SetRetry(id, 2, DateTimeOffset.Now.AddHours(1));
                var folder = Path.Combine(profile.Folder, "audio", id.ToString());
                Directory.CreateDirectory(folder);
                TestAudio.WriteWav(Path.Combine(folder, "me.wav"), (440, 10));
                TestAudio.WriteWav(Path.Combine(folder, "others.wav"), (1000, 10));
            }

            return id;
        }
        finally
        {
            SqliteConnection.ClearAllPools();
        }
    }
}
