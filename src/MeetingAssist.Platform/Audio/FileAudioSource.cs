using MeetingAssist.Core.Recording;
using NAudio.Wave;

namespace MeetingAssist.Platform.Audio;

/// <summary>Plays a 16 kHz mono 16-bit WAV in real time; delivers nothing after its end.</summary>
internal sealed class FileAudioSource : IAudioSource
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(50);

    private readonly byte[] pcm;
    private readonly TimeProvider time = TimeProvider.System;
    private readonly Lock gate = new();
    private ITimer? timer;
    private int delivered;

    /// <exception cref="InvalidDataException">The file is not 16 kHz mono 16 bit.</exception>
    public FileAudioSource(string path)
    {
        using var reader = new WaveFileReader(path);
        var format = reader.WaveFormat;
        if (format.Encoding != WaveFormatEncoding.Pcm || format.SampleRate != TimelineWavWriter.SampleRate || format.Channels != 1 || format.BitsPerSample != 16)
        {
            throw new InvalidDataException($"{path} must be PCM 16 kHz, mono, 16 bit.");
        }

        pcm = new byte[reader.Length];
        reader.ReadExactly(pcm);
    }

    public void Start(PcmHandler onData, Action onFailed)
    {
        var start = time.GetTimestamp();
        timer = time.CreateTimer(_ => Deliver(onData, time.GetElapsedTime(start)), null, Interval, Interval);
    }

    public void Dispose() => timer?.Dispose();

    private void Deliver(PcmHandler onData, TimeSpan elapsed)
    {
        lock (gate)
        {
            var due = (int)Math.Min(pcm.Length, (long)(elapsed.TotalSeconds * TimelineWavWriter.SampleRate) * 2);
            if (due > delivered)
            {
                var length = due - delivered;
                onData(pcm.AsSpan(delivered, length), time.GetTimestamp() - (long)((double)length / (TimelineWavWriter.SampleRate * 2) * time.TimestampFrequency));
                delivered = due;
            }
        }
    }
}
