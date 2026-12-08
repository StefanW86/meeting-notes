using System.Buffers.Binary;

namespace MeetingAssist.Core.Recording;

/// <summary>
/// Writes 16 kHz mono 16-bit PCM so that the position in the file follows the clock since construction:
/// gaps are filled with silence, data running ahead of the clock by more than a tolerance is dropped.
/// </summary>
public sealed class TimelineWavWriter : IDisposable
{
    public const int SampleRate = 16000;
    private const int BytesPerSecond = SampleRate * 2;
    private const int HeaderSize = 44;

    // Packets arrive with some jitter; only larger gaps are real ones.
    private static readonly TimeSpan GapTolerance = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan OverhangTolerance = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan FlushInterval = TimeSpan.FromSeconds(1);
    private static readonly byte[] Silence = new byte[BytesPerSecond];

    private readonly FileStream stream;
    private readonly TimeProvider time;
    private readonly long start;
    private long lastFlush;

    public TimelineWavWriter(string path, TimeProvider time)
    {
        this.time = time;
        stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        stream.Write(Header());
        start = lastFlush = time.GetTimestamp();
    }

    private long DataLength => stream.Length - HeaderSize;

    /// <param name="capturedAt">Start of the packet as a <see cref="TimeProvider.GetTimestamp"/> value; null if unknown, then the packet is taken to have just ended.</param>
    public void Write(ReadOnlySpan<byte> pcm, long? capturedAt = null)
    {
        var now = time.GetElapsedTime(start);
        var dataStart = capturedAt is { } at
            ? time.GetElapsedTime(start, at)
            : now - TimeSpan.FromSeconds((double)pcm.Length / BytesPerSecond);
        if (ByteOffset(dataStart) - DataLength > ByteOffset(GapTolerance))
        {
            WriteSilenceTo(dataStart);
        }

        // A device clock faster than ours must not shift the track.
        var room = Math.Max(ByteOffset(now + OverhangTolerance) - DataLength, 0);
        stream.Write(pcm[..(int)Math.Min(pcm.Length, room)]);
        FlushWhenDue();
    }

    /// <summary>Fills the track with silence up to the current time.</summary>
    public void FillSilence()
    {
        WriteSilenceTo(time.GetElapsedTime(start));
        FlushWhenDue();
    }

    public void Dispose()
    {
        Flush();
        stream.Dispose();
    }

    private static long ByteOffset(TimeSpan position) => (long)(position.TotalSeconds * SampleRate) * 2;

    private void WriteSilenceTo(TimeSpan position)
    {
        for (var missing = ByteOffset(position) - DataLength; missing > 0; missing -= Silence.Length)
        {
            stream.Write(Silence, 0, (int)Math.Min(missing, Silence.Length));
        }
    }

    private void FlushWhenDue()
    {
        if (time.GetElapsedTime(lastFlush) >= FlushInterval)
        {
            Flush();
        }
    }

    private void Flush()
    {
        var end = stream.Position;
        stream.Position = 0;
        stream.Write(Header());
        stream.Position = end;
        stream.Flush();
        lastFlush = time.GetTimestamp();
    }

    private byte[] Header()
    {
        var header = new byte[HeaderSize];
        var data = (uint)Math.Max(DataLength, 0);
        "RIFF"u8.CopyTo(header);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(4), data + HeaderSize - 8);
        "WAVEfmt "u8.CopyTo(header.AsSpan(8));
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(16), 16);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(20), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(22), 1);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(24), SampleRate);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(28), BytesPerSecond);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(32), 2);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(34), 16);
        "data"u8.CopyTo(header.AsSpan(36));
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(40), data);
        return header;
    }
}
