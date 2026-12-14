using System.Runtime.InteropServices;
using MeetingNotes.Platform.Audio;
using MeetingNotes.TestSupport;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace MeetingNotes.Tests.Recording;

/// <summary>Real sound output; needs a playback device, no microphone.</summary>
[TestClass]
[TestCategory("Audio")]
[ExplicitCategory("Audio")]
[DoNotParallelize]
public sealed class OthersSourceTests
{
    /// <summary>Teams plays calls as a communications stream, which process loopback delivers as silence.</summary>
    [TestMethod]
    public async Task CallAudioOfTheTargetIsRecorded()
    {
        using var enumerator = new MMDeviceEnumerator();
        using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        using var player = new WasapiPlayerBuilder().WithDevice(device).WithSharedMode().WithCategory(AudioStreamCategory.Communications).Build();
        player.Init(new SignalGenerator(48000, 2) { Frequency = 440, Gain = 0.2 }.ToWaveProvider());
        player.Play();
        await Task.Delay(TimeSpan.FromSeconds(1));

        var samples = new List<float>();
        using (var source = await WasapiAudioRecorder.OpenOthersAsync(Environment.ProcessId))
        {
            source.Start(
                (pcm, _) =>
                {
                    lock (samples)
                    {
                        foreach (var sample in MemoryMarshal.Cast<byte, short>(pcm))
                        {
                            samples.Add(sample / 32768f);
                        }
                    }
                },
                () => { });
            await Task.Delay(TimeSpan.FromSeconds(2));
        }

        Assert.IsGreaterThan(0.01, TestAudio.ToneAmplitude([.. samples], 16000, 440));
    }
}
