using System.Collections.Concurrent;
using System.Diagnostics;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.Recording;

namespace MeetingAssist.Tests.Recording;

/// <summary>Records for a while and collects the session's events.</summary>
public abstract class RecordingTestBase
{
    private readonly List<Process> children = [];

    protected ConcurrentQueue<TrackLevels> Levels { get; } = new();

    protected ConcurrentQueue<Track> FailedTracks { get; } = new();

    protected async Task<TimeSpan> RecordAsync(IAudioRecorder recorder, RecordingTarget target, string folder, TimeSpan duration, Action? afterOneSecond = null)
    {
        var session = await recorder.StartAsync(target, folder);
        session.Levels += (_, levels) => Levels.Enqueue(levels);
        session.TrackFailed += (_, track) => FailedTracks.Enqueue(track);
        if (afterOneSecond is not null)
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
            afterOneSecond();
            duration -= TimeSpan.FromSeconds(1);
        }

        await Task.Delay(duration);
        return await session.StopAsync();
    }

    /// <summary>Starts a child process that is killed (by its id) after the test.</summary>
    protected Process StartChild(string fileName, string arguments)
    {
        var process = Process.Start(new ProcessStartInfo(fileName, arguments) { UseShellExecute = false, CreateNoWindow = true })!;
        children.Add(process);
        return process;
    }

    protected static string PlayCommand(string wav) =>
        $"-NoProfile -Command \"(New-Object Media.SoundPlayer '{wav}').PlaySync()\"";

    [TestCleanup]
    public void KillChildren()
    {
        foreach (var child in children)
        {
            if (!child.HasExited)
            {
                child.Kill(entireProcessTree: true);
                child.WaitForExit(3000);
            }

            child.Dispose();
        }
    }
}
