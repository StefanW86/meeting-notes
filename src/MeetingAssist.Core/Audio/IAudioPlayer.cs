namespace MeetingAssist.Core.Audio;

/// <summary>Plays one audio file. <see cref="Changed"/> may come from any thread.</summary>
public interface IAudioPlayer
{
    event EventHandler? Changed;

    /// <summary>The file that is open; null when none.</summary>
    string? Source { get; }

    TimeSpan Position { get; }

    TimeSpan Duration { get; }

    bool IsPlaying { get; }

    void Open(string path);

    void Play();

    void Pause();

    void Seek(TimeSpan position);

    /// <summary>Stops and releases the file, so it can be deleted.</summary>
    void Close();
}
