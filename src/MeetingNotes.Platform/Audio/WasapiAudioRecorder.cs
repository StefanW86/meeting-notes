using MeetingNotes.Core.Recording;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace MeetingNotes.Platform.Audio;

/// <summary>Records the microphone and the output device of the target process (loopback), both in shared mode.</summary>
public sealed class WasapiAudioRecorder(AudioDevices devices) : IAudioRecorder
{
    public async Task<IRecordingSession> StartAsync(RecordingTarget target, string folder)
    {
        var process = RecordingSession.OpenTarget(target.ProcessId);
        try
        {
            // Activation and capture fail on STA threads such as the UI thread.
            return await Task.Run(() =>
            {
                var microphone = devices.OpenMicrophone(target.MicrophoneDeviceId, out var usedFallback);
                var me = new WasapiSource(new WasapiRecorderBuilder().WithDevice(microphone).WithSharedMode().WithFormat(WasapiSource.Format).Build(), microphone);
                IAudioSource others;
                try
                {
                    others = OpenOthers(target.ProcessId);
                }
                catch
                {
                    me.Dispose();
                    throw;
                }

                // Start owns both sources from here on and disposes them when it fails.
                return (IRecordingSession)RecordingSession.Start(process, folder, me, others, usedFallback);
            });
        }
        catch
        {
            process.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Everything played on the target's output device: process loopback delivers silence for
    /// communications streams, which is how Teams plays calls.
    /// </summary>
    internal static IAudioSource OpenOthers(int processId)
    {
        var device = AudioDevices.OpenOutput(processId);
        try
        {
            return new WasapiSource(
                new WasapiRecorderBuilder().WithDevice(device).WithLoopbackCapture().WithSharedMode().WithFormat(WasapiSource.Format).Build(),
                device);
        }
        catch
        {
            device.Dispose();
            throw;
        }
    }
}
