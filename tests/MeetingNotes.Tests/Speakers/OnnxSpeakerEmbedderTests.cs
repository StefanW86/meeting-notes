using MeetingNotes.Core.Segmentation;
using MeetingNotes.Core.Speakers;

namespace MeetingNotes.Tests.Speakers;

[TestClass]
public sealed class OnnxSpeakerEmbedderTests
{
    private static OnnxSpeakerEmbedder _embedder = null!;

    public TestContext TestContext { get; set; } = null!;

    [ClassInitialize]
    public static void CreateEmbedder(TestContext _) => _embedder = new OnnxSpeakerEmbedder();

    [ClassCleanup]
    public static void DisposeEmbedder() => _embedder.Dispose();

    [TestMethod]
    public void SameVoiceIsSimilarAndOtherVoiceIsNot()
    {
        var a1 = Embed("sprecher-a1.wav");
        var same = VoiceSimilarity.Cosine(a1, Embed("sprecher-a2.wav"));
        var other = VoiceSimilarity.Cosine(a1, Embed("sprecher-b1.wav"));
        TestContext.WriteLine($"a1/a2 {same:F3}, a1/b1 {other:F3}, b1/b2 {VoiceSimilarity.Cosine(Embed("sprecher-b1.wav"), Embed("sprecher-b2.wav")):F3}");

        Assert.IsGreaterThanOrEqualTo(VoiceSimilarity.Threshold, same);
        Assert.IsLessThan(VoiceSimilarity.Threshold, other);
        Assert.IsGreaterThanOrEqualTo(0.15, same - other);
    }

    [TestMethod]
    public void ModelIsLoadedOnlyWithTheFirstVoicePrint()
    {
        using var embedder = new OnnxSpeakerEmbedder();
        Assert.IsFalse(embedder.IsModelLoaded);

        Assert.IsNull(embedder.Embed(Samples("sprecher-a1.wav").AsSpan(0, 16000)));
        Assert.IsFalse(embedder.IsModelLoaded);

        Assert.IsNotNull(embedder.Embed(Samples("sprecher-a1.wav").AsSpan(0, 24000)));
        Assert.IsTrue(embedder.IsModelLoaded);
    }

    [TestMethod]
    public void LessThanOneAndAHalfSecondsGivesNoVoicePrint()
    {
        Assert.IsNull(_embedder.Embed(Samples("sprecher-a1.wav").AsSpan(0, 16000)));
    }

    [TestMethod]
    public void OneAndAHalfSecondsGiveAUnitVectorOf256()
    {
        var embedding = _embedder.Embed(Samples("sprecher-a1.wav").AsSpan(0, 24000))!;

        Assert.HasCount(256, embedding);
        Assert.AreEqual(1, Math.Sqrt(embedding.Sum(value => (double)value * value)), 0.001);
    }

    [TestMethod]
    public void SameFileTwiceGivesTheSameVector()
    {
        CollectionAssert.AreEqual(Embed("sprecher-a1.wav"), Embed("sprecher-a1.wav"));
    }

    [TestMethod]
    public void ParallelCallsGiveTheSameVectorsAsSequentialOnes()
    {
        var (a, b) = (Samples("sprecher-a1.wav"), Samples("sprecher-b1.wav"));
        var sequential = new[] { _embedder.Embed(a)!, _embedder.Embed(b)! };

        using var barrier = new Barrier(2);
        var parallel = Task.WhenAll(
            Task.Run(() => { barrier.SignalAndWait(); return _embedder.Embed(a)!; }),
            Task.Run(() => { barrier.SignalAndWait(); return _embedder.Embed(b)!; })).GetAwaiter().GetResult();

        CollectionAssert.AreEqual(sequential[0], parallel[0]);
        CollectionAssert.AreEqual(sequential[1], parallel[1]);
    }

    private static float[] Embed(string file) => _embedder.Embed(Samples(file))!;

    private static short[] Samples(string file)
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Assets", file));
        var bytes = new byte[PcmWav.SeekData(stream)];
        stream.ReadExactly(bytes);
        var samples = new short[bytes.Length / 2];
        Buffer.BlockCopy(bytes, 0, samples, 0, bytes.Length);
        return samples;
    }
}
