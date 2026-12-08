namespace MeetingAssist.Platform.Audio;

/// <param name="capturedAt">Start of the packet as a <see cref="TimeProvider.GetTimestamp"/> value; null if unknown.</param>
internal delegate void PcmHandler(ReadOnlySpan<byte> pcm, long? capturedAt);

/// <summary>Delivers 16 kHz mono 16-bit PCM until disposed.</summary>
internal interface IAudioSource : IDisposable
{
    /// <param name="onFailed">The source stopped delivering on its own.</param>
    void Start(PcmHandler onData, Action onFailed);
}
