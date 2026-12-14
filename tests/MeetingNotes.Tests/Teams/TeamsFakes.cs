using MeetingNotes.Core.Teams;

namespace MeetingNotes.Tests.Teams;

internal sealed class FakeTeamsMeeting : ITeamsMeeting
{
    public TeamsMeetingSnapshot? Snapshot { get; set; }

    public bool InMeeting
    {
        set => Snapshot = value ? new TeamsMeetingSnapshot([], null) : null;
    }

    public TeamsMeetingSnapshot? Read() => Snapshot;
}

internal sealed class FakeMeetingNotifications : IMeetingNotifications
{
    public event EventHandler? StartRequested;

    public event EventHandler? ContinueRequested;

    public List<string> Calls { get; } = [];

    public int MeetingStartedShown => Calls.Count(call => call == nameof(ShowMeetingStarted));

    public void ShowMeetingStarted() => Calls.Add(nameof(ShowMeetingStarted));

    public void ShowStopCountdown(int seconds) => Calls.Add($"{nameof(ShowStopCountdown)}({seconds})");

    public void Clear() => Calls.Add(nameof(Clear));

    public void ClickStart() => StartRequested?.Invoke(this, EventArgs.Empty);

    public void ClickContinue() => ContinueRequested?.Invoke(this, EventArgs.Empty);
}
