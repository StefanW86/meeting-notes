using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Model;

namespace MeetingNotes.Core.Recording;

/// <summary>The only place that starts and stops a recording; at most one recording runs at a time.</summary>
public sealed class RecordingService(
    IMeetingRepository meetings,
    ISettingsStore settings,
    IAudioRecorder recorder,
    ITargetProcessLocator locator,
    ITeamsWindowTitle windowTitle,
    IAudioDevices devices,
    TimeProvider time,
    string profileFolder)
{
    private IRecordingSession? _session;
    private bool _starting;
    private Task<Meeting>? _stopping;

    public event EventHandler? RecordingStarted;

    public event EventHandler<long>? RecordingStopped;

    /// <summary>Raised on a background thread.</summary>
    public event EventHandler<TrackLevels>? Levels;

    /// <summary>Raised on a background thread.</summary>
    public event EventHandler<Track>? TrackFailed;

    public RecordingInfo? Current { get; private set; }

    /// <summary>The meeting of a recording that is starting, running or stopping.</summary>
    public long? ActiveMeetingId { get; private set; }

    public bool IsRecording => Current is not null;

    public bool IsStopping => _stopping is { IsCompleted: false };

    public TimeSpan Elapsed => _session?.Elapsed ?? TimeSpan.Zero;

    public async Task<RecordingStartResult> StartAsync()
    {
        if (IsRecording || _starting)
        {
            return RecordingStartResult.AlreadyRecording;
        }

        _starting = true;
        long? meetingId = null;
        var folder = string.Empty;
        try
        {
            var target = RecordingTarget.Find(locator, settings.MicrophoneDeviceId, settings.RecordMicrophone);
            var (title, fromTeams) = MeetingTitle.Suggest(windowTitle.FindTitles(target.ProcessId), time.GetLocalNow());
            var startedAt = time.GetUtcNow();
            meetingId = meetings.Create(title, startedAt);
            ActiveMeetingId = meetingId;
            folder = new MeetingAudio(profileFolder, meetingId.Value).Folder;
            Directory.CreateDirectory(folder);
            var session = await recorder.StartAsync(target, folder);
            session.Levels += (_, levels) => Levels?.Invoke(this, levels);
            session.TrackFailed += (_, track) => TrackFailed?.Invoke(this, track);
            _session = session;
            Current = new RecordingInfo(
                meetingId.Value, title, fromTeams, startedAt, target.RecordMicrophone ? MicrophoneName(session.UsedFallbackMicrophone) : string.Empty, session.UsedFallbackMicrophone);
        }
        catch (Exception exception)
        {
            ActiveMeetingId = null;
            if (meetingId is { } id)
            {
                meetings.Delete(id);
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, recursive: true);
                }
            }

            return exception switch
            {
                TargetProcessNotFoundException => RecordingStartResult.TargetProcessNotFound,
                MicrophoneNotFoundException => RecordingStartResult.MicrophoneNotFound,
                _ => RecordingStartResult.Failed,
            };
        }
        finally
        {
            _starting = false;
        }

        RecordingStarted?.Invoke(this, EventArgs.Empty);
        return RecordingStartResult.Started;
    }

    /// <summary>Ends both tracks, stores duration and status "Queued". On an error the recording ends anyway, the meeting becomes "Failed" and the error is rethrown. A second call while stopping returns the first stop.</summary>
    public Task<Meeting> StopAsync() => IsStopping ? _stopping! : _stopping = StopSessionAsync();

    private async Task<Meeting> StopSessionAsync()
    {
        var session = _session ?? throw new InvalidOperationException("No recording is running.");
        var id = Current!.MeetingId;
        try
        {
            var duration = await session.StopAsync();
            meetings.SetDuration(id, (long)duration.TotalMilliseconds);
            meetings.SetStatus(id, MeetingStatus.Queued);
        }
        catch
        {
            meetings.SetStatus(id, MeetingStatus.Failed);
            throw;
        }
        finally
        {
            _session = null;
            MicrophoneMuted = false;
            Current = null;
            ActiveMeetingId = null;
            RecordingStopped?.Invoke(this, id);
        }

        return meetings.Get(id)!;
    }

    /// <summary>Raised when <see cref="MicrophoneMuted"/> changes.</summary>
    public event EventHandler? MicrophoneMutedChanged;

    /// <summary>Whether the own microphone is muted in Teams, so the own track records silence; false again at every start.</summary>
    public bool MicrophoneMuted { get; private set; }

    public void SetMicrophoneMuted(bool muted)
    {
        if (_session is not { } session || muted == MicrophoneMuted)
        {
            return;
        }

        session.SetMicrophoneMuted(muted);
        MicrophoneMuted = muted;
        MicrophoneMutedChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <returns>False, and the old title stays, when the new one is blank.</returns>
    public bool SetTitle(string title) =>
        Current is { } current && meetings.SetTitle(current.MeetingId, title);

    private string MicrophoneName(bool usedFallback)
    {
        var id = settings.MicrophoneDeviceId;
        var device = usedFallback || id.Length == 0
            ? devices.GetDefaultCommunicationMicrophone()
            : devices.GetMicrophones().FirstOrDefault(microphone => microphone.Id == id);
        return device?.Name ?? string.Empty;
    }
}
