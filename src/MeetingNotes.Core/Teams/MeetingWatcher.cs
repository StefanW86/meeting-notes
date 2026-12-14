using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Recording;

namespace MeetingNotes.Core.Teams;

/// <summary>Watches Teams: offers a recording when a meeting begins and stops a recording 30 s after its meeting ended.</summary>
public sealed class MeetingWatcher
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan GracePeriod = TimeSpan.FromSeconds(30);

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
    private bool _continuedByUser;
    private DateTimeOffset? _stopAt;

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
        notifications.ContinueRequested += (_, _) => dispatcher.Post(ContinueRecording);
        recording.RecordingStarted += (_, _) => dispatcher.Post(() =>
        {
            _meetingSeenWhileRecording = false;
            _continuedByUser = false;
            notifications.Clear();
        });
        recording.RecordingStopped += (_, _) => dispatcher.Post(EndCountdown);
    }

    /// <summary>Raised on a background thread with every result read from Teams.</summary>
    public event EventHandler<TeamsMeetingSnapshot?>? SnapshotRead;

    public bool IsStopPending => _stopAt is not null;

    public TimeSpan StopRemaining => _stopAt is { } stopAt && stopAt > _time.GetUtcNow() ? stopAt - _time.GetUtcNow() : TimeSpan.Zero;

    /// <summary>Reads Teams at once and then every two seconds.</summary>
    public void Start()
    {
        _timer = _time.CreateTimer(_ => Poll(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _timer.Change(TimeSpan.Zero, Timeout.InfiniteTimeSpan);
    }

    /// <summary>Ends the countdown; this recording then no longer stops by itself.</summary>
    public void ContinueRecording()
    {
        if (IsStopPending)
        {
            _continuedByUser = true;
            EndCountdown();
        }
    }

    // Re-armed after each read, so a slow read never overlaps the next one.
    private void Poll()
    {
        var snapshot = _teams.Read(true);
        SnapshotRead?.Invoke(this, snapshot);
        _dispatcher.Post(() => Apply(snapshot is not null));
        _timer!.Change(PollInterval, Timeout.InfiniteTimeSpan);
    }

    private void Apply(bool inMeeting)
    {
        var began = inMeeting && !_inMeeting;
        _inMeeting = inMeeting;
        if (!_settings.MeetingDetection)
        {
            _meetingSeenWhileRecording = false;
            EndCountdown();
            return;
        }

        if (!_recording.IsRecording)
        {
            if (began)
            {
                _notifications.ShowMeetingStarted();
            }

            return;
        }

        if (inMeeting)
        {
            _meetingSeenWhileRecording = true;
            EndCountdown();
        }
        else if (_stopAt is { } stopAt)
        {
            if (_time.GetUtcNow() >= stopAt)
            {
                EndCountdown();
                _ = _sidebar.StopCommand.ExecuteAsync(null);
            }
        }
        else if (_meetingSeenWhileRecording && !_continuedByUser)
        {
            _stopAt = _time.GetUtcNow() + GracePeriod;
            _notifications.ShowStopCountdown((int)GracePeriod.TotalSeconds);
        }
    }

    private void EndCountdown()
    {
        if (_stopAt is null)
        {
            return;
        }

        _stopAt = null;
        _notifications.Clear();
    }
}
