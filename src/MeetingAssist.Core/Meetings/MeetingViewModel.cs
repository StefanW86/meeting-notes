using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Data;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.Processing;
using MeetingAssist.Core.Recording;

namespace MeetingAssist.Core.Meetings;

/// <summary>One meeting: the result when it is done, else the progress of its processing.</summary>
public sealed partial class MeetingViewModel : EditableTitleViewModel, IDisposable
{
    private const int DeleteAttempts = 5;
    private static readonly TimeSpan DeleteRetryDelay = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(1);

    private readonly long _id;
    private readonly IMeetingRepository _meetings;
    private readonly ISegmentRepository _segments;
    private readonly IProcessingQueue _queue;
    private readonly IDialogService _dialogs;
    private readonly MeetingListViewModel _list;
    private readonly ISettingsStore _settings;
    private readonly IStrings _strings;
    private readonly TimeProvider _time;
    private readonly string _profileFolder;
    private readonly EventHandler<long> _onChanged;
    private readonly ITimer _timer;

    [ObservableProperty]
    public partial string DateText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Summary { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowResult), nameof(ShowNoSpeech))]
    public partial IReadOnlyList<TranscriptLine> Lines { get; private set; } = [];

    /// <summary>Null once the meeting is done.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowProcessing), nameof(ShowResult), nameof(ShowNoSpeech))]
    public partial ProcessingViewModel? Processing { get; private set; }

    public MeetingViewModel(
        long meetingId,
        IMeetingRepository meetings,
        ISegmentRepository segments,
        IProcessingQueue queue,
        IDialogService dialogs,
        MeetingListViewModel list,
        MissingKeyViewModel missingKey,
        ISettingsStore settings,
        IStrings strings,
        IDispatcher dispatcher,
        TimeProvider time,
        AppEnvironment environment)
    {
        _id = meetingId;
        _meetings = meetings;
        _segments = segments;
        _queue = queue;
        _dialogs = dialogs;
        _list = list;
        MissingKey = missingKey;
        _settings = settings;
        _strings = strings;
        _time = time;
        _profileFolder = environment.ProfileFolder;
        Load();
        _onChanged = (_, changed) =>
        {
            if (changed == meetingId)
            {
                dispatcher.Post(Load);
            }
        };
        queue.MeetingChanged += _onChanged;
        // The wait until the next attempt is shown in minutes.
        _timer = time.CreateTimer(_ => dispatcher.Post(Load), null, RefreshInterval, RefreshInterval);
    }

    public MissingKeyViewModel MissingKey { get; }

    public bool ShowProcessing => Processing is not null;

    public bool ShowNoSpeech => Processing is null && Lines.Count == 0;

    public bool ShowResult => Processing is null && Lines.Count > 0;

    public void Dispose()
    {
        _queue.MeetingChanged -= _onChanged;
        _timer.Dispose();
    }

    protected override bool SaveTitle(string title) => _meetings.SetTitle(_id, title);

    protected override void TitleSaved() => _list.Refresh();

    [RelayCommand]
    private void RetryNow()
    {
        _queue.RetryNow(_id);
        Load();
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (!await _dialogs.ConfirmDeleteMeetingAsync(Title))
        {
            return;
        }

        await _queue.CancelAsync(_id);
        _meetings.Delete(_id);
        await DeleteFolderAsync(new MeetingAudio(_profileFolder, _id).Folder);
        _list.ShowAfterRemoval(_id);
    }

    /// <summary>Retries briefly (a virus scanner or player may hold a file); a folder left over is removed at the next start.</summary>
    private static async Task DeleteFolderAsync(string folder)
    {
        for (var attempt = 1; Directory.Exists(folder); attempt++)
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (attempt == DeleteAttempts)
                {
                    return;
                }

                await Task.Delay(DeleteRetryDelay);
            }
        }
    }

    private void Load()
    {
        if (_meetings.Get(_id) is not { } meeting)
        {
            return;
        }

        var segments = _segments.GetByMeeting(_id);
        var start = MeetingGrouping.Local(meeting, _time);
        Title = meeting.Title;
        DateText = _strings.Format("Meeting_Date", start, start.AddMilliseconds(meeting.DurationMs));
        if (meeting.Status == MeetingStatus.Done)
        {
            Processing = null;
            Summary = meeting.Summary ?? string.Empty;
            Lines = [.. segments.Where(segment => !string.IsNullOrEmpty(segment.Text)).Select(Line)];
        }
        else
        {
            Lines = [];
            Processing = ProcessingViewModel.Create(meeting, segments, _profileFolder, _settings.AudioRetentionDays, _strings, _time);
        }
    }

    private TranscriptLine Line(Segment segment) => new(
        segment.Id,
        TimeSpan.FromMilliseconds(segment.StartMs).ToString(@"hh\:mm\:ss", System.Globalization.CultureInfo.InvariantCulture),
        _strings.Get(segment.Track == Track.Me ? "Speaker_Me" : "Speaker_Others"),
        segment.Track == Track.Me,
        segment.Text!);
}
