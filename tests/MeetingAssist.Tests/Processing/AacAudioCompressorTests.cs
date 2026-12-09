using MeetingAssist.Platform.Audio;
using MeetingAssist.TestSupport;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace MeetingAssist.Tests.Processing;

[TestClass]
public sealed class AacAudioCompressorTests
{
    private TestProfile _profile = null!;

    private string MePath => Path.Combine(_profile.Folder, "me.wav");

    private string OthersPath => Path.Combine(_profile.Folder, "others.wav");

    private string OutputPath => Path.Combine(_profile.Folder, "audio.m4a");

    [TestInitialize]
    public void CreateProfile() => _profile = TestProfile.Create();

    [TestCleanup]
    public void DeleteProfile() => _profile.Dispose();

    [TestMethod]
    public void TracksBecomeLeftAndRightChannelOfASmallFile()
    {
        TestAudio.WriteWav(MePath, (440, 10));
        TestAudio.WriteWav(OthersPath, (1000, 10));

        new AacAudioCompressor().Compress(MePath, OthersPath, OutputPath);

        Assert.AreEqual(10, TestAudio.MediaDuration(OutputPath).TotalSeconds, 0.3);
        Assert.IsLessThan(200_000, new FileInfo(OutputPath).Length);
        var left = TestAudio.MediaChannel(OutputPath, 0, out var rate);
        var right = TestAudio.MediaChannel(OutputPath, 1, out _);
        Assert.IsGreaterThan(0.3, TestAudio.ToneAmplitude(left, rate, 440));
        Assert.IsLessThan(0.05, TestAudio.ToneAmplitude(left, rate, 1000));
        Assert.IsGreaterThan(0.3, TestAudio.ToneAmplitude(right, rate, 1000));
        Assert.IsLessThan(0.05, TestAudio.ToneAmplitude(right, rate, 440));
        CollectionAssert.AreEquivalent(
            new[] { "audio.m4a", "me.wav", "others.wav" }, Directory.GetFiles(_profile.Folder).Select(Path.GetFileName).ToArray());
    }

    [TestMethod]
    public void ShorterTrackIsPaddedWithSilence()
    {
        TestAudio.WriteWav(MePath, (440, 10));
        TestAudio.WriteWav(OthersPath, (1000, 8));

        new AacAudioCompressor().Compress(MePath, OthersPath, OutputPath);

        Assert.AreEqual(10, TestAudio.MediaDuration(OutputPath).TotalSeconds, 0.3);
        var right = TestAudio.MediaChannel(OutputPath, 1, out var rate);
        Assert.IsGreaterThan(0.3, TestAudio.ToneAmplitude(right[..(7 * rate)], rate, 1000));
        Assert.IsLessThan(0.01, right[(int)(8.5 * rate)..].Max(Math.Abs));
    }

    [TestMethod]
    public void MissingTrackBecomesSilentChannelOfTheLengthOfTheOther()
    {
        TestAudio.WriteWav(MePath, (440, 10));

        new AacAudioCompressor().Compress(MePath, OthersPath, OutputPath);

        AssertOnlyLeftChannelHasTone();
    }

    [TestMethod]
    public void UnreadableTrackBecomesSilentChannelOfTheLengthOfTheOther()
    {
        TestAudio.WriteWav(MePath, (440, 10));
        File.WriteAllBytes(OthersPath, [1, 2, 3]);

        new AacAudioCompressor().Compress(MePath, OthersPath, OutputPath);

        AssertOnlyLeftChannelHasTone();
    }

    [TestMethod]
    public void MissingLeftTrackBecomesSilentChannel()
    {
        TestAudio.WriteWav(OthersPath, (1000, 10));

        new AacAudioCompressor().Compress(MePath, OthersPath, OutputPath);

        Assert.AreEqual(10, TestAudio.MediaDuration(OutputPath).TotalSeconds, 0.3);
        var left = TestAudio.MediaChannel(OutputPath, 0, out _);
        Assert.IsLessThan(0.01, left.Max(Math.Abs));
    }

    [TestMethod]
    [TestCategory("Audio")]
    [ExplicitCategory("Audio")] // MediaPlayer needs an audio output device; CI runners have none.
    public async Task MediaPlayerOpensTheFileAndSeeks()
    {
        TestAudio.WriteWav(MePath, (440, 10));
        TestAudio.WriteWav(OthersPath, (1000, 10));
        new AacAudioCompressor().Compress(MePath, OthersPath, OutputPath);
        using var player = new MediaPlayer { AutoPlay = false };
        var opened = new TaskCompletionSource();
        player.MediaOpened += (_, _) => opened.TrySetResult();
        player.MediaFailed += (_, e) => opened.TrySetException(new InvalidOperationException(e.ErrorMessage));

        player.Source = MediaSource.CreateFromUri(new Uri(OutputPath));
        await opened.Task.WaitAsync(TimeSpan.FromSeconds(10));
        player.PlaybackSession.Position = TimeSpan.FromSeconds(5);

        Assert.IsTrue(player.PlaybackSession.CanSeek);
        Assert.AreEqual(10, player.PlaybackSession.NaturalDuration.TotalSeconds, 0.3);
        Assert.AreEqual(5, player.PlaybackSession.Position.TotalSeconds, 0.3);
    }

    private void AssertOnlyLeftChannelHasTone()
    {
        Assert.AreEqual(10, TestAudio.MediaDuration(OutputPath).TotalSeconds, 0.3);
        var left = TestAudio.MediaChannel(OutputPath, 0, out var rate);
        var right = TestAudio.MediaChannel(OutputPath, 1, out _);
        Assert.IsGreaterThan(0.3, TestAudio.ToneAmplitude(left, rate, 440));
        Assert.IsLessThan(0.01, right.Max(Math.Abs));
    }
}
