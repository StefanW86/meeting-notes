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
            using (var me = new WaveFileReader(mePath))
            using (var others = new WaveFileReader(othersPath))
            using (var output = File.Create(partial))
            {
                // Multiplexing pads the shorter track with silence.
                var stereo = new MultiplexingSampleProvider([Resample(me), Resample(others)], 2);
                MediaFoundationEncoder.EncodeToAac(stereo.ToWaveProvider16(), output, BitRate);
            }

            File.Move(partial, outputPath, overwrite: true);
        }
        finally
        {
            File.Delete(partial);
        }
    }

    private static WdlResamplingSampleProvider Resample(WaveFileReader reader) => new(reader.ToSampleProvider(), SampleRate);
}
