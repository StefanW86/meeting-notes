using MeetingNotes.Core.Model;

namespace MeetingNotes.Core.Segmentation;

/// <summary>Splits the tracks at speech pauses into segments to transcribe.</summary>
public sealed class Segmenter(ISpeechDetector detector) : ISegmenter
{
    private const long MinSpeechMs = 250;
    private const long JoinPauseMs = 1000;
    private const long PaddingMs = 200;
    private const long MaxSegmentMs = 120_000;

    public IReadOnlyList<SegmentRange> Segment(string mePath, long meFromMs, string othersPath, long othersFromMs, bool final)
    {
        var (me, meLengthMs) = Read(mePath);
        var (others, othersLengthMs) = Read(othersPath);
        return FromSpeech(new(me, 0, meLengthMs), new(others, 0, othersLengthMs), final);
    }

    /// <summary>Applies the segment rules to the speech of each track and orders the segments by start, <see cref="Track.Me"/> first.</summary>
    public static IReadOnlyList<SegmentRange> FromSpeech(TrackSpeech me, TrackSpeech others, bool final) =>
    [
        .. TrackSegments(Track.Me, me.Speech, me.LengthMs)
            .Concat(TrackSegments(Track.Others, others.Speech, others.LengthMs))
            .OrderBy(segment => segment.StartMs)
            .ThenBy(segment => segment.Track),
    ];

    /// <summary>A track that is missing or unreadable (a crashed recording) counts as silence.</summary>
    private (IReadOnlyList<SpeechRange> Speech, long LengthMs) Read(string path)
    {
        try
        {
            return (detector.Detect(path, 0), PcmWav.LengthMs(path));
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException or InvalidDataException or EndOfStreamException)
        {
            return ([], 0);
        }
    }

    private static IEnumerable<SegmentRange> TrackSegments(Track track, IReadOnlyList<SpeechRange> speech, long lengthMs)
    {
        var groups = new List<List<SpeechRange>>();
        foreach (var range in speech.Where(range => range.EndMs - range.StartMs >= MinSpeechMs))
        {
            if (groups.Count > 0 && range.StartMs - groups[^1][^1].EndMs < JoinPauseMs)
            {
                groups[^1].Add(range);
            }
            else
            {
                groups.Add([range]);
            }
        }

        // Joined groups are at least a second apart, so the padding never reaches the neighbour.
        return groups.SelectMany(group => Split(
            track,
            Math.Max(0, group[0].StartMs - PaddingMs),
            Math.Min(lengthMs, group[^1].EndMs + PaddingMs),
            group));
    }

    private static IEnumerable<SegmentRange> Split(Track track, long startMs, long endMs, List<SpeechRange> speech)
    {
        if (endMs - startMs <= MaxSegmentMs)
        {
            return [new SegmentRange(track, startMs, endMs)];
        }

        if (speech.Count < 2)
        {
            return Split(track, startMs, startMs + MaxSegmentMs, speech).Concat(Split(track, startMs + MaxSegmentMs, endMs, speech));
        }

        var cut = Enumerable.Range(1, speech.Count - 1).MaxBy(i => speech[i].StartMs - speech[i - 1].EndMs);
        var cutMs = (speech[cut - 1].EndMs + speech[cut].StartMs) / 2;
        return Split(track, startMs, cutMs, speech[..cut]).Concat(Split(track, cutMs, endMs, speech[cut..]));
    }
}
