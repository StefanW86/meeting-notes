using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Meetings;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.Recording;

namespace MeetingAssist.Core.Audio;

/// <summary>The playback bar under the transcript and the marking of the sections that go with it.</summary>
public sealed partial class AudioBarViewModel : ObservableObject, IDisposable
{
    private readonly IAudioPlayer _player;
    private readonly RecordingService _recording;
    private readonly IDispatcher _dispatcher;
    private readonly IStrings _strings;
    private readonly TimeProvider _time;
    private readonly string _profileFolder;
    private IReadOnlyList<TranscriptLine> _lines = [];
    private string? _opened;
    private long? _selectedId;

    public AudioBarViewModel(IAudioPlayer player, IDispatcher dispatcher, IStrings strings, TimeProvider time, string profileFolder, RecordingService recording)
    {
        _player = player;
        _recording = recording;
        _strings = strings;
        _time = time;
        _profileFolder = profileFolder;
        _dispatcher = dispatcher;
        _player.Changed += OnPlayerChanged;
        _recording.RecordingStarted += OnRecordingStarted;
    }

    /// <summary>False when the audio is deleted or missing; then only <see cref="DeleteInfo"/> shows.</summary>
    [ObservableProperty]
    public partial bool IsAvailable { get; private set; }

    [ObservableProperty]
    public partial string DeleteInfo { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string PlayPauseLabel { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsPlaying { get; private set; }

    [ObservableProperty]
    public partial string PositionText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial double PositionMs { get; private set; }

    [ObservableProperty]
    public partial double DurationMs { get; private set; }

    public void Dispose()
    {
        _player.Changed -= OnPlayerChanged;
        _recording.RecordingStarted -= OnRecordingStarted;
        _player.Pause();
        _player.Close();
    }

    public void Refresh(Meeting meeting, int retentionDays, IReadOnlyList<TranscriptLine> lines)
    {
        _lines = lines;
        var audio = new MeetingAudio(_profileFolder, meeting.Id);
        if (meeting.AudioDeletedAt is { } deletedAt)
        {
            Unavailable(_strings.Format("Audio_Deleted", TimeZoneInfo.ConvertTime(deletedAt, _time.LocalTimeZone)));
        }
        else if (!File.Exists(audio.Compressed))
        {
            Unavailable(_strings.Get("Audio_Missing"));
        }
        else
        {
            IsAvailable = true;
            DeleteInfo = _strings.Format("Audio_DeleteOn", TimeZoneInfo.ConvertTime(AudioRetention.DeleteOn(meeting, retentionDays)!.Value, _time.LocalTimeZone));
            if (_opened != audio.Compressed)
            {
                _opened = audio.Compressed;
                _player.Open(audio.Compressed);
            }
        }

        Update();
    }

    public void Select(long segmentId)
    {
        _selectedId = IsAvailable ? segmentId : null;
        Mark();
    }

    public void PlaySegment(long segmentId)
    {
        Select(segmentId);
        if (_selectedId is { } id && _lines.FirstOrDefault(line => line.Id == id) is { } line)
        {
            _player.Seek(TimeSpan.FromMilliseconds(line.StartMs));
            _player.Play();
        }
    }

    /// <summary>The slider moved; ignored when it only follows the player.</summary>
    public void SeekTo(double positionMs)
    {
        if ((long)positionMs != (long)PositionMs)
        {
            _player.Seek(TimeSpan.FromMilliseconds(positionMs));
        }
    }

    [RelayCommand]
    private void PlayPause()
    {
        if (_player.IsPlaying)
        {
            _player.Pause();
        }
        else
        {
            if (_player.Position >= _player.Duration)
            {
                _player.Seek(TimeSpan.Zero);
            }

            _player.Play();
        }
    }

    private void Unavailable(string info)
    {
        IsAvailable = false;
        DeleteInfo = info;
        _selectedId = null;
        if (_opened is not null)
        {
            _opened = null;
            _player.Close();
        }
    }

    private void OnRecordingStarted(object? sender, EventArgs e) => _player.Pause();

    private void OnPlayerChanged(object? sender, EventArgs e) => _dispatcher.Post(Update);

    private void Update()
    {
        var position = IsAvailable ? _player.Position : TimeSpan.Zero;
        var duration = IsAvailable ? _player.Duration : TimeSpan.Zero;
        IsPlaying = IsAvailable && _player.IsPlaying;
        PlayPauseLabel = _strings.Get(IsPlaying ? "Audio_Pause" : "Audio_Play");
        DurationMs = (long)duration.TotalMilliseconds;
        PositionMs = (long)position.TotalMilliseconds;
        PositionText = $"{DurationFormat.Clock(position)} / {DurationFormat.Clock(duration)}";
        Mark();
    }

    private void Mark()
    {
        var active = IsPlaying ? _lines.LastOrDefault(line => line.StartMs <= PositionMs && PositionMs < line.EndMs)?.Id : null;
        foreach (var line in _lines)
        {
            line.IsSelected = line.Id == _selectedId;
            line.IsActive = line.Id == active;
        }
    }
}
