using MeetingAssist.Core.Model;
using MeetingAssist.Core.Segmentation;

namespace MeetingAssist.Tests.Segmentation;

[TestClass]
public sealed class SegmenterTests
{
    private const long TenSeconds = 10_000;

    [TestMethod]
    public void RangesWithShortPauseBecomeOneSegmentWithPadding()
    {
        var segments = Segmenter.FromSpeech([new(1000, 3000), new(3500, 5000)], TenSeconds, [], TenSeconds);

        CollectionAssert.AreEqual(new[] { new SegmentRange(Track.Me, 800, 5200) }, segments.ToArray());
    }

    [TestMethod]
    public void RangesWithLongPauseBecomeTwoSegments()
    {
        var segments = Segmenter.FromSpeech([new(1000, 3000), new(4500, 6000)], TenSeconds, [], TenSeconds);

        CollectionAssert.AreEqual(
            new[] { new SegmentRange(Track.Me, 800, 3200), new SegmentRange(Track.Me, 4300, 6200) },
            segments.ToArray());
    }

    [TestMethod]
    public void PaddingStaysInsideTheFile()
    {
        var segments = Segmenter.FromSpeech([new(50, 2000)], 2100, [], 2100);

        CollectionAssert.AreEqual(new[] { new SegmentRange(Track.Me, 0, 2100) }, segments.ToArray());
    }

    [TestMethod]
    public void RangeShorterThan250MsIsDropped()
    {
        var segments = Segmenter.FromSpeech([new(1000, 1200)], TenSeconds, [], TenSeconds);

        Assert.IsEmpty(segments);
    }

    [TestMethod]
    public void LongSegmentIsSplitAtTheLongestPausesWithoutGaps()
    {
        var segments = Segmenter.FromSpeech(
            [new(0, 100_000), new(100_400, 190_000), new(190_800, 300_000)], 300_000, [], 300_000);

        Assert.HasCount(3, segments);
        Assert.AreEqual(0, segments[0].StartMs);
        Assert.AreEqual(100_000, segments[0].EndMs, 1000);
        Assert.AreEqual(190_000, segments[1].EndMs, 1000);
        Assert.AreEqual(300_000, segments[2].EndMs);
        Assert.AreEqual(segments[0].EndMs, segments[1].StartMs);
        Assert.AreEqual(segments[1].EndMs, segments[2].StartMs);
        Assert.IsTrue(segments.All(s => s.Track == Track.Me && s.EndMs - s.StartMs <= 120_000));
    }

    [TestMethod]
    public void LongSegmentWithoutPauseIsSplitEvery120Seconds()
    {
        var segments = Segmenter.FromSpeech([new(0, 250_000)], 250_000, [], 250_000);

        CollectionAssert.AreEqual(
            new[]
            {
                new SegmentRange(Track.Me, 0, 120_000),
                new SegmentRange(Track.Me, 120_000, 240_000),
                new SegmentRange(Track.Me, 240_000, 250_000),
            },
            segments.ToArray());
    }

    [TestMethod]
    public void SegmentsOfBothTracksAreOrderedByStart()
    {
        var segments = Segmenter.FromSpeech([new(0, 2000), new(5000, 6000)], TenSeconds, [new(2500, 4000)], TenSeconds);

        CollectionAssert.AreEqual(new[] { Track.Me, Track.Others, Track.Me }, segments.Select(s => s.Track).ToArray());
    }

    [TestMethod]
    public void SameStartPutsMeFirst()
    {
        var segments = Segmenter.FromSpeech([new(1000, 2000)], TenSeconds, [new(1000, 3000)], TenSeconds);

        CollectionAssert.AreEqual(new[] { Track.Me, Track.Others }, segments.Select(s => s.Track).ToArray());
    }

    [TestMethod]
    public void NoSpeechInBothTracksGivesNoSegments()
    {
        var segments = Segmenter.FromSpeech([], TenSeconds, [], TenSeconds);

        Assert.IsEmpty(segments);
    }
}
