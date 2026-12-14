using MeetingNotes.Core.Segmentation;

namespace MeetingNotes.Tests.Segmentation;

[TestClass]
public sealed class SpeechRangeBuilderTests
{
    private const long LengthMs = 60_000;

    private static float[] Windows(params (float Probability, int Count)[] runs) =>
        runs.SelectMany(run => Enumerable.Repeat(run.Probability, run.Count)).ToArray();

    [TestMethod]
    public void ShortDipsDoNotSplitARange()
    {
        var probabilities = Windows((0.8f, 10), (0.45f, 5), (0.3f, 2), (0.8f, 10));

        var ranges = SpeechRangeBuilder.Build(probabilities, LengthMs);

        Assert.HasCount(1, ranges);
        Assert.AreEqual(0, ranges[0].StartMs);
        Assert.AreEqual(27 * 32, ranges[0].EndMs);
    }

    [TestMethod]
    public void RangeEndsAtTheStartOfALongDrop()
    {
        var probabilities = Windows((0.8f, 10), (0.2f, 5));

        var ranges = SpeechRangeBuilder.Build(probabilities, LengthMs);

        Assert.HasCount(1, ranges);
        Assert.AreEqual(0, ranges[0].StartMs);
        Assert.AreEqual(320, ranges[0].EndMs);
    }

    [TestMethod]
    public void RangeStartsOnlyAtHalfProbability()
    {
        var probabilities = Windows((0.4f, 5), (0.5f, 10), (0.1f, 5));

        var ranges = SpeechRangeBuilder.Build(probabilities, LengthMs);

        Assert.HasCount(1, ranges);
        Assert.AreEqual(160, ranges[0].StartMs);
        Assert.AreEqual(480, ranges[0].EndMs);
    }

    [TestMethod]
    public void OpenRangeEndsAtTheFileEnd()
    {
        var ranges = SpeechRangeBuilder.Build(Windows((0.9f, 10)), 300);

        Assert.HasCount(1, ranges);
        Assert.AreEqual(300, ranges[0].EndMs);
    }

    [TestMethod]
    public void DetectingTwiceOnTheSameFileGivesTheSameRanges()
    {
        var detector = new SileroSpeechDetector();

        var first = detector.Detect(SileroSpeechDetectorTests.SpeechSample, 0);
        var second = detector.Detect(SileroSpeechDetectorTests.SpeechSample, 0);

        CollectionAssert.AreEqual(first.ToList(), second.ToList());
    }
}
