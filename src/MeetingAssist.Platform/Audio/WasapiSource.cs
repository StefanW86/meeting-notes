using System.Diagnostics;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace MeetingAssist.Platform.Audio;

/// <param name="device">The capture endpoint, disposed with the source; null for process loopback.</param>
internal sealed class WasapiSource(WasapiRecorder recorder, MMDevice? device) : IAudioSource
{
    public static readonly WaveFormat Format = new(16000, 16, 1);

    public void Start(PcmHandler onData, Action onFailed)
    {
        recorder.DataAvailable += (buffer, flags, _, qpcPosition) =>
            onData(
                flags.HasFlag(AudioClientBufferFlags.Silent) ? new byte[buffer.Length] : buffer,
                flags.HasFlag(AudioClientBufferFlags.TimestampError) ? null : ToTimestamp(qpcPosition));
        recorder.RecordingStopped += (_, e) =>
        {
            if (e.Exception is not null)
            {
                onFailed();
            }
        };
        recorder.StartRecording();
    }

    // WASAPI reports QPC in 100 ns units; TimeProvider.System counts Stopwatch ticks, which are QPC ticks.
    private static long ToTimestamp(long qpcPosition) =>
        (long)(qpcPosition * (decimal)Stopwatch.Frequency / 10_000_000m);

    public void Dispose()
    {
        recorder.Dispose();
        device?.Dispose();
    }
}
