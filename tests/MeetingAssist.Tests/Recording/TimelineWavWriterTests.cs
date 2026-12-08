using MeetingAssist.Core.Recording;
using MeetingAssist.TestSupport;
using Microsoft.Extensions.Time.Testing;

namespace MeetingAssist.Tests.Recording;

[TestClass]
public sealed class TimelineWavWriterTests
{
    [TestMethod]
    public void GapWithoutDataIsFilledWithSilence()
    {
        using var profile = TestProfile.Create();
        var path = Path.Combine(profile.Folder, "track.wav");
        var time = new FakeTimeProvider();

        using (var writer = new TimelineWavWriter(path, time))
        {
            time.Advance(TimeSpan.FromSeconds(1));
            writer.Write(TestAudio.Pcm(440, 1));
            time.Advance(TimeSpan.FromSeconds(3));
            writer.Write(TestAudio.Pcm(440, 1));
        }

        Assert.AreEqual(4.0, TestAudio.Duration(path).TotalSeconds, 0.02);
        Assert.IsLessThan(0.01, TestAudio.Peak(path, 1.01, 2.99));
        Assert.IsGreaterThan(0.1, TestAudio.Peak(path, 3.0, 3.02));
        Assert.IsGreaterThan(0.1, TestAudio.Peak(path, 0, 0.99));
    }

    [TestMethod]
    public void DataFasterThanTheClockIsKeptCompletely()
    {
        using var profile = TestProfile.Create();
        var path = Path.Combine(profile.Folder, "track.wav");
        var time = new FakeTimeProvider();

        using (var writer = new TimelineWavWriter(path, time))
        {
            time.Advance(TimeSpan.FromMilliseconds(100));
            writer.Write(TestAudio.Pcm(440, 1));
            writer.Write(TestAudio.Pcm(440, 1));
            writer.Write(TestAudio.Pcm(440, 0.5));
        }

        Assert.AreEqual(2.5, TestAudio.Duration(path).TotalSeconds, 0.001);
    }

    [TestMethod]
    public void FillSilenceExtendsTheTrackToTheCurrentTime()
    {
        using var profile = TestProfile.Create();
        var path = Path.Combine(profile.Folder, "track.wav");
        var time = new FakeTimeProvider();

        using (var writer = new TimelineWavWriter(path, time))
        {
            time.Advance(TimeSpan.FromSeconds(1));
            writer.Write(TestAudio.Pcm(440, 1));
            time.Advance(TimeSpan.FromSeconds(2));
            writer.FillSilence();
        }

        Assert.AreEqual(3.0, TestAudio.Duration(path).TotalSeconds, 0.02);
        Assert.IsLessThan(0.01, TestAudio.Peak(path, 1.01));
    }

    [TestMethod]
    public void DataReachesTheDiskAtLeastEverySecond()
    {
        using var profile = TestProfile.Create();
        var path = Path.Combine(profile.Folder, "track.wav");
        var time = new FakeTimeProvider();
        using var writer = new TimelineWavWriter(path, time);

        time.Advance(TimeSpan.FromSeconds(1));
        writer.Write(TestAudio.Pcm(440, 1));
        time.Advance(TimeSpan.FromSeconds(1));
        writer.Write(TestAudio.Pcm(440, 1));

        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        Assert.IsGreaterThanOrEqualTo(44 + (2 * TestAudio.SampleRate * 2), stream.Length);
    }
}
