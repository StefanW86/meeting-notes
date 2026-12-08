using System.Buffers.Binary;

namespace MeetingAssist.Core.Recording;

/// <summary>Restores a WAV file whose writer ended before updating the header.</summary>
public static class WavRepair
{
    /// <summary>Sets the RIFF and data lengths from the file size; the data chunk is taken to run to the end of the file.</summary>
    /// <exception cref="InvalidDataException">The file has no RIFF header or no data chunk.</exception>
    public static void Repair(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite);
        Span<byte> chunk = stackalloc byte[8];
        stream.ReadExactly(chunk[..4]);
        if (!chunk[..4].SequenceEqual("RIFF"u8))
        {
            throw new InvalidDataException($"{path} is not a WAV file.");
        }

        WriteLength(stream, 4, stream.Length - 8);
        for (long position = 12; position + 8 <= stream.Length;)
        {
            stream.Position = position;
            stream.ReadExactly(chunk);
            if (chunk[..4].SequenceEqual("data"u8))
            {
                WriteLength(stream, position + 4, stream.Length - position - 8);
                return;
            }

            var size = BinaryPrimitives.ReadUInt32LittleEndian(chunk[4..]);
            position += 8 + size + (size % 2);
        }

        throw new InvalidDataException($"{path} has no data chunk.");
    }

    private static void WriteLength(FileStream stream, long offset, long length)
    {
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, (uint)length);
        stream.Position = offset;
        stream.Write(bytes);
    }
}
