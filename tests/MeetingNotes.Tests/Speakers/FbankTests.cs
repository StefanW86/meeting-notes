using MeetingNotes.Core.Speakers;
using MeetingNotes.TestSupport;

namespace MeetingNotes.Tests.Speakers;

[TestClass]
public sealed class FbankTests
{
    [TestMethod]
    public void OneSecondGives98FramesOf80Bands()
    {
        var features = Fbank.Compute(Sine(1000));

        Assert.AreEqual(98, features.GetLength(0));
        Assert.AreEqual(80, features.GetLength(1));
    }

    [TestMethod]
    public void HigherToneHasItsStrongestBandHigher()
    {
        var low = StrongestBand(Fbank.Compute(Sine(300)));
        var high = StrongestBand(Fbank.Compute(Sine(1000)));

        Assert.IsGreaterThan(low, high);
    }

    private static short[] Sine(double frequency)
    {
        var pcm = TestAudio.Pcm(frequency, seconds: 1);
        var samples = new short[pcm.Length / 2];
        Buffer.BlockCopy(pcm, 0, samples, 0, pcm.Length);
        return samples;
    }

    /// <summary>The strongest band, which must be the same in every frame.</summary>
    private static int StrongestBand(float[,] features)
    {
        var bands = Enumerable.Range(0, features.GetLength(0))
            .Select(frame => Enumerable.Range(0, features.GetLength(1)).MaxBy(band => features[frame, band]))
            .Distinct()
            .ToList();
        Assert.HasCount(1, bands);
        return bands[0];
    }
}
