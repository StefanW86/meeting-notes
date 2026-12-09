using MeetingAssist.Core.Processing;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace MeetingAssist.Platform.Audio;

/// <summary>AAC in MP4 via the Media Foundation encoder that ships with Windows.</summary>
public sealed class AacAudioCompressor : IAudioCompressor
{
    private const int SampleRate = 48_000;

    // The smallest bit rate the Windows AAC encoder offers.
    private const int BitRate = 96_000;

    public void Compress(string mePath, string othersPath, string outputPath)
    {
        var partial = outputPath + ".partial";
        try
        {
            using (var me = Open(mePath))
            using (var others = Open(othersPath))
            using (var output = File.Create(partial))
            {
                var length = TimeSpan.FromTicks(Math.Max(me?.TotalTime.Ticks ?? 0, others?.TotalTime.Ticks ?? 0));
                // Multiplexing pads the shorter track with silence.
                var stereo = new MultiplexingSampleProvider([Resample(me, length), Resample(others, length)], 2);
                MediaFoundationEncoder.EncodeToAac(stereo.ToWaveProvider16(), output, BitRate);
            }

            File.Move(partial, outputPath, overwrite: true);
        }
        finally
        {
            File.Delete(partial);
        }
    }

    /// <summary>A track that is missing or unreadable (a crashed recording) counts as silence.</summary>
    private static WaveFileReader? Open(string path)
    {
        try
        {
            return new WaveFileReader(path);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException or InvalidDataException or FormatException or EndOfStreamException)
        {
            return null;
        }
    }

    private static ISampleProvider Resample(WaveFileReader? reader, TimeSpan silenceLength) => reader is null
        ? new SilenceProvider(new WaveFormat(SampleRate, 1)).ToSampleProvider().Take(silenceLength)
        : new WdlResamplingSampleProvider(reader.ToSampleProvider(), SampleRate);
}
