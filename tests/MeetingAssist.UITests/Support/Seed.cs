using MeetingAssist.Core.Data;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.Recording;
using MeetingAssist.Platform.Audio;
using MeetingAssist.TestSupport;
using Microsoft.Data.Sqlite;

namespace MeetingAssist.UITests.Support;

/// <summary>Creates meetings with their sections in a test profile, before the app starts.</summary>
public static class Seed
{
    public static Segment Section(Track track, int startMs, string? text) => new(0, 0, track, startMs, startMs + 1000, text);

    /// <summary>A finished meeting with summary and sections.</summary>
    public static long Done(TestProfile profile, string title, DateTimeOffset startedAt, string summary, params Segment[] sections) =>
        Create(profile, title, startedAt, 52 * 60_000, sections, id => (summary, MeetingStatus.Done));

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
