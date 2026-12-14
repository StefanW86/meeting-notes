using MeetingNotes.Core.Model;
using MeetingNotes.Core.Segmentation;

namespace MeetingNotes.Tests.Segmentation;

[TestClass]
public sealed class SegmenterTests
{
    private const long TenSeconds = 10_000;
    private static readonly TrackSpeech Silence = new([], 0, TenSeconds);

    [TestMethod]
    public void RangesWithShortPauseBecomeOneSegmentWithPadding()
    {
        var segments = Final([new(1000, 3000), new(3500, 5000)], TenSeconds, [], TenSeconds);

        CollectionAssert.AreEqual(new[] { new SegmentRange(Track.Me, 800, 5200) }, segments.ToArray());
    }

    [TestMethod]
    public void RangesWithLongPauseBecomeTwoSegments()
    {
        var segments = Final([new(1000, 3000), new(4500, 6000)], TenSeconds, [], TenSeconds);

        CollectionAssert.AreEqual(
            new[] { new SegmentRange(Track.Me, 800, 3200), new SegmentRange(Track.Me, 4300, 6200) },
            segments.ToArray());
    }

    [TestMethod]
    public void PaddingStaysInsideTheFile()
    {
        var segments = Final([new(50, 2000)], 2100, [], 2100);

        CollectionAssert.AreEqual(new[] { new SegmentRange(Track.Me, 0, 2100) }, segments.ToArray());
    }

    [TestMethod]
    public void RangeShorterThan250MsIsDropped()
    {
        var segments = Final([new(1000, 1200)], TenSeconds, [], TenSeconds);

        Assert.IsEmpty(segments);
    }

    [TestMethod]
    public void LongSegmentIsSplitAtTheLongestPausesWithoutGaps()
    {
        var segments = Final(
            [new(0, 25_000), new(25_400, 47_500), new(48_300, 75_000)], 75_000, [], 75_000);

        Assert.HasCount(3, segments);
        Assert.AreEqual(0, segments[0].StartMs);
        Assert.AreEqual(25_000, segments[0].EndMs, 1000);
        Assert.AreEqual(47_500, segments[1].EndMs, 1000);
        Assert.AreEqual(75_000, segments[2].EndMs);
        Assert.AreEqual(segments[0].EndMs, segments[1].StartMs);
        Assert.AreEqual(segments[1].EndMs, segments[2].StartMs);
        Assert.IsTrue(segments.All(s => s.Track == Track.Me && s.EndMs - s.StartMs <= 30_000));
    }

    [TestMethod]
    public void LongSegmentWithoutPauseIsSplitEvery30Seconds()
    {
        var segments = Final([new(0, 240_000)], 240_000, [], 240_000);

        CollectionAssert.AreEqual(
            new[]
            {
                new SegmentRange(Track.Me, 0, 30_000),
                new SegmentRange(Track.Me, 30_000, 60_000),
                new SegmentRange(Track.Me, 60_000, 90_000),
                new SegmentRange(Track.Me, 90_000, 120_000),
                new SegmentRange(Track.Me, 120_000, 150_000),
                new SegmentRange(Track.Me, 150_000, 180_000),
                new SegmentRange(Track.Me, 180_000, 210_000),
                new SegmentRange(Track.Me, 210_000, 240_000),
            },
            segments.ToArray());
    }

    [TestMethod]
    public void OpenRoundKeepsOnlySegmentsFollowedByAPause()
    {
        TrackSpeech me = new([new(1000, 4000), new(6000, 9000)], 0, 9500);

        CollectionAssert.AreEqual(
            new[] { new SegmentRange(Track.Me, 800, 4200) },
            Segmenter.FromSpeech(me, Silence, final: false).ToArray());
        CollectionAssert.AreEqual(
            new[] { new SegmentRange(Track.Me, 800, 4200), new SegmentRange(Track.Me, 5800, 9200) },
            Segmenter.FromSpeech(me, Silence, final: true).ToArray());
    }

    [TestMethod]
    public void OpenRoundCutsSpeechAfter30SecondsAndTheNextRoundContinuesAtTheCut()
    {
        var first = Segmenter.FromSpeech(new([new(1000, 40_000)], 0, 40_000), Silence, final: false);

        CollectionAssert.AreEqual(new[] { new SegmentRange(Track.Me, 800, 30_800) }, first.ToArray());

        // The detector starts again at the cut, in the middle of the speech.
        var next = Segmenter.FromSpeech(new([new(30_800, 50_000)], 30_800, 52_000), Silence, final: false);

        CollectionAssert.AreEqual(new[] { new SegmentRange(Track.Me, 30_800, 50_200) }, next.ToArray());
    }

    [TestMethod]
    public void SegmentsOfBothTracksAreOrderedByStart()
    {
        var segments = Final([new(0, 2000), new(5000, 6000)], TenSeconds, [new(2500, 4000)], TenSeconds);

        CollectionAssert.AreEqual(new[] { Track.Me, Track.Others, Track.Me }, segments.Select(s => s.Track).ToArray());
    }

    [TestMethod]
    public void SameStartPutsMeFirst()
    {
        var segments = Final([new(1000, 2000)], TenSeconds, [new(1000, 3000)], TenSeconds);

        CollectionAssert.AreEqual(new[] { Track.Me, Track.Others }, segments.Select(s => s.Track).ToArray());
    }

    [TestMethod]
    public void NoSpeechInBothTracksGivesNoSegments()
    {
        var segments = Final([], TenSeconds, [], TenSeconds);

        Assert.IsEmpty(segments);
    }

    /// <summary>Both tracks complete, from the recording start.</summary>
    private static IReadOnlyList<SegmentRange> Final(IReadOnlyList<SpeechRange> me, long meLengthMs, IReadOnlyList<SpeechRange> others, long othersLengthMs) =>
        Segmenter.FromSpeech(new(me, 0, meLengthMs), new(others, 0, othersLengthMs), final: true);
}
