namespace MeetingNotes.Platform.Audio;

/// <summary>Delivers nothing, so its track is filled with silence: the microphone is switched off.</summary>
internal sealed class SilentAudioSource : IAudioSource
{
    public void Start(PcmHandler onData, Action onFailed)
    {
    }

    public void Dispose()
    {
    }
}
