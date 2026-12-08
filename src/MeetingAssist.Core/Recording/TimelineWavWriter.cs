#pragma warning disable CS9113 // Red-Stub
namespace MeetingAssist.Core.Recording;

public sealed class TimelineWavWriter(string path, TimeProvider time) : IDisposable
{
    public void Write(ReadOnlySpan<byte> pcm) => throw new NotImplementedException();

    public void FillSilence() => throw new NotImplementedException();

    public void Dispose()
    {
    }
}
