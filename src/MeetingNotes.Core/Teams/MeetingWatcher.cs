using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Recording;

namespace MeetingNotes.Core.Teams;

/// <summary>Watches Teams: offers a recording when a meeting begins and stops a recording when its meeting ends.</summary>
public sealed class MeetingWatcher
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    private readonly ITeamsMeeting _teams;
    private readonly ISettingsStore _settings;
    private readonly RecordingService _recording;
    private readonly SidebarRecordingViewModel _sidebar;
    private readonly IMeetingNotifications _notifications;
    private readonly IDispatcher _dispatcher;
    private readonly TimeProvider _time;
    private ITimer? _timer;

    // Changed only on the dispatcher.
    private bool _inMeeting;
    private bool _meetingSeenWhileRecording;

    public MeetingWatcher(
        ITeamsMeeting teams,
        ISettingsStore settings,
        RecordingService recording,
        SidebarRecordingViewModel sidebar,
        IMeetingNotifications notifications,
        IAppShell shell,
        IDispatcher dispatcher,
        TimeProvider time)
    {
        _teams = teams;
        _settings = settings;
        _recording = recording;
        _sidebar = sidebar;
        _notifications = notifications;
        _dispatcher = dispatcher;
        _time = time;
        notifications.StartRequested += (_, _) => dispatcher.Post(() =>
        {
            shell.ShowWindow();
            _ = sidebar.StartCommand.ExecuteAsync(null);
        });
        recording.RecordingStarted += (_, _) => dispatcher.Post(() =>
        {
            _meetingSeenWhileRecording = false;
            notifications.Clear();
        });
    }

    /// <summary>Raised on a background thread with every result read from Teams.</summary>
    public event EventHandler<TeamsMeetingSnapshot?>? SnapshotRead;

    /// <summary>Reads Teams at once and then every two seconds.</summary>
    public void Start()
    {
        _timer = _time.CreateTimer(_ => Poll(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _timer.Change(TimeSpan.Zero, Timeout.InfiniteTimeSpan);
    }

    // Re-armed after each read, so a slow read never overlaps the next one.
    // A failure here must neither end the app (this runs on a thread-pool thread) nor the recording, and the loop goes on.
    private void Poll()
    {
        try
        {
            // The window (participants, speaker) is only needed during a recording.
            var snapshot = _settings.MeetingDetection ? _teams.Read(_recording.IsRecording) : null;
            if (_settings.MeetingDetection)
            {
                RaiseSnapshotRead(snapshot);
            }

            _dispatcher.Post(() => Apply(snapshot));
        }
        catch (Exception)
        {
            // Nothing to report: the next read follows.
        }
        finally
        {
            _timer!.Change(PollInterval, Timeout.InfiniteTimeSpan);
        }
    }

    private void RaiseSnapshotRead(TeamsMeetingSnapshot? snapshot)
    {
        try
        {
            SnapshotRead?.Invoke(this, snapshot);
        }
        catch (Exception)
        {
            // A failing subscriber must not keep the detection from applying the read.
        }
    }

    private void Apply(TeamsMeetingSnapshot? snapshot)
    {
        var inMeeting = snapshot is not null;
        var began = inMeeting && !_inMeeting;
        var ended = !inMeeting && _inMeeting;
        _inMeeting = inMeeting;
        if (!_settings.MeetingDetection)
        {
            _meetingSeenWhileRecording = false;
            return;
        }

        if (!_recording.IsRecording)
        {
            if (began)
            {
                _notifications.ShowMeetingStarted();
            }
            else if (ended)
            {
                _notifications.Clear();
            }

            return;
        }

        if (inMeeting)
        {
            _meetingSeenWhileRecording = true;
            // Unknown (the meeting controls could not be read) keeps the last state.
            if (snapshot!.MicrophoneMuted is { } muted)
            {
                _recording.SetMicrophoneMuted(muted);
            }
        }
        else if (_meetingSeenWhileRecording)
        {
            _meetingSeenWhileRecording = false;
            _ = _sidebar.StopCommand.ExecuteAsync(null);
        }
    }
}
