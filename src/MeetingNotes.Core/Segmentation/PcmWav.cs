using System.Buffers.Binary;
using System.Text;

namespace MeetingNotes.Core.Segmentation;

/// <summary>Reads WAV files in the recording format (PCM 16 kHz, mono, 16 bit).</summary>
internal static class PcmWav
{
    public const int SampleRate = 16000;

    /// <summary>Opens a WAV for reading while the recording may still write it.</summary>
    public static FileStream Open(string path) => new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

    public static long LengthMs(string path)
    {
        using var stream = Open(path);
        return SeekData(stream) / 2 * 1000 / SampleRate;
    }

    /// <summary>The samples (−1…1) from a start point on in windows of the given size; the last window is padded with silence.</summary>
    public static IEnumerable<float[]> ReadWindows(string path, long fromMs, int windowSamples)
    {
        using var stream = Open(path);
        var dataLength = SeekData(stream);
        var skip = Math.Min(dataLength, fromMs * SampleRate / 1000 * 2);
        stream.Position += skip;
        var bytes = new byte[windowSamples * 2];
        for (var remaining = dataLength - skip; remaining > 0;)
        {
            var count = (int)Math.Min(bytes.Length, remaining);
            stream.ReadExactly(bytes, 0, count);
            remaining -= count;
            var window = new float[windowSamples];
            for (var i = 0; i < count / 2; i++)
            {
                window[i] = BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(i * 2)) / 32768f;
            }

            yield return window;
        }
    }

    /// <summary>Moves the stream to the start of the samples and returns their length in bytes.</summary>
    /// <exception cref="InvalidDataException">The file is no WAV in the recording format.</exception>
    internal static long SeekData(Stream stream)
    {
        using var reader = new BinaryReader(stream, Encoding.ASCII, leaveOpen: true);
        if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "RIFF" || reader.ReadInt32() < 0 || Encoding.ASCII.GetString(reader.ReadBytes(4)) != "WAVE")
        {
            throw new InvalidDataException("Not a WAV file.");
        }

        var hasFormat = false;
        while (stream.Position + 8 <= stream.Length)
        {
            var id = Encoding.ASCII.GetString(reader.ReadBytes(4));
            var size = reader.ReadUInt32();
            var next = stream.Position + size + (size % 2);
            if (id == "fmt ")
            {
                var (tag, channels, rate) = (reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt32());
                reader.ReadBytes(6);
                if (tag != 1 || channels != 1 || rate != SampleRate || reader.ReadInt16() != 16)
                {
                    throw new InvalidDataException("WAV is not PCM 16 kHz, mono, 16 bit.");
                }

                hasFormat = true;
            }
            else if (id == "data" && hasFormat)
            {
                return Math.Min(size, stream.Length - stream.Position);
            }

            stream.Position = next;
        }

        throw new InvalidDataException("WAV has no format or data chunk.");
    }
}
