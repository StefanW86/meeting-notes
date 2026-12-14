using MeetingNotes.Core;
using MeetingNotes.Platform.Audio;
using MeetingNotes.Platform.Teams;

namespace MeetingNotes.Tests.Teams;

/// <summary>Against the real Teams on this computer, in a running meeting with the participant list open and someone speaking.</summary>
[TestClass]
[TestCategory("Live")]
[ExplicitCategory("Live")]
public sealed class TeamsMeetingLiveTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void ReadsParticipantsAndSpeakerOfTheRunningMeeting()
    {
        using var windows = new TeamsWindowSource();
        var meeting = new TeamsMeeting(new TargetProcessLocator(AppEnvironment.DefaultTargetProcess), windows);

        var snapshot = meeting.Read(true);

        Assert.IsNotNull(snapshot, "Kein Meeting erkannt (keine aktive Audio-Sitzung von Teams).");
        TestContext.WriteLine($"Teilnehmer ({snapshot.Participants.Count}): {string.Join(" | ", snapshot.Participants)}");
        TestContext.WriteLine($"Sprecher: {snapshot.ActiveSpeaker ?? "(keiner erkannt)"}");
        Assert.IsGreaterThanOrEqualTo(2, snapshot.Participants.Count);
        if (snapshot.ActiveSpeaker is { } speaker)
        {
            CollectionAssert.Contains(snapshot.Participants.ToList(), speaker);
        }
    }
}
