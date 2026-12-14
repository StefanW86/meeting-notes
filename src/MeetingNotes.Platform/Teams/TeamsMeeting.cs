using MeetingNotes.Core.Recording;
using MeetingNotes.Core.Teams;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace MeetingNotes.Platform.Teams;

/// <summary>A meeting runs while a process of Teams has an active audio session on an active microphone.</summary>
public sealed class TeamsMeeting : ITeamsMeeting
{
    // UI Automation against a hanging window must not stall the 2 s poll.
    private static readonly TimeSpan WindowTimeout = TimeSpan.FromSeconds(1);

    private readonly ITargetProcessLocator locator;
    private readonly ITeamsWindowSource windows;
    private readonly Func<HashSet<int>, bool> hasActiveCaptureSession;
    private Task<IReadOnlyList<UiNode>>? pendingRead;

    public TeamsMeeting(ITargetProcessLocator locator, ITeamsWindowSource windows)
        : this(locator, windows, HasActiveCaptureSession)
    {
    }

    internal TeamsMeeting(ITargetProcessLocator locator, ITeamsWindowSource windows, Func<HashSet<int>, bool> hasActiveCaptureSession)
    {
        this.locator = locator;
        this.windows = windows;
        this.hasActiveCaptureSession = hasActiveCaptureSession;
    }

    public TeamsMeetingSnapshot? Read()
    {
        try
        {
            if (locator.Find() is not { } root)
            {
                return null;
            }

            var processes = ProcessTree.Of(root);
            return hasActiveCaptureSession(processes) ? TeamsWindowReader.Read(ReadWindows(processes)) : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <returns>The window trees, or none if reading fails or takes longer than the timeout; a read still hanging is not started again.</returns>
    private IReadOnlyList<UiNode> ReadWindows(HashSet<int> processes)
    {
        try
        {
            if (pendingRead is { IsCompleted: false })
            {
                return [];
            }

            pendingRead = Task.Run(() => windows.ReadWindows(processes));
            return pendingRead.Wait(WindowTimeout) ? pendingRead.Result : [];
        }
        catch (Exception)
        {
            return [];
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
