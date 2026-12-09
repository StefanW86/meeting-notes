using System.Runtime.InteropServices;
using MeetingAssist.Core.Recording;
using NAudio.CoreAudioApi;

namespace MeetingAssist.Platform.Audio;

public sealed class AudioDevices : IAudioDevices
{
    public IReadOnlyList<AudioDevice> GetMicrophones()
    {
        using var enumerator = new MMDeviceEnumerator();
        return [.. enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active).Select(ToAudioDevice)];
    }

    public AudioDevice? GetDefaultCommunicationMicrophone()
    {
        using var enumerator = new MMDeviceEnumerator();
        return enumerator.TryGetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications, out var device)
            ? ToAudioDevice(device)
            : null;
    }

    /// <summary>The active microphone with this id; when missing or empty the default communication device.</summary>
    /// <param name="usedFallback">An id was given but that microphone is missing.</param>
    /// <exception cref="MicrophoneNotFoundException">There is no microphone.</exception>
    internal MMDevice OpenMicrophone(string deviceId, out bool usedFallback)
    {
        using var enumerator = new MMDeviceEnumerator();
        usedFallback = false;
        if (!string.IsNullOrEmpty(deviceId))
        {
            try
            {
                var device = enumerator.GetDevice(deviceId);
                if (device.State == DeviceState.Active && device.DataFlow == DataFlow.Capture)
                {
                    return device;
                }

                device.Dispose();
            }
            catch (COMException)
            {
                // Unknown id.
            }

            usedFallback = true;
        }

        return enumerator.TryGetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications, out var fallback)
            ? fallback
            : throw new MicrophoneNotFoundException();
    }

    private static AudioDevice ToAudioDevice(MMDevice device)
    {
        using (device)
        {
            return new AudioDevice(device.ID, device.FriendlyName);
        }
    }
}
