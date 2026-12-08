using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Data;
using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.Recording;

/// <summary>The recording view: title, consent notice, levels and warnings of the running recording.</summary>
public sealed partial class RecordingViewModel : ObservableObject
{
    private static readonly TimeSpan CopiedDuration = TimeSpan.FromSeconds(2);

    private readonly RecordingService _service;
    private readonly ISettingsStore _settings;
    private readonly IClipboard _clipboard;
    private readonly IDispatcher _dispatcher;
    private readonly TimeProvider _time;

    [ObservableProperty]
    public partial string Title { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool TitleFromTeams { get; private set; }

    [ObservableProperty]
    public partial string StartedTime { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsEditingTitle { get; private set; }

    [ObservableProperty]
    public partial string TitleEdit { get; set; } = string.Empty;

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

    public RecordingViewModel(RecordingService service, ISettingsStore settings, IClipboard clipboard, IDispatcher dispatcher, TimeProvider time)
    {
        _service = service;
        _settings = settings;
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
        });
        service.TrackFailed += (_, track) => dispatcher.Post(() =>
        {
            MeTrackFailed |= track == Track.Me;
            OthersTrackFailed |= track == Track.Others;
        });
    }

    [RelayCommand]
    private void BeginEditTitle()
    {
        TitleEdit = Title;
        IsEditingTitle = true;
    }

    [RelayCommand]
    private void CommitTitle()
    {
        if (!_service.SetTitle(TitleEdit))
        {
            return;
        }

        Title = TitleEdit.Trim();
        TitleFromTeams = false;
        IsEditingTitle = false;
    }

    [RelayCommand]
    private void CancelEditTitle() => IsEditingTitle = false;

    [RelayCommand]
    private async Task CopyConsentAsync()
    {
        _clipboard.SetText(ConsentText);
        IsCopied = true;
        await Task.Delay(CopiedDuration, _time);
        IsCopied = false;
    }

    private void Load()
    {
        var info = _service.Current!;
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
    }
}
