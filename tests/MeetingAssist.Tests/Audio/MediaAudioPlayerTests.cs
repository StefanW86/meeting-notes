using MeetingAssist.Platform.Audio;
using MeetingAssist.TestSupport;

namespace MeetingAssist.Tests.Audio;

/// <summary>Real playback of a compressed file; needs a sound output.</summary>
[TestClass]
[TestCategory("Audio")]
[ExplicitCategory("Audio")]
[DoNotParallelize]
public sealed class MediaAudioPlayerTests
{
    [TestMethod]
    public async Task PlaysFromTheSoughtPositionAndPausesThere()
    {
        using var profile = TestProfile.Create();
        var me = Path.Combine(profile.Folder, "me.wav");
        var others = Path.Combine(profile.Folder, "others.wav");
        var audio = Path.Combine(profile.Folder, "audio.m4a");
        TestAudio.WriteWav(me, (440, 20));
        TestAudio.WriteWav(others, (1000, 20));
        new AacAudioCompressor().Compress(me, others, audio);
        using var player = new MediaAudioPlayer();

        player.Open(audio);
        player.Seek(TimeSpan.FromSeconds(10));
        player.Play();
        await Task.Delay(TimeSpan.FromSeconds(1));
        var playing = player.Position;
        player.Pause();
        await Task.Delay(TimeSpan.FromMilliseconds(500));
        var paused = player.Position;
        await Task.Delay(TimeSpan.FromMilliseconds(500));

        Assert.IsGreaterThan(10.5, playing.TotalSeconds);
        Assert.IsLessThan(12, playing.TotalSeconds);
        Assert.AreEqual(paused, player.Position);
        Assert.AreEqual(20, player.Duration.TotalSeconds, 0.3);
        Assert.IsFalse(player.IsPlaying);
    }

    [TestMethod]
    public void DoesNotLockTheFileItPlaysSoTheRetentionServiceMustGuardIt()
    {
        using var profile = TestProfile.Create();
        var me = Path.Combine(profile.Folder, "me.wav");
        var others = Path.Combine(profile.Folder, "others.wav");
        var folder = Directory.CreateDirectory(Path.Combine(profile.Folder, "audio")).FullName;
        var audio = Path.Combine(folder, "audio.m4a");
        TestAudio.WriteWav(me, (440, 2));
        TestAudio.WriteWav(others, (1000, 2));
        new AacAudioCompressor().Compress(me, others, audio);
        using var player = new MediaAudioPlayer();

        player.Open(audio);
        player.Play();
        Thread.Sleep(1000);

        Directory.Delete(folder, recursive: true);
        Assert.IsFalse(Directory.Exists(folder), "The folder of a playing file is gone after the delete.");
    }
}
