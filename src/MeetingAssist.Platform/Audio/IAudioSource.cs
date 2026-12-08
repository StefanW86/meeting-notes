namespace MeetingAssist.Platform.Audio;

internal delegate void PcmHandler(ReadOnlySpan<byte> pcm);

/// <summary>Delivers 16 kHz mono 16-bit PCM until disposed.</summary>
internal interface IAudioSource : IDisposable
{
    /// <param name="onFailed">The source stopped delivering on its own.</param>
    void Start(PcmHandler onData, Action onFailed);
}
