using MeetingAssist.Core.Model;
using MeetingAssist.Core.Recording;
using MeetingAssist.Platform.Audio;
using MeetingAssist.TestSupport;

namespace MeetingAssist.Tests.Recording;

/// <summary>Real loopback and microphone; needs sound output and a microphone.</summary>
[TestClass]
[TestCategory("Audio")]
[ExplicitCategory("Audio")]
[DoNotParallelize]
public sealed class WasapiAudioRecorderTests : RecordingTestBase
{
    [TestMethod]
    public async Task OthersTrackContainsOnlyTheTargetProcess()
    {
        using var profile = TestProfile.Create();
        var (tone440, tone1000) = WriteTones(profile.Folder, seconds: 3);
        var target = StartChild("powershell.exe", PlayCommand(tone440));
        StartChild("powershell.exe", PlayCommand(tone1000));

        await RecordAsync(new WasapiAudioRecorder(new AudioDevices()), new RecordingTarget(target.Id, ""), profile.Folder, TimeSpan.FromSeconds(5));

        var others = Path.Combine(profile.Folder, "others.wav");
        Assert.IsGreaterThan(0.05, TestAudio.Peak(others));
        var amplitude440 = TestAudio.ToneAmplitude(others, 440);
        Assert.IsGreaterThan(0.01, amplitude440);
        Assert.IsLessThan(amplitude440 / 20, TestAudio.ToneAmplitude(others, 1000));
    }

    [TestMethod]
    public async Task EndOfTargetProcessFailsOthersTrackOnce()
    {
        using var profile = TestProfile.Create();
        var (tone440, _) = WriteTones(profile.Folder, seconds: 10);
        var target = StartChild("powershell.exe", PlayCommand(tone440));

        var duration = await RecordAsync(
            new WasapiAudioRecorder(new AudioDevices()), new RecordingTarget(target.Id, ""), profile.Folder, TimeSpan.FromSeconds(3),
            () => target.Kill(entireProcessTree: true));

        var others = Path.Combine(profile.Folder, "others.wav");
        CollectionAssert.AreEqual(new[] { Track.Others }, FailedTracks.ToArray());
        Assert.AreEqual(duration.TotalSeconds, TestAudio.Duration(others).TotalSeconds, 0.1);
        Assert.AreEqual(duration.TotalSeconds, TestAudio.Duration(Path.Combine(profile.Folder, "me.wav")).TotalSeconds, 0.1);
        Assert.IsLessThan(0.01, TestAudio.Peak(others, 1.5));
    }

    [TestMethod]
    public async Task SoundOfChildProcessesIsRecorded()
    {
        using var profile = TestProfile.Create();
        var (tone440, _) = WriteTones(profile.Folder, seconds: 3);
        var parent = StartChild("cmd.exe", "/c powershell.exe " + PlayCommand(tone440));

        await RecordAsync(new WasapiAudioRecorder(new AudioDevices()), new RecordingTarget(parent.Id, ""), profile.Folder, TimeSpan.FromSeconds(5));

        Assert.IsGreaterThan(0.05, TestAudio.Peak(Path.Combine(profile.Folder, "others.wav")));
    }

    [TestMethod]
    public async Task UnknownMicrophoneFallsBackToDefaultCommunicationDevice()
    {
        using var profile = TestProfile.Create();
        var devices = new AudioDevices();
        var fallback = devices.GetDefaultCommunicationMicrophone();
        Assert.IsNotNull(fallback, "Der Rechner hat kein Mikrofon.");
        Assert.IsTrue(devices.GetMicrophones().Any(device => device.Id == fallback.Id));

        var session = await new WasapiAudioRecorder(devices).StartAsync(new RecordingTarget(Environment.ProcessId, "unknown-device"), profile.Folder);
        await session.StopAsync();

        Assert.IsTrue(session.UsedFallbackMicrophone);
    }

    private static (string Tone440, string Tone1000) WriteTones(string folder, double seconds)
    {
        var tone440 = Path.Combine(folder, "tone440.wav");
        var tone1000 = Path.Combine(folder, "tone1000.wav");
        TestAudio.WriteWav(tone440, (440, seconds));
        TestAudio.WriteWav(tone1000, (1000, seconds));
        return (tone440, tone1000);
    }
}
