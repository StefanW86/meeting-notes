using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.Processing;
using MeetingNotes.Core.Segmentation;

namespace MeetingNotes.Tests.Processing;

/// <summary>Returns the ranges given per audio folder that start at or after the start point of their track.</summary>
internal sealed class FakeSegmenter : ISegmenter
{
    public Dictionary<string, SegmentRange[]> Ranges { get; } = [];

    /// <summary>The next calls throw an <see cref="IOException"/> as often as this says.</summary>
    public int FailuresLeft { get; set; }

    public IReadOnlyList<SegmentRange> Segment(string mePath, long meFromMs, string othersPath, long othersFromMs, bool final)
    {
        if (FailuresLeft > 0)
        {
            FailuresLeft--;
            throw new IOException("cannot read the growing file");
        }

        return Ranges.TryGetValue(Path.GetDirectoryName(mePath)!, out var ranges)
            ? [.. ranges.Where(range => range.StartMs >= (range.Track == Track.Me ? meFromMs : othersFromMs))]
            : [];
    }
}

/// <summary>Writes a placeholder file; throws as often as <see cref="FailuresLeft"/> says.</summary>
internal sealed class FakeCompressor : IAudioCompressor
{
    private int _calls;

    public int Calls => _calls;

    public int FailuresLeft { get; set; }

    /// <summary>Runs inside <see cref="Compress"/> before the file is written.</summary>
    public Action? OnCompress { get; set; }

    public void Compress(string mePath, string othersPath, string outputPath)
    {
        Interlocked.Increment(ref _calls);
        OnCompress?.Invoke();
        if (FailuresLeft > 0)
        {
            FailuresLeft--;
            throw new IOException("Encoder failed.");
        }

        File.WriteAllBytes(outputPath, [1, 2, 3]);
    }
}

/// <summary>The first read finds no key; while it runs the user saves one (the key is there from the second read on).</summary>
internal sealed class RacingKeyStore : IApiKeyStore
{
    private string? _key;
    private bool _raced;

    public event EventHandler? Changed;

    public string? Get()
    {
        if (_raced)
        {
            return _key;
        }

        _raced = true;
        _key = "sk-test";
        Changed?.Invoke(this, EventArgs.Empty);
        return null;
    }

    public void Set(string key) => _key = key;

    public void Clear() => _key = null;
}
