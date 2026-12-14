using System.Runtime.InteropServices;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.Recording;
using MeetingNotes.Platform.Audio;
using MeetingNotes.TestSupport;
using NAudio.Wave;

namespace MeetingNotes.Tests.Recording;

/// <summary>Real loopback and microphone; needs sound output and a microphone.</summary>
[TestClass]
[TestCategory("Audio")]
[ExplicitCategory("Audio")]
[DoNotParallelize]
public sealed class WasapiAudioRecorderTests : RecordingTestBase
{
    [TestMethod]
    public async Task OthersTrackContainsTheTargetProcess()
    {
        using var profile = TestProfile.Create();
        var tone440 = WriteTone(profile.Folder, seconds: 3);
        var target = StartChild("powershell.exe", PlayCommand(tone440));

        await RecordAsync(new WasapiAudioRecorder(new AudioDevices()), new RecordingTarget(target.Id, ""), profile.Folder, TimeSpan.FromSeconds(5));

        var others = Path.Combine(profile.Folder, "others.wav");
        Assert.IsGreaterThan(0.05, TestAudio.Peak(others));
        Assert.IsGreaterThan(0.01, TestAudio.ToneAmplitude(others, 440));
    }

    /// <summary>Needs speakers the microphone can hear and a microphone with Windows echo cancellation; inconclusive with a headset.</summary>
    [TestMethod]
    public async Task SpeakerSoundIsRemovedFromMeTrack()
    {
        using var profile = TestProfile.Create();
        var noise = Path.Combine(profile.Folder, "noise.wav");
        TestAudio.WriteNoiseWav(noise, seconds: 8, peak: 0.5);
        var target = StartChild("powershell.exe", PlayCommand(noise));
        var devices = new AudioDevices();

        // The same microphone without processing, at the same time, shows what the speakers put into it.
        using var microphone = devices.OpenMicrophone("", out _);
        double plainPeak = 0;
        using var plain = new WasapiRecorderBuilder().WithDevice(microphone).WithSharedMode().WithFormat(new WaveFormat(16000, 16, 1)).Build();
        var from = DateTime.UtcNow.AddSeconds(3);
        plain.DataAvailable += (buffer, _, _, _) =>
        {
            if (DateTime.UtcNow < from)
            {
                return;
            }

            ReadOnlySpan<byte> pcm = buffer;
            foreach (var sample in MemoryMarshal.Cast<byte, short>(pcm))
            {
                plainPeak = Math.Max(plainPeak, Math.Abs(sample / 32768.0));
            }
        };
        plain.StartRecording();

        await RecordAsync(new WasapiAudioRecorder(devices), new RecordingTarget(target.Id, ""), profile.Folder, TimeSpan.FromSeconds(6));

        if (plainPeak < 0.02)
        {
            Assert.Inconclusive("Das Mikrofon hört die Lautsprecher nicht.");
        }

        // The first seconds are left to the echo canceller to adapt.
        Assert.IsLessThan(plainPeak / 4, TestAudio.Peak(Path.Combine(profile.Folder, "me.wav"), 3));
    }

    [TestMethod]
    public async Task EndOfTargetProcessFailsOthersTrackOnce()
    {
        using var profile = TestProfile.Create();
        var tone440 = WriteTone(profile.Folder, seconds: 10);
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
        var tone440 = WriteTone(profile.Folder, seconds: 3);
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

    private static string WriteTone(string folder, double seconds)
    {
        var tone440 = Path.Combine(folder, "tone440.wav");
        TestAudio.WriteWav(tone440, (440, seconds));
        return tone440;
    }
}
