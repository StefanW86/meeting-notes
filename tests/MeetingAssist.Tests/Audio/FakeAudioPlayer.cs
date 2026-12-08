using MeetingAssist.Core.Audio;

namespace MeetingAssist.Tests.Audio;

internal sealed class FakeAudioPlayer : IAudioPlayer
{
    public event EventHandler? Changed;

    public List<string> Calls { get; } = [];

    public string? Source { get; private set; }

    public TimeSpan Position { get; set; }

    public TimeSpan Duration { get; set; } = TimeSpan.FromMinutes(52);

    public bool IsPlaying { get; set; }

    public void Open(string path)
    {
        Calls.Add($"Open {path}");
        Source = path;
    }

    public void Play()
    {
        Calls.Add("Play");
        IsPlaying = true;
    }

    public void Pause()
    {
        Calls.Add("Pause");
        IsPlaying = false;
    }

    public void Seek(TimeSpan position)
    {
        Calls.Add($"Seek {position}");
        Position = position;
    }

    public void Close()
    {
        Calls.Add("Close");
        Source = null;
        IsPlaying = false;
    }

    /// <summary>The player reports a new position or state.</summary>
    public void Raise() => Changed?.Invoke(this, EventArgs.Empty);
}
