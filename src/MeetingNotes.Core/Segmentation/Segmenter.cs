using MeetingNotes.Core.Model;

namespace MeetingNotes.Core.Segmentation;

/// <summary>Splits the tracks at speech pauses into segments to transcribe.</summary>
public sealed class Segmenter(ISpeechDetector detector) : ISegmenter
{
    private const long MinSpeechMs = 250;
    private const long JoinPauseMs = 1000;
    private const long PaddingMs = 200;
    private const long MaxSegmentMs = 30_000;

    // Speech that does not yet count (under MinSpeechMs, plus the detector's lag) starts after the end of the file minus this.
    private const long UndecidedMs = JoinPauseMs + PaddingMs;

    // Per file: the start point of the last call and the point from which on the next call with that start point has to look,
    // because everything in between was silence. Only a shortcut: without it (restart) the next call looks from the start point.
    private readonly Dictionary<string, (long FromMs, long ResumeMs)> _checked = [];

    public IReadOnlyList<SegmentRange> Segment(string mePath, long meFromMs, string othersPath, long othersFromMs, bool final) =>
        FromSpeech(Read(mePath, meFromMs), Read(othersPath, othersFromMs), final);

    /// <summary>Applies the segment rules to the speech of each track from its start point on and orders the segments by start, <see cref="Track.Me"/> first.</summary>
    /// <param name="final">The tracks are complete. Otherwise only closed segments count: speech followed by a pause plus padding, or the front parts of speech longer than the maximum.</param>
    public static IReadOnlyList<SegmentRange> FromSpeech(TrackSpeech me, TrackSpeech others, bool final) =>
    [
        .. TrackSegments(Track.Me, me, final)
            .Concat(TrackSegments(Track.Others, others, final))
            .OrderBy(segment => segment.StartMs)
            .ThenBy(segment => segment.Track),
    ];

    /// <summary>A track that is missing or unreadable (a crashed recording) counts as silence.</summary>
    private TrackSpeech Read(string path, long fromMs)
    {
        try
        {
            // The length before the speech: in a growing file, speech still going on must not look finished.
            var lengthMs = PcmWav.LengthMs(path);
            var resumeMs = ResumePoint(path, fromMs, lengthMs);
            var speech = detector.Detect(path, resumeMs);
            if (!speech.Any(range => range.EndMs - range.StartMs >= MinSpeechMs))
            {
                lock (_checked)
                {
                    _checked[path] = (fromMs, Math.Max(resumeMs, lengthMs - UndecidedMs));
                }
            }

            return new(speech, resumeMs, lengthMs);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException or InvalidDataException or EndOfStreamException)
        {
            return new([], fromMs, 0);
        }
    }

    private long ResumePoint(string path, long fromMs, long lengthMs)
    {
        lock (_checked)
        {
            return _checked.TryGetValue(path, out var known) && known.FromMs == fromMs && known.ResumeMs <= lengthMs ? known.ResumeMs : fromMs;
        }
    }

    private static IEnumerable<SegmentRange> TrackSegments(Track track, TrackSpeech speech, bool final)
    {
        var groups = new List<List<SpeechRange>>();
        foreach (var range in speech.Speech.Where(range => range.EndMs - range.StartMs >= MinSpeechMs))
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

        // Joined groups are at least a second apart, so the padding never reaches the neighbour;
        // the start point ends the previous segment, so the padding never reaches back into it.
        return groups.SelectMany(group =>
        {
            var parts = Split(
                track,
                Math.Max(speech.FromMs, group[0].StartMs - PaddingMs),
                Math.Min(speech.LengthMs, group[^1].EndMs + PaddingMs),
                group).ToList();
            var closed = final || speech.LengthMs - group[^1].EndMs >= JoinPauseMs + PaddingMs;
            return closed ? parts : parts[..^1];
        });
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
