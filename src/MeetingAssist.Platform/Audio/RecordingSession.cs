using System.Diagnostics;
using System.Runtime.InteropServices;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.Recording;

namespace MeetingAssist.Platform.Audio;

/// <summary>Writes two sources to me.wav and others.wav on one timeline, reports levels and failures.</summary>
internal sealed class RecordingSession : IRecordingSession
{
    private static readonly TimeSpan LevelInterval = TimeSpan.FromMilliseconds(100);

    private readonly TimeProvider time = TimeProvider.System;
    private readonly long start;
    private readonly Process target;
    private readonly Channel me;
    private readonly Channel others;
    private readonly ITimer levelTimer;
    private TimeSpan? duration;

    private RecordingSession(Process target, string folder, IAudioSource meSource, IAudioSource othersSource, bool usedFallbackMicrophone)
    {
        this.target = target;
        UsedFallbackMicrophone = usedFallbackMicrophone;
        me = new Channel(Track.Me, meSource, new TimelineWavWriter(Path.Combine(folder, RecordingFiles.For(Track.Me)), time));
        others = new Channel(Track.Others, othersSource, new TimelineWavWriter(Path.Combine(folder, RecordingFiles.For(Track.Others)), time));
        start = time.GetTimestamp();
        levelTimer = time.CreateTimer(_ => ReportLevels(), null, LevelInterval, LevelInterval);
    }

    public event EventHandler<TrackLevels>? Levels;

    public event EventHandler<Track>? TrackFailed;

    public TimeSpan Elapsed => duration ?? time.GetElapsedTime(start);

    public bool UsedFallbackMicrophone { get; }

    /// <exception cref="TargetProcessNotFoundException">The process is not running.</exception>
    public static Process OpenTarget(int processId)
    {
        try
        {
            var process = Process.GetProcessById(processId);
            if (!process.HasExited)
            {
                return process;
            }

            process.Dispose();
        }
        catch (ArgumentException)
        {
            // Not running.
        }

        throw new TargetProcessNotFoundException();
    }

    /// <summary>Takes ownership of the target process and both sources.</summary>
    public static RecordingSession Start(Process target, string folder, IAudioSource me, IAudioSource others, bool usedFallbackMicrophone)
    {
        var session = new RecordingSession(target, folder, me, others, usedFallbackMicrophone);
        session.StartSources();
        return session;
    }

    public async Task<TimeSpan> StopAsync()
    {
        await levelTimer.DisposeAsync();
        target.Exited -= OnTargetExited;
        await Task.Run(() =>
        {
            me.Source.Dispose();
            others.Source.Dispose();
        });
        duration = time.GetElapsedTime(start);
        me.Close();
        others.Close();
        target.Dispose();
        return duration.Value;
    }

    private void StartSources()
    {
        target.EnableRaisingEvents = true;
        target.Exited += OnTargetExited;
        foreach (var channel in new[] { me, others })
        {
            channel.Source.Start((pcm, capturedAt) => channel.Write(pcm, capturedAt), () => Fail(channel));
        }

        if (target.HasExited)
        {
            Fail(others);
        }
    }

    private void OnTargetExited(object? sender, EventArgs e) => Fail(others);

    private void Fail(Channel channel)
    {
        if (channel.Fail())
        {
            TrackFailed?.Invoke(this, channel.Track);
        }
    }

    private void ReportLevels() => Levels?.Invoke(this, new TrackLevels(me.TakePeak(), others.TakePeak()));

    /// <summary>One track; a failed track is filled with silence instead of the source's data.</summary>
    private sealed class Channel(Track track, IAudioSource source, TimelineWavWriter writer)
    {
        private readonly Lock gate = new();
        private bool failed;
        private bool closed;
        private double peak;

        public Track Track => track;

        public IAudioSource Source => source;

        public void Write(ReadOnlySpan<byte> pcm, long? capturedAt)
        {
            lock (gate)
            {
                if (failed || closed)
                {
                    return;
                }

                writer.Write(pcm, capturedAt);
                foreach (var sample in MemoryMarshal.Cast<byte, short>(pcm))
                {
                    peak = Math.Max(peak, Math.Abs(sample / 32768.0));
                }
            }
        }

        /// <returns>True the first time.</returns>
        public bool Fail()
        {
            lock (gate)
            {
                var first = !failed && !closed;
                failed = true;
                return first;
            }
        }

        public double TakePeak()
        {
            lock (gate)
            {
                if (failed && !closed)
                {
                    writer.FillSilence();
                }

                var taken = peak;
                peak = 0;
                return taken;
            }
        }

        public void Close()
        {
            lock (gate)
            {
                closed = true;
                writer.FillSilence();
                writer.Dispose();
            }
        }
    }
}
