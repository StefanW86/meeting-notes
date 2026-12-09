using MeetingAssist.Core.Segmentation;

namespace MeetingAssist.Core.Processing;

/// <summary>Cuts a range out of a recording WAV (PCM 16 kHz, mono, 16 bit).</summary>
public static class WavSlicer
{
    private const int BytesPerMs = PcmWav.SampleRate * 2 / 1000;

    /// <returns>A WAV of the range, clipped to the recording, positioned at its start.</returns>
    public static MemoryStream Slice(string path, long startMs, long endMs)
    {
        using var input = File.OpenRead(path);
        var dataLength = PcmWav.SeekData(input);
        var from = Math.Min(startMs * BytesPerMs, dataLength);
        var length = (int)(Math.Clamp(endMs * BytesPerMs, from, dataLength) - from);
        input.Position += from;

        var output = new MemoryStream(44 + length);
        using (var writer = new BinaryWriter(output, System.Text.Encoding.ASCII, leaveOpen: true))
        {
            writer.Write("RIFF"u8);
            writer.Write(36 + length);
            writer.Write("WAVEfmt "u8);
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(PcmWav.SampleRate);
            writer.Write(PcmWav.SampleRate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write("data"u8);
            writer.Write(length);
        }

        var buffer = new byte[length];
        input.ReadExactly(buffer);
        output.Write(buffer);
        output.Position = 0;
        return output;
    }
}
