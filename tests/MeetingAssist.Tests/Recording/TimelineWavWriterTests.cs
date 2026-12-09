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
    public void PacketsDeliveredLateKeepTheirCaptureTimeAndLoseNothing()
    {
        using var profile = TestProfile.Create();
        var path = Path.Combine(profile.Folder, "track.wav");
        var time = new FakeTimeProvider();

        using (var writer = new TimelineWavWriter(path, time))
        {
            var captureStart = time.GetTimestamp();
            time.Advance(TimeSpan.FromMilliseconds(300));
            for (var i = 0; i < 30; i++)
            {
                writer.Write(TestAudio.Pcm(440, 0.01), captureStart + (i * time.TimestampFrequency / 100));
            }
        }

        Assert.AreEqual(0.3, TestAudio.Duration(path).TotalSeconds, 0.02);
        Assert.IsGreaterThan(0.1, TestAudio.Peak(path, 0, 0.02));
    }

    [TestMethod]
    public void DataDeliveredInOneCallIsKeptCompletely()
    {
        using var profile = TestProfile.Create();
        var path = Path.Combine(profile.Folder, "track.wav");
        var time = new FakeTimeProvider();

        using (var writer = new TimelineWavWriter(path, time))
        {
            var captureStart = time.GetTimestamp();
            time.Advance(TimeSpan.FromSeconds(1));
            writer.Write(TestAudio.Pcm(440, 1), captureStart);
        }

        Assert.AreEqual(1.0, TestAudio.Duration(path).TotalSeconds, 0.02);
    }

    [TestMethod]
    public void DataOneProcentFasterThanTheClockStaysWithinTolerance()
    {
        using var profile = TestProfile.Create();
        var path = Path.Combine(profile.Folder, "track.wav");
        var time = new FakeTimeProvider();
        var packet = TestAudio.Pcm(440, 0.101);

        using (var writer = new TimelineWavWriter(path, time))
        {
            for (var i = 0; i < 3000; i++)
            {
                time.Advance(TimeSpan.FromMilliseconds(100));
                writer.Write(packet);
            }
        }

        Assert.AreEqual(300.0, TestAudio.Duration(path).TotalSeconds, 0.1);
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
