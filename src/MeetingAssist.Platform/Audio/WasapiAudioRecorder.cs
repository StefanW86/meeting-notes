using MeetingAssist.Core.Recording;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace MeetingAssist.Platform.Audio;

/// <summary>Records the microphone and the target process tree (process loopback), both in shared mode.</summary>
public sealed class WasapiAudioRecorder(AudioDevices devices) : IAudioRecorder
{
    public async Task<IRecordingSession> StartAsync(RecordingTarget target, string folder)
    {
        var process = RecordingSession.OpenTarget(target.ProcessId);
        try
        {
            // Activation and capture fail on STA threads such as the UI thread.
            return await Task.Run(async () =>
            {
                var microphone = devices.OpenMicrophone(target.MicrophoneDeviceId, out var usedFallback);
                var me = new WasapiSource(new WasapiRecorderBuilder().WithDevice(microphone).WithSharedMode().WithFormat(WasapiSource.Format).Build(), microphone);
                WasapiRecorder others;
                try
                {
                    others = await new WasapiRecorderBuilder()
                        .WithProcessLoopback((uint)target.ProcessId, ProcessLoopbackMode.IncludeTargetProcessTree)
                        .WithFormat(WasapiSource.Format)
                        .BuildAsync();
                }
                catch
                {
                    me.Dispose();
                    throw;
                }

                // Start owns both sources from here on and disposes them when it fails.
                return (IRecordingSession)RecordingSession.Start(process, folder, me, new WasapiSource(others, null), usedFallback);
            });
        }
        catch
        {
            process.Dispose();
            throw;
        }
    }
}
