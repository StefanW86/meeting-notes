using MeetingAssist.Core.Processing;
using MeetingAssist.TestSupport;
using NAudio.Wave;

namespace MeetingAssist.Tests.Processing;

[TestClass]
public sealed class WavSlicerTests
{
    [TestMethod]
    public void SliceHasTheSamplesOfTheRangeAndAValidHeader()
    {
        using var profile = TestProfile.Create();
        var path = Path.Combine(profile.Folder, "track.wav");
        TestAudio.WriteWav(path, (0, 1), (440, 1.5), (0, 1));

        using var slice = WavSlicer.Slice(path, 1000, 2500);
        using var reader = new WaveFileReader(slice);

        Assert.AreEqual(new WaveFormat(16000, 16, 1), reader.WaveFormat);
        Assert.AreEqual(24_000, reader.SampleCount);
        var samples = new float[24_000];
        Assert.AreEqual(24_000, reader.ToSampleProvider().Read(samples));
        // A full-scale 0.5 sine has an RMS of 0.354; silence from outside the range would lower it.
        Assert.AreEqual(0.354, Math.Sqrt(samples.Average(sample => sample * sample)), 0.01);
    }
}
