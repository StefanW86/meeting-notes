using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace MeetingAssist.Platform.Audio;

/// <param name="device">The capture endpoint, disposed with the source; null for process loopback.</param>
internal sealed class WasapiSource(WasapiRecorder recorder, MMDevice? device) : IAudioSource
{
    public static readonly WaveFormat Format = new(16000, 16, 1);

    public void Start(PcmHandler onData, Action onFailed)
    {
        recorder.DataAvailable += (buffer, flags, _, _) =>
            onData(flags.HasFlag(AudioClientBufferFlags.Silent) ? new byte[buffer.Length] : buffer);
        recorder.RecordingStopped += (_, e) =>
        {
            if (e.Exception is not null)
            {
                onFailed();
            }
        };
        recorder.StartRecording();
    }

    public void Dispose()
    {
        recorder.Dispose();
        device?.Dispose();
    }
}
