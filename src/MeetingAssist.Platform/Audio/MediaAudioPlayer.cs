using MeetingAssist.Core.Audio;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace MeetingAssist.Platform.Audio;

/// <summary>Plays a file with the Windows media player. Events come from a background thread.</summary>
public sealed class MediaAudioPlayer : IAudioPlayer, IDisposable
{
    private readonly MediaPlayer _player = new() { AutoPlay = false };

    public MediaAudioPlayer()
    {
        _player.MediaOpened += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
        _player.PlaybackSession.PlaybackStateChanged += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
        _player.PlaybackSession.PositionChanged += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? Changed;

    public string? Source { get; private set; }

    public TimeSpan Position => _player.PlaybackSession.Position;

    public TimeSpan Duration => _player.PlaybackSession.NaturalDuration;

    public bool IsPlaying => _player.PlaybackSession.PlaybackState == MediaPlaybackState.Playing;

    public void Open(string path)
    {
        Source = path;
        _player.Source = MediaSource.CreateFromUri(new Uri(path));
    }

    public void Play() => _player.Play();

    public void Pause() => _player.Pause();

    public void Seek(TimeSpan position) => _player.PlaybackSession.Position = position;

    public void Close()
    {
        Source = null;
        _player.Source = null;
    }

    public void Dispose() => _player.Dispose();
}
