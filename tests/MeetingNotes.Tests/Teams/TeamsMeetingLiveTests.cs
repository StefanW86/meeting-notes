using MeetingNotes.Core;
using MeetingNotes.Platform.Audio;
using MeetingNotes.Platform.Teams;

namespace MeetingNotes.Tests.Teams;

/// <summary>Against the real Teams on this computer: shows whether a running call counts as a meeting.</summary>
[TestClass]
[TestCategory("Live")]
[ExplicitCategory("Live")]
public sealed class TeamsMeetingLiveTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void ReadsTheCurrentTeamsState()
    {
        var snapshot = new TeamsMeeting(new TargetProcessLocator(AppEnvironment.DefaultTargetProcess)).Read();

        TestContext.WriteLine(snapshot is null ? "Kein Meeting erkannt." : "Meeting erkannt.");
    }
}
