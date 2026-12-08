using NAudio.Wave;

namespace MeetingAssist.TestSupport;

/// <summary>Creates and measures test WAVs (16 kHz, mono, 16 bit).</summary>
public static class TestAudio
{
    public const int SampleRate = 16000;

    /// <summary>PCM for one part; frequency 0 is silence.</summary>
    public static byte[] Pcm(double frequency, double seconds, double amplitude = 0.5)
    {
        var count = (int)Math.Round(seconds * SampleRate);
        var bytes = new byte[count * 2];
        for (var i = 0; i < count; i++)
        {
            var sample = (short)(Math.Sin(2 * Math.PI * frequency * i / SampleRate) * amplitude * short.MaxValue);
            BitConverter.TryWriteBytes(bytes.AsSpan(i * 2), sample);
        }

        return bytes;
    }

    /// <summary>Writes the parts one after another; frequency 0 is silence.</summary>
    public static void WriteWav(string path, params (double Frequency, double Seconds)[] parts)
    {
        using var writer = new WaveFileWriter(path, new WaveFormat(SampleRate, 16, 1));
        foreach (var (frequency, seconds) in parts)
        {
            var pcm = Pcm(frequency, seconds);
            writer.Write(pcm, 0, pcm.Length);
        }
    }

    /// <summary>Writes white noise with the given peak (0–1); the fixed seed keeps the file the same in every run.</summary>
    public static void WriteNoiseWav(string path, double seconds, double peak)
    {
        var random = new Random(1);
        using var writer = new WaveFileWriter(path, new WaveFormat(SampleRate, 16, 1));
        for (var i = 0; i < (int)Math.Round(seconds * SampleRate); i++)
        {
            writer.WriteSample((float)(((random.NextDouble() * 2) - 1) * peak));
        }
    }

    public static WaveFormat Format(string path)
    {
        using var reader = new WaveFileReader(path);
        return reader.WaveFormat;
    }

    public static TimeSpan Duration(string path)
    {
        using var reader = new WaveFileReader(path);
        return reader.TotalTime;
    }

    /// <summary>Highest absolute sample (0–1) between the two points in seconds.</summary>
    public static double Peak(string path, double fromSeconds = 0, double toSeconds = double.MaxValue)
    {
        var samples = Samples(path, out var rate);
        var from = (int)Math.Clamp(fromSeconds * rate, 0, samples.Length);
        var to = (int)Math.Clamp(toSeconds * rate, from, samples.Length);
        var peak = 0.0;
        for (var i = from; i < to; i++)
        {
            peak = Math.Max(peak, Math.Abs(samples[i]));
        }

        return peak;
    }

    /// <summary>Amplitude (0–1) of the given frequency over the whole file (Goertzel).</summary>
    public static double ToneAmplitude(string path, double frequency)
    {
        var samples = Samples(path, out var rate);
        var coefficient = 2 * Math.Cos(2 * Math.PI * frequency / rate);
        double previous = 0, beforePrevious = 0;
        foreach (var sample in samples)
        {
            var current = sample + (coefficient * previous) - beforePrevious;
            beforePrevious = previous;
            previous = current;
        }

        var power = (previous * previous) + (beforePrevious * beforePrevious) - (coefficient * previous * beforePrevious);
        return samples.Length == 0 ? 0 : 2 * Math.Sqrt(Math.Max(power, 0)) / samples.Length;
    }

    private static float[] Samples(string path, out int rate)
    {
        using var reader = new WaveFileReader(path);
        rate = reader.WaveFormat.SampleRate;
        var provider = reader.ToSampleProvider();
        var samples = new List<float>();
        var buffer = new float[rate];
        int read;
        while ((read = provider.Read(buffer)) > 0)
        {
            samples.AddRange(buffer.AsSpan(0, read));
        }

        return [.. samples];
    }
}
