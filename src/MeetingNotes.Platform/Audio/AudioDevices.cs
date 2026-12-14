using System.Diagnostics;
using System.Runtime.InteropServices;
using MeetingNotes.Core.Recording;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace MeetingNotes.Platform.Audio;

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

    /// <summary>The playback device the process, or another one of its name, plays on (a playing one first); without one the default communication device.</summary>
    /// <exception cref="InvalidOperationException">There is no playback device.</exception>
    internal static MMDevice OpenOutput(int processId)
    {
        using var enumerator = new MMDeviceEnumerator();
        var name = ProcessName(processId);
        MMDevice? found = null;
        foreach (var device in enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
        {
            var state = name is null ? null : SessionState(device, name);
            if (state == AudioSessionState.AudioSessionStateActive)
            {
                found?.Dispose();
                return device;
            }

            if (state is null || found is not null)
            {
                device.Dispose();
            }
            else
            {
                found = device;
            }
        }

        return found
            ?? (enumerator.TryGetDefaultAudioEndpoint(DataFlow.Render, Role.Communications, out var fallback)
                ? fallback
                : throw new InvalidOperationException("No playback device."));
    }

    /// <returns>Null when no process of this name has a session on the device; active when one of them plays.</returns>
    private static AudioSessionState? SessionState(MMDevice device, string processName)
    {
        AudioSessionState? state = null;
        try
        {
            var sessions = device.AudioSessionManager.Sessions;
            for (var i = 0; i < sessions.Count; i++)
            {
                var session = sessions[i];
                if (ProcessName((int)session.GetProcessID) == processName && state != AudioSessionState.AudioSessionStateActive)
                {
                    state = session.State;
                }
            }
        }
        catch (COMException)
        {
            // A device whose sessions cannot be read is not the one.
        }

        return state;
    }

    /// <returns>Null when the process is not running.</returns>
    private static string? ProcessName(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return process.ProcessName;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    private static AudioDevice ToAudioDevice(MMDevice device)
    {
        using (device)
        {
            return new AudioDevice(device.ID, device.FriendlyName);
        }
    }
}
