using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Live;
using MeetingNotes.Core.Meetings;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.Speakers;
using MeetingNotes.Core.Teams;

namespace MeetingNotes.Core.Recording;

/// <summary>The recording view: title, consent notice, levels, warnings and live transcript of the running recording.</summary>
public sealed partial class RecordingViewModel : EditableTitleViewModel
{
    private static readonly TimeSpan CopiedDuration = TimeSpan.FromSeconds(2);

    private readonly RecordingService _service;
    // Kept after the stop: the view can still be showing the meeting for a moment.
    private long _meetingId;
    private readonly LiveTranscription _live;
    private readonly MeetingWatcher _watcher;
    private readonly ISegmentRepository _segments;
    private readonly ISpeakerRepository _speakers;
    private readonly IPersonRepository _persons;
    private readonly IParticipantRepository _participants;
    private readonly ISettingsStore _settings;
    private readonly IStrings _strings;
    private readonly IClipboard _clipboard;
    private readonly IDispatcher _dispatcher;
    private readonly TimeProvider _time;

    [ObservableProperty]
    public partial bool TitleFromTeams { get; private set; }

    [ObservableProperty]
    public partial string StartedTime { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ConsentText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsCopied { get; private set; }

    [ObservableProperty]
    public partial string MicrophoneName { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool UsedFallbackMicrophone { get; private set; }

    /// <summary>0 to 100.</summary>
    [ObservableProperty]
    public partial double LevelMe { get; private set; }

    /// <summary>0 to 100.</summary>
    [ObservableProperty]
    public partial double LevelOthers { get; private set; }

    [ObservableProperty]
    public partial bool MeTrackFailed { get; private set; }

    [ObservableProperty]
    public partial bool OthersTrackFailed { get; private set; }

    /// <summary>The participants of the running recording; null before the first recording.</summary>
    [ObservableProperty]
    public partial ParticipantsViewModel? Participants { get; private set; }

    /// <summary>The segments of the running recording by start time, without those that turned out empty.</summary>
    public ObservableCollection<TranscriptLine> Lines { get; } = [];

    public bool IsTranscriptEmpty => Lines.Count == 0;

    /// <summary>The meeting has ended and the recording stops by itself soon.</summary>
    [ObservableProperty]
    public partial bool IsStopPending { get; private set; }

    [ObservableProperty]
    public partial string StopCountdownText { get; private set; } = string.Empty;

    /// <summary>Why the live transcript rests; null while it runs.</summary>
    [ObservableProperty]
    public partial string? LivePausedText { get; private set; }

    public RecordingViewModel(
        RecordingService service,
        LiveTranscription live,
        MeetingWatcher watcher,
        ParticipantCollector collector,
        ISegmentRepository segments,
        ISpeakerRepository speakers,
        IPersonRepository persons,
        IParticipantRepository participants,
        ISettingsStore settings,
        IStrings strings,
        IClipboard clipboard,
        IDispatcher dispatcher,
        TimeProvider time)
    {
        _service = service;
        _live = live;
        _watcher = watcher;
        _segments = segments;
        _speakers = speakers;
        _persons = persons;
        _participants = participants;
        _settings = settings;
        _strings = strings;
        _clipboard = clipboard;
        _dispatcher = dispatcher;
        _time = time;
        if (service.IsRecording)
        {
            Load();
        }

        service.RecordingStarted += (_, _) => dispatcher.Post(Load);
        service.Levels += (_, levels) => dispatcher.Post(() =>
        {
            LevelMe = levels.Me * 100;
            LevelOthers = levels.Others * 100;
            // The level report ticks about ten times per second, which keeps the remaining time current.
            ShowStopCountdown();
        });
        service.TrackFailed += (_, track) => dispatcher.Post(() =>
        {
            MeTrackFailed |= track == Track.Me;
            OthersTrackFailed |= track == Track.Others;
        });
        live.Changed += (_, _) => dispatcher.Post(RefreshTranscript);
        collector.Changed += (_, _) => dispatcher.Post(() => Participants?.Refresh());
    }

    protected override bool SaveTitle(string title) => _service.SetTitle(title);

    protected override void TitleSaved() => TitleFromTeams = false;

    [RelayCommand]
    private async Task CopyConsentAsync()
    {
        _clipboard.SetText(ConsentText);
        IsCopied = true;
        await Task.Delay(CopiedDuration, _time);
        IsCopied = false;
    }

    [RelayCommand]
    private void ContinueRecording()
    {
        _watcher.ContinueRecording();
        ShowStopCountdown();
    }

    private void ShowStopCountdown()
    {
        IsStopPending = _watcher.IsStopPending;
        StopCountdownText = _strings.Format("StopCountdown_Text", (int)Math.Ceiling(_watcher.StopRemaining.TotalSeconds));
    }

    /// <summary>The picker for the speaker of the section; the transcript is reloaded when it assigns.</summary>
    public SpeakerPickerViewModel OpenSpeakerPicker(long segmentId)
    {
        var picker = new SpeakerPickerViewModel(_meetingId, segmentId, _segments, _speakers, _persons, _participants, _strings);
        picker.Assigned += (_, _) => RefreshTranscript();
        return picker;
    }

    /// <summary>Takes the suggested name of the speaker of the section as the person, as choosing it in the picker would.</summary>
    public void ConfirmSpeaker(long segmentId) => OpenSpeakerPicker(segmentId).AssignCommand.Execute(null);

    private void Load()
    {
        if (_service.Current is not { } info)
        {
            return;
        }

        _meetingId = info.MeetingId;
        Title = info.Title;
        TitleFromTeams = info.TitleFromTeams;
        StartedTime = TimeZoneInfo.ConvertTime(info.StartedAt, _time.LocalTimeZone).ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        IsEditingTitle = false;
        ConsentText = _settings.ConsentText;
        MicrophoneName = info.MicrophoneName;
        UsedFallbackMicrophone = info.UsedFallbackMicrophone;
        LevelMe = 0;
        LevelOthers = 0;
        MeTrackFailed = false;
        OthersTrackFailed = false;
        ShowStopCountdown();
        Participants = new ParticipantsViewModel(info.MeetingId, _participants, _persons, _strings);
        Lines.Clear();
        RefreshTranscript();
    }

    private void RefreshTranscript()
    {
        if (_service.Current is not { } current)
        {
            return;
        }

        // Changed in place, so the list keeps its scroll position.
        var speakers = _speakers.GetByMeeting(current.MeetingId);
        var persons = _persons.GetAll();
        List<TranscriptLine> fresh = [.. _segments.GetByMeeting(current.MeetingId).Where(segment => segment.Text is not "").Select(segment => TranscriptLine.Of(segment, _strings, speakers, persons))];
        for (var i = 0; i < fresh.Count; i++)
        {
            if (i == Lines.Count)
            {
                Lines.Add(fresh[i]);
            }
            else if (Lines[i].Id != fresh[i].Id || Lines[i].Text != fresh[i].Text || Lines[i].SpeakerLabel != fresh[i].SpeakerLabel || Lines[i].IsOpen != fresh[i].IsOpen)
            {
                Lines[i] = fresh[i];
            }
        }

        while (Lines.Count > fresh.Count)
        {
            Lines.RemoveAt(Lines.Count - 1);
        }

        OnPropertyChanged(nameof(IsTranscriptEmpty));
        LivePausedText = _live.Paused is { } error ? _strings.Format("LivePaused_Text", ErrorTexts.Get(_strings, error)) : null;
    }
}
