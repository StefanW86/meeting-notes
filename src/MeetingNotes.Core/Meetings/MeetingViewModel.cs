using System.ComponentModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Audio;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.OpenAi;
using MeetingNotes.Core.Processing;
using MeetingNotes.Core.Recording;
using MeetingNotes.Core.Search;
using MeetingNotes.Core.Speakers;

namespace MeetingNotes.Core.Meetings;

/// <summary>One meeting: the result when it is done, else the progress of its processing.</summary>
public sealed partial class MeetingViewModel : EditableTitleViewModel, IDisposable
{
    private const int DeleteAttempts = 5;
    private static readonly TimeSpan DeleteRetryDelay = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan CopiedDuration = TimeSpan.FromSeconds(2);

    private readonly long _id;
    private readonly IMeetingRepository _meetings;
    private readonly ISegmentRepository _segments;
    private readonly ISpeakerRepository _speakers;
    private readonly IPersonRepository _persons;
    private readonly IParticipantRepository _participants;
    private readonly IProcessingQueue _queue;
    private readonly IDialogService _dialogs;
    private readonly MeetingListViewModel _list;
    private readonly ISettingsStore _settings;
    private readonly IStrings _strings;
    private readonly TimeProvider _time;
    private readonly IOpenAiClient _openAi;
    private readonly IClipboard _clipboard;
    private readonly IFileSaveDialog _fileSave;
    private readonly string _profileFolder;
    private readonly EventHandler<long> _onChanged;
    private readonly SearchViewModel _search;
    private readonly ITimer _timer;

    [ObservableProperty]
    public partial string DateText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Summary { get; private set; } = string.Empty;

    partial void OnSummaryChanged(string value) => NotifyShareCommands();

    partial void OnIsRegeneratingChanged(bool value) => NotifyShareCommands();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowResult), nameof(ShowNoSpeech))]
    public partial IReadOnlyList<TranscriptLine> Lines { get; private set; } = [];

    partial void OnLinesChanged(IReadOnlyList<TranscriptLine> value) => NotifyShareCommands();

    /// <summary>Null once the meeting is done.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowProcessing), nameof(ShowResult), nameof(ShowNoSpeech))]
    public partial ProcessingViewModel? Processing { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEdit), nameof(CanShare))]
    public partial bool IsRegenerating { get; private set; }

    /// <summary>Null when the last attempt to regenerate the summary worked.</summary>
    [ObservableProperty]
    public partial string? SummaryError { get; private set; }

    /// <summary>Null when the last export worked or was cancelled.</summary>
    [ObservableProperty]
    public partial string? ExportError { get; private set; }

    [ObservableProperty]
    public partial bool IsCopied { get; private set; }

    public MeetingViewModel(
        long meetingId,
        IMeetingRepository meetings,
        ISegmentRepository segments,
        ISpeakerRepository speakers,
        IPersonRepository persons,
        IParticipantRepository participants,
        IProcessingQueue queue,
        IDialogService dialogs,
        MeetingListViewModel list,
        MissingKeyViewModel missingKey,
        ISettingsStore settings,
        IStrings strings,
        IDispatcher dispatcher,
        TimeProvider time,
        AppEnvironment environment,
        IOpenAiClient openAi,
        IClipboard clipboard,
        IFileSaveDialog fileSave,
        IAudioPlayer player,
        RecordingService recording,
        SearchViewModel search)
    {
        _search = search;
        _id = meetingId;
        _meetings = meetings;
        _segments = segments;
        _speakers = speakers;
        _persons = persons;
        _participants = participants;
        _queue = queue;
        _dialogs = dialogs;
        _list = list;
        MissingKey = missingKey;
        _settings = settings;
        _strings = strings;
        _time = time;
        _profileFolder = environment.ProfileFolder;
        _openAi = openAi;
        _clipboard = clipboard;
        _fileSave = fileSave;
        Participants = new ParticipantsViewModel(meetingId, participants, persons, strings);
        Participants.Changed += (_, _) => OnPropertyChanged(nameof(ParticipantsSummary));
        Audio = new AudioBarViewModel(player, dispatcher, strings, time, _profileFolder, recording);
        SummaryEdit = new SummaryEditViewModel(() => Summary, text =>
        {
            _meetings.SetSummary(_id, text, edited: true);
            Load();
            _search.Refresh();
        });
        TranscriptEdit = new TranscriptEditViewModel(() => Lines, changes =>
        {
            _segments.SetTexts(changes.Select(change => (change.Id, (string?)change.Text)));
            Load();
            _search.Refresh();
        });
        SummaryEdit.PropertyChanged += OnEditingChanged;
        TranscriptEdit.PropertyChanged += OnEditingChanged;
        Load();
        if (search.TakeJumpSegment(meetingId) is { } segmentId)
        {
            JumpSegmentId = segmentId;
            Audio.Select(segmentId);
        }

        search.PropertyChanged += OnSearchChanged;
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

    public AudioBarViewModel Audio { get; }

    public ParticipantsViewModel Participants { get; }

    public string ParticipantsSummary => Participants.Items.Count == 0
        ? _strings.Get("Meeting_ParticipantsNone")
        : _strings.Format("Meeting_Participants", string.Join(", ", Participants.Items));

    public SummaryEditViewModel SummaryEdit { get; }

    public TranscriptEditViewModel TranscriptEdit { get; }

    /// <summary>The section that a search hit pointed to; the view scrolls to it.</summary>
    public long? JumpSegmentId { get; }

    public bool HasUnsavedChanges => SummaryEdit.HasChanges || TranscriptEdit.HasChanges;

    /// <summary>Regenerating, copying and exporting wait until the editing and the regenerating are done.</summary>
    public bool CanShare => !SummaryEdit.IsEditing && !TranscriptEdit.IsEditing && !IsRegenerating;

    public bool CanEdit => !IsRegenerating;

    public bool ShowProcessing => Processing is not null;

    public bool ShowNoSpeech => Processing is null && Lines.Count == 0;

    public bool ShowResult => Processing is null && Lines.Count > 0;

    public void Dispose()
    {
        _queue.MeetingChanged -= _onChanged;
        _search.PropertyChanged -= OnSearchChanged;
        _timer.Dispose();
        Audio.Dispose();
    }

    /// <summary>Asks before unsaved changes are lost; leaving is allowed once the user agreed, else the list marks this meeting again.</summary>
    public async Task<bool> ConfirmLeaveAsync()
    {
        if (!HasUnsavedChanges)
        {
            return true;
        }

        if (!await _dialogs.ConfirmDiscardChangesAsync())
        {
            _list.Select(_id);
            return false;
        }

        DiscardEdits();
        return true;
    }

    private void DiscardEdits()
    {
        SummaryEdit.CancelCommand.Execute(null);
        TranscriptEdit.CancelCommand.Execute(null);
    }

    protected override bool SaveTitle(string title) => _meetings.SetTitle(_id, title);

    protected override void TitleSaved()
    {
        _list.Refresh();
        _search.Refresh();
        TitleHighlights = Ranges(Title);
    }

    [RelayCommand]
    private void RetryNow()
    {
        _queue.RetryNow(_id);
        Load();
    }

    [RelayCommand(CanExecute = nameof(CanRegenerate))]
    private async Task RegenerateSummaryAsync()
    {
        if (_meetings.Get(_id) is { SummaryEdited: true } && !await _dialogs.ConfirmRegenerateSummaryAsync())
        {
            return;
        }

        SummaryError = null;
        IsRegenerating = true;
        try
        {
            var summary = await _openAi.SummarizeAsync(TranscriptFormatter.Format(_segments.GetByMeeting(_id), _strings, _speakers.GetByMeeting(_id), _persons.GetAll()), _settings.SummaryPrompt);
            _meetings.SetSummary(_id, summary);
            Load();
            _search.Refresh();
        }
        catch (OpenAiException ex)
        {
            SummaryError = ErrorTexts.Get(_strings, ex.Error);
        }
        finally
        {
            IsRegenerating = false;
        }
    }

    private void OnEditingChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SummaryEditViewModel.IsEditing))
        {
            return;
        }

        OnPropertyChanged(nameof(CanShare));
        NotifyShareCommands();
    }

    private void NotifyShareCommands()
    {
        RegenerateSummaryCommand.NotifyCanExecuteChanged();
        CopySummaryCommand.NotifyCanExecuteChanged();
        CopyTranscriptCommand.NotifyCanExecuteChanged();
        CopyBothCommand.NotifyCanExecuteChanged();
        ExportCommand.NotifyCanExecuteChanged();
    }

    private bool CanRegenerate() => CanShare && Lines.Count > 0;

    private bool CanCopySummary() => CanShare && !string.IsNullOrWhiteSpace(Summary);

    private bool CanCopyTranscript() => CanShare && Lines.Count > 0;

    private bool CanCopyBoth() => CanCopySummary() || CanCopyTranscript();

    [RelayCommand(CanExecute = nameof(CanCopySummary))]
    private Task CopySummaryAsync() => CopyAsync(ExportParts.Summary);

    [RelayCommand(CanExecute = nameof(CanCopyTranscript))]
    private Task CopyTranscriptAsync() => CopyAsync(ExportParts.Transcript);

    [RelayCommand(CanExecute = nameof(CanCopyBoth))]
    private Task CopyBothAsync() => CopyAsync(ExportParts.Both);

    private async Task CopyAsync(ExportParts parts)
    {
        var markdown = ToMarkdown(parts);
        _clipboard.SetTextAndHtml(markdown, MeetingExport.ToHtml(markdown));
        IsCopied = true;
        await Task.Delay(CopiedDuration, _time);
        IsCopied = false;
    }

    [RelayCommand(CanExecute = nameof(CanShare))]
    private async Task ExportAsync()
    {
        ExportError = null;
        if (_meetings.Get(_id) is not { } meeting
            || await _fileSave.PickMarkdownFileAsync(FileNames.MarkdownExport(Title, MeetingGrouping.Local(meeting, _time))) is not { } path)
        {
            return;
        }

        try
        {
            await File.WriteAllTextAsync(path, ToMarkdown(ExportParts.Both), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ExportError = _strings.Format("Export_Failed", path);
        }
    }

    private string ToMarkdown(ExportParts parts) => MeetingExport.ToMarkdown(parts, Title, DateText, Summary, Lines);

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (!await _dialogs.ConfirmDeleteMeetingAsync(Title))
        {
            return;
        }

        DiscardEdits();
        await _queue.CancelAsync(_id);
        _meetings.Delete(_id);
        await DeleteFolderAsync(new MeetingAudio(_profileFolder, _id).Folder);
        _list.ShowAfterRemoval(_id);
        _search.Refresh();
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
        TitleHighlights = Ranges(Title);
        DateText = _strings.Format("Meeting_Date", start, start.AddMilliseconds(meeting.DurationMs));
        if (meeting.Status == MeetingStatus.Done)
        {
            Processing = null;
            Summary = meeting.Summary ?? string.Empty;
            var speakers = _speakers.GetByMeeting(_id);
            var persons = _persons.GetAll();
            Lines = [.. segments.Where(segment => !string.IsNullOrEmpty(segment.Text)).Select(segment => Line(segment, speakers, persons))];
            Audio.Refresh(meeting, _settings.AudioRetentionDays, Lines);
        }
        else
        {
            Lines = [];
            Processing = ProcessingViewModel.Create(meeting, segments, _profileFolder, _settings.AudioRetentionDays, _strings, _time);
        }
    }

    /// <summary>The picker for the speaker of the section; the lines are reloaded when it assigns.</summary>
    public SpeakerPickerViewModel OpenSpeakerPicker(long segmentId)
    {
        var picker = new SpeakerPickerViewModel(_id, segmentId, _segments, _speakers, _persons, _participants, _strings);
        picker.Assigned += (_, _) => Load();
        return picker;
    }

    /// <summary>Takes the suggested name of the speaker of the section as the person, as choosing it in the picker would.</summary>
    public void ConfirmSpeaker(long segmentId) => OpenSpeakerPicker(segmentId).AssignCommand.Execute(null);

    private TranscriptLine Line(Segment segment, IReadOnlyList<MeetingSpeaker> speakers, IReadOnlyList<Person> persons)
    {
        var line = TranscriptLine.Of(segment, _strings, speakers, persons);
        line.Highlights = Ranges(line.Text);
        return line;
    }

    private IReadOnlyList<TextRange> Ranges(string text) => _search.ActiveQuery is { } query ? SearchHighlighter.FindRanges(text, query) : [];

    private void OnSearchChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SearchViewModel.ActiveQuery))
        {
            return;
        }

        TitleHighlights = Ranges(Title);
        foreach (var line in Lines)
        {
            line.Highlights = Ranges(line.Text);
        }
    }
}
