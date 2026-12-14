using MeetingNotes.Core.Model;
using MeetingNotes.Core.Segmentation;
using MeetingNotes.TestSupport;

namespace MeetingNotes.Tests.Segmentation;

[TestClass]
public sealed class SegmenterLiveRoundsTests
{
    private const long RoundMs = 2000;

    [TestMethod]
    public void LongSilenceDoesNotMakeEveryRoundScanMoreAudio()
    {
        using var profile = TestProfile.Create();
        var detector = new MapDetector();
        var segmenter = new Segmenter(detector);
        var path = Path.Combine(profile.Folder, "me.wav");

        for (var length = RoundMs; length <= 120_000; length += RoundMs)
        {
            TestAudio.WriteWav(path, (0, length / 1000.0));
            segmenter.Segment(path, 0, Path.Combine(profile.Folder, "none.wav"), 0, final: false);
        }

        Assert.IsLessThan(5000, detector.Scanned.TakeLast(10).Max());
    }

    [TestMethod]
    [DataRow(100_000L)]
    [DataRow(99_900L)]
    [DataRow(100_800L)]
    [DataRow(101_900L)]
    public void LiveRoundsAfterLongSilenceCutLikeOneRun(long speechStartMs)
    {
        using var profile = TestProfile.Create();
        var speech = new[] { new SpeechRange(speechStartMs, speechStartMs + 3000), new SpeechRange(speechStartMs + 3400, speechStartMs + 4000) };
        var path = Path.Combine(profile.Folder, "me.wav");
        var none = Path.Combine(profile.Folder, "none.wav");
        const long total = 110_000;
        TestAudio.WriteWav(path, (0, total / 1000.0));
        var expected = new Segmenter(new MapDetector(speech)).Segment(path, 0, none, 0, final: true);

        var segmenter = new Segmenter(new MapDetector(speech));
        List<SegmentRange> live = [];
        for (var length = RoundMs; length <= total; length += RoundMs)
        {
            TestAudio.WriteWav(path, (0, length / 1000.0));
            live.AddRange(segmenter.Segment(path, live.Select(s => s.EndMs).DefaultIfEmpty(0).Max(), none, 0, final: length == total));
        }

        Assert.IsNotEmpty(expected);
        CollectionAssert.AreEqual(expected.ToArray(), live.ToArray());
    }

    [TestMethod]
    public void LiveRoundsWithRealDetectorAfterLongSilenceCutLikeOneRun()
    {
        using var profile = TestProfile.Create();
        var path = Path.Combine(profile.Folder, "me.wav");
        var none = Path.Combine(profile.Folder, "none.wav");
        const double total = 80;
        TestAudio.WriteFrom(SileroSpeechDetectorTests.SpeechSample, path, total, leadingSilenceSeconds: 60);
        var expected = new Segmenter(new SileroSpeechDetector()).Segment(path, 0, none, 0, final: true);

        var segmenter = new Segmenter(new SileroSpeechDetector());
        List<SegmentRange> live = [];
        for (var seconds = 2.0; seconds <= total; seconds += 2)
        {
            TestAudio.WriteFrom(SileroSpeechDetectorTests.SpeechSample, path, seconds, leadingSilenceSeconds: 60);
            live.AddRange(segmenter.Segment(path, live.Select(s => s.EndMs).DefaultIfEmpty(0).Max(), none, 0, final: seconds == total));
        }

        // The detector's 32 ms window grid starts at the start point of each call, so a resumed run may differ by up to one window.
        const long gridMs = 32;
        Assert.IsNotEmpty(expected);
        Assert.HasCount(expected.Count, live);
        for (var i = 0; i < expected.Count; i++)
        {
            Assert.AreEqual(expected[i].Track, live[i].Track);
            Assert.IsLessThanOrEqualTo(gridMs, Math.Abs(expected[i].StartMs - live[i].StartMs));
            Assert.IsLessThanOrEqualTo(gridMs, Math.Abs(expected[i].EndMs - live[i].EndMs));
        }
    }

    /// <summary>Finds the given speech from the start point on and records how much audio it was asked to scan.</summary>
    private sealed class MapDetector(params SpeechRange[] speech) : ISpeechDetector
    {
        public List<long> Scanned { get; } = [];

        public IReadOnlyList<SpeechRange> Detect(string wavPath, long fromMs)
        {
            var length = PcmWav.LengthMs(wavPath);
            lock (Scanned)
            {
                Scanned.Add(length - fromMs);
            }

            return [.. speech.Select(r => new SpeechRange(Math.Max(r.StartMs, fromMs), Math.Min(r.EndMs, length))).Where(r => r.EndMs > r.StartMs)];
        }
    }
}
