using MeetingNotes.Core.Teams;

namespace MeetingNotes.Tests.Teams;

internal sealed class FakeTeamsMeeting : ITeamsMeeting
{
    public TeamsMeetingSnapshot? Snapshot { get; set; }

    public bool InMeeting
    {
        set => Snapshot = value ? new TeamsMeetingSnapshot([], null) : null;
    }

    public List<bool> Reads { get; } = [];

    public Exception? Failure { get; set; }

    public TeamsMeetingSnapshot? Read(bool withWindow)
    {
        Reads.Add(withWindow);
        return Failure is null ? withWindow || Snapshot is null ? Snapshot : new TeamsMeetingSnapshot([], null) : throw Failure;
    }
}

internal sealed class FakeMeetingNotifications : IMeetingNotifications
{
    public event EventHandler? StartRequested;

    public List<string> Calls { get; } = [];

    public int MeetingStartedShown => Calls.Count(call => call == nameof(ShowMeetingStarted));

    public void ShowMeetingStarted() => Calls.Add(nameof(ShowMeetingStarted));

    public void Clear() => Calls.Add(nameof(Clear));

    public void ClickStart() => StartRequested?.Invoke(this, EventArgs.Empty);
}
