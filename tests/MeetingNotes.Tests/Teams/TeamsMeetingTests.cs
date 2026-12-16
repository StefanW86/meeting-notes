using MeetingNotes.Core.Recording;
using MeetingNotes.Platform.Teams;

namespace MeetingNotes.Tests.Teams;

[TestClass]
public sealed class TeamsMeetingTests
{
    private sealed class Locator(int? id) : ITargetProcessLocator
    {
        public int? Find() => id;
    }

    private sealed class Source(Func<IReadOnlyList<UiNode>> read) : ITeamsWindowSource
    {
        public IReadOnlyList<UiNode> ReadWindows(HashSet<int> processes) => read();
    }

    private static TeamsMeeting Meeting(bool audioActive, Func<IReadOnlyList<UiNode>> windows) =>
        new(new Locator(42), new Source(windows), _ => audioActive);

    private static IReadOnlyList<UiNode> OneRoster() =>
        [new("Window", string.Empty, "Teams", [new("List", string.Empty, "Teilnehmer", [new("ListItem", string.Empty, "Anna Beispiel, spricht", [])])])];

    [TestMethod]
    public void ReturnsParticipantsFromTheWindowWhileTheAudioSessionRuns()
    {
        var snapshot = Meeting(true, OneRoster).Read(true);

        CollectionAssert.AreEqual(new[] { "Anna Beispiel" }, snapshot!.Participants.ToArray());
        Assert.AreEqual("Anna Beispiel", snapshot.ActiveSpeaker);
    }

    [TestMethod]
    public void ReportsTheMeetingWithoutReadingTheWindowWhenNotAsked()
    {
        var windowRead = false;
        var snapshot = Meeting(true, () =>
        {
            windowRead = true;
            return OneRoster();
        }).Read(false);

        Assert.IsFalse(windowRead);
        Assert.AreEqual(0, snapshot!.Participants.Count);
        Assert.IsNull(snapshot.ActiveSpeaker);
    }

    [TestMethod]
    public void ReturnsNoMeetingWithoutAnAudioSession()
    {
        Assert.IsNull(Meeting(false, OneRoster).Read(true));
    }

    [TestMethod]
    public void AFailedReadOfTheAudioSessionsIsNotReportedAsNoMeeting()
    {
        // No meeting ends the recording at once; a failed read must leave the state as it is.
        var meeting = new TeamsMeeting(new Locator(42), new Source(OneRoster), _ => throw new InvalidOperationException());

        Assert.ThrowsExactly<InvalidOperationException>(() => meeting.Read(true));
    }

    [TestMethod]
    public void KeepsTheMeetingWithEmptyListWhenTheWindowLayerThrows()
    {
        var snapshot = Meeting(true, () => throw new InvalidOperationException()).Read(true);

        Assert.AreEqual(0, snapshot!.Participants.Count);
        Assert.IsNull(snapshot.ActiveSpeaker);
    }

    [TestMethod]
    public void KeepsTheMeetingWithEmptyListWhenTheWindowLayerHangs()
    {
        using var release = new ManualResetEventSlim();
        var meeting = Meeting(true, () =>
        {
            release.Wait();
            return OneRoster();
        });
        var started = System.Diagnostics.Stopwatch.StartNew();

        var snapshot = meeting.Read(true);
        var again = meeting.Read(true);
        release.Set();

        Assert.IsLessThan(TimeSpan.FromSeconds(3), started.Elapsed);
        Assert.AreEqual(0, snapshot!.Participants.Count);
        Assert.AreEqual(0, again!.Participants.Count);
    }

    [TestMethod]
    public void UsesTheResultOfAReadThatFinishedAfterTheTimeoutOnTheNextCall()
    {
        using var release = new ManualResetEventSlim();
        var reads = 0;
        var meeting = Meeting(true, () =>
        {
            Interlocked.Increment(ref reads);
            release.Wait();
            return OneRoster();
        });

        var first = meeting.Read(true);
        release.Set();
        var second = meeting.Read(true);

        Assert.AreEqual(0, first!.Participants.Count);
        CollectionAssert.AreEqual(new[] { "Anna Beispiel" }, second!.Participants.ToArray());
        Assert.AreEqual(1, reads);
    }
}
