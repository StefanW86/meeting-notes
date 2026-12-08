using MeetingAssist.Core.Model;
using MeetingAssist.Core.Segmentation;
using MeetingAssist.TestSupport;

namespace MeetingAssist.Tests.Segmentation;

[TestClass]
public sealed class SileroSpeechDetectorTests
{
    public static string SpeechSample => Path.Combine(AppContext.BaseDirectory, "Assets", "sprache-de.wav");

    [TestMethod]
    public void DigitalSilenceHasNoSpeech()
    {
        using var profile = TestProfile.Create();
        var path = Path.Combine(profile.Folder, "silence.wav");
        TestAudio.WriteWav(path, (0, 5));

        Assert.IsEmpty(new SileroSpeechDetector().Detect(path));
    }

    [TestMethod]
    public void WhiteNoiseHasNoSpeech()
    {
        using var profile = TestProfile.Create();
        var path = Path.Combine(profile.Folder, "noise.wav");
        TestAudio.WriteNoiseWav(path, seconds: 5, peak: 0.05);

        Assert.IsEmpty(new SileroSpeechDetector().Detect(path));
    }

    [TestMethod]
    public void GermanSpeechGivesTwoRangesAtTheSentences()
    {
        var ranges = new SileroSpeechDetector().Detect(SpeechSample);

        Assert.HasCount(2, ranges);
        Assert.AreEqual(1000, ranges[0].StartMs, 300);
        Assert.AreEqual(6000, ranges[1].StartMs, 300);
    }

    [TestMethod]
    public void SegmenterWithSileroAssignsSpeechOnlyToItsTrack()
    {
        using var profile = TestProfile.Create();
        var others = Path.Combine(profile.Folder, "others.wav");
        TestAudio.WriteWav(others, (0, 9));
        ISegmenter segmenter = new Segmenter(new SileroSpeechDetector());

        var segments = segmenter.Segment(SpeechSample, others);

        Assert.HasCount(2, segments);
        Assert.IsTrue(segments.All(s => s.Track == Track.Me));
    }

    [TestMethod]
    public void SegmenterTreatsAMissingTrackAsSilence()
    {
        using var profile = TestProfile.Create();
        ISegmenter segmenter = new Segmenter(new SileroSpeechDetector());

        var segments = segmenter.Segment(SpeechSample, Path.Combine(profile.Folder, "others.wav"));

        Assert.HasCount(2, segments);
        Assert.IsTrue(segments.All(s => s.Track == Track.Me));
    }

    [TestMethod]
    public void SegmenterTreatsAnUnreadableTrackAsSilence()
    {
        using var profile = TestProfile.Create();
        var others = Path.Combine(profile.Folder, "others.wav");
        File.WriteAllBytes(others, [1, 2, 3]);
        ISegmenter segmenter = new Segmenter(new SileroSpeechDetector());

        var segments = segmenter.Segment(others, SpeechSample);

        Assert.HasCount(2, segments);
        Assert.IsTrue(segments.All(s => s.Track == Track.Others));
    }
}
