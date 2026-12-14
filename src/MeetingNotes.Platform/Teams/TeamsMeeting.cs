using MeetingNotes.Core.Recording;
using MeetingNotes.Core.Teams;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace MeetingNotes.Platform.Teams;

/// <summary>A meeting runs while a process of Teams has an active audio session on an active microphone.</summary>
public sealed class TeamsMeeting(ITargetProcessLocator locator) : ITeamsMeeting
{
    public TeamsMeetingSnapshot? Read()
    {
        try
        {
            return locator.Find() is { } root && HasActiveCaptureSession(ProcessTree.Of(root)) ? new TeamsMeetingSnapshot([], null) : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static bool HasActiveCaptureSession(HashSet<int> processes)
    {
        using var enumerator = new MMDeviceEnumerator();
        foreach (var device in enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
        {
            using (device)
            using (var manager = device.AudioSessionManager)
            using (var sessions = manager.Sessions)
            {
                for (var i = 0; i < sessions.Count; i++)
                {
                    using var session = sessions[i];
                    if (session.State == AudioSessionState.AudioSessionStateActive && processes.Contains((int)session.GetProcessID))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }
}
