using System.Diagnostics;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace MeetingNotes.Platform.Audio;

/// <param name="device">The endpoint, disposed with the source.</param>
/// <param name="fallback">Builds the recorder to use when the first one cannot start.</param>
internal sealed class WasapiSource(WasapiRecorder recorder, MMDevice device, Func<WasapiRecorder>? fallback = null) : IAudioSource
{
    public static readonly WaveFormat Format = new(16000, 16, 1);

    private WasapiRecorder recorder = recorder;

    public string DeviceId => device.ID;

    /// <summary>The playback device whose sound Windows removes from this microphone, where the microphone supports it.</summary>
    public string? EchoReferenceId { get; init; }

    public void Start(PcmHandler onData, Action onFailed)
    {
        try
        {
            StartRecorder(onData, onFailed);
        }
        catch (Exception) when (fallback is not null)
        {
            recorder.Dispose();
            recorder = fallback();
            StartRecorder(onData, onFailed);
            return;
        }

        if (EchoReferenceId is not null)
        {
            try
            {
                recorder.AcousticEchoCancellationControl?.SetReferenceEndpoint(EchoReferenceId);
            }
            catch (CoreAudioException)
            {
                // Windows keeps its own choice of reference.
            }
        }
    }

    private void StartRecorder(PcmHandler onData, Action onFailed)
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
        device.Dispose();
    }
}
