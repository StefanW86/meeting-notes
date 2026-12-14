using MeetingNotes.Core.Meetings;
using MeetingNotes.Core.Recording;
using MeetingNotes.Core.Teams;
using MeetingNotes.Tests.Meetings;
using MeetingNotes.Tests.Recording;
using MeetingNotes.Tests.Settings;
using MeetingNotes.Tests.Shell;

namespace MeetingNotes.Tests.Teams;

/// <summary>A started meeting watcher on a faked Teams meeting; the first read happens at start, each further one after two seconds.</summary>
public abstract class MeetingWatcherTestBase : RecordingServiceTestBase
{
    internal FakeTeamsMeeting Teams { get; } = new();

    internal FakeMeetingNotifications Notifications { get; } = new();

    internal FakeDialogs Dialogs { get; } = new();

    internal FakeShell Shell { get; } = new();

    internal FakeNavigation Navigation { get; } = new();

    internal SidebarRecordingViewModel Sidebar { get; private set; } = null!;

    internal MeetingWatcher Watcher { get; private set; } = null!;

    [TestInitialize]
    public void CreateWatcher()
    {
        var list = new MeetingListViewModel(Meetings, new FakeQueue(), ResxStrings.Instance, Time, new InlineDispatcher(), Navigation);
        Sidebar = new SidebarRecordingViewModel(Service, Dialogs, Navigation, list, new FakeHotkeys(), Shell, new InlineDispatcher());
        Watcher = new MeetingWatcher(Teams, Settings, Service, Sidebar, Notifications, Shell, new InlineDispatcher(), Time);
    }

    /// <summary>Lets the given time pass in steps of one polling interval.</summary>
    internal void Wait(int seconds)
    {
        for (var passed = 0; passed < seconds; passed += 2)
        {
            Time.Advance(TimeSpan.FromSeconds(2));
        }
    }

    /// <summary>Teams shows these participants and this active speaker (null: none) <paramref name="atSecond"/> seconds into the recording.</summary>
    internal void Probe(int atSecond, string? activeSpeaker, params string[] participants)
    {
        Session.Elapsed = TimeSpan.FromSeconds(atSecond);
        Teams.Snapshot = new TeamsMeetingSnapshot(participants, activeSpeaker);
        Wait(2);
    }
}
