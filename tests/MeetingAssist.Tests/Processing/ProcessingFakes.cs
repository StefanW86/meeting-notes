using MeetingAssist.Core.Processing;
using MeetingAssist.Core.Segmentation;

namespace MeetingAssist.Tests.Processing;

/// <summary>Returns the ranges given per audio folder.</summary>
internal sealed class FakeSegmenter : ISegmenter
{
    public Dictionary<string, SegmentRange[]> Ranges { get; } = [];

    public IReadOnlyList<SegmentRange> Segment(string mePath, string othersPath) =>
        Ranges.TryGetValue(Path.GetDirectoryName(mePath)!, out var ranges) ? ranges : [];
}

/// <summary>Writes a placeholder file; throws as often as <see cref="FailuresLeft"/> says.</summary>
internal sealed class FakeCompressor : IAudioCompressor
{
    private int _calls;

    public int Calls => _calls;

    public int FailuresLeft { get; set; }

    public void Compress(string mePath, string othersPath, string outputPath)
    {
        Interlocked.Increment(ref _calls);
        if (FailuresLeft > 0)
        {
            FailuresLeft--;
            throw new IOException("Encoder failed.");
        }

        File.WriteAllBytes(outputPath, [1, 2, 3]);
    }
}
