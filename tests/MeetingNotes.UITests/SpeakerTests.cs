using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;
using MeetingNotes.Core.Model;
using MeetingNotes.TestSupport;
using MeetingNotes.UITests.Support;

namespace MeetingNotes.UITests;

[TestClass]
public sealed class SpeakerTests
{
    [TestMethod]
    public void ClickOnTheSpeakerAssignsAPersonToAllTheirSectionsAndUnassignsAgain()
    {
        using var profile = TestProfile.Create();
        profile.StoreStubKey();
        var meeting = Seed.Done(
            profile, "Wochenplanung", DateTimeOffset.Now.AddMinutes(-1), "## Kurz",
            Seed.Section(Track.Others, 1000, "Hallo zusammen"), Seed.Section(Track.Others, 5000, "Guten Tag"));
        var speaker = Seed.Speaker(profile, meeting);
        Seed.Says(profile, meeting, speaker, 1000);
        Seed.Says(profile, meeting, speaker, 5000);
        var ids = UiActions.SectionIds(profile, meeting);
        using var app = AppDriver.Launch(profile);

        app.Element($"SegmentSpeaker_{ids[0]}").Click();
        app.Element("SpeakerNameBox");
        Keyboard.Type("Anna Beispiel");
        Keyboard.Type(VirtualKeyShort.ENTER);

        Assert.IsTrue(Retry.WhileFalse(() => Names(app, ids) is ["Anna Beispiel", "Anna Beispiel"], TimeSpan.FromSeconds(5)).Success);

        app.Element($"SegmentSpeaker_{ids[0]}").Click();
        app.Element("UnassignSpeakerButton").Click();

        Assert.IsTrue(Retry.WhileFalse(() => Names(app, ids) is ["Sprecher 1", "Sprecher 1"], TimeSpan.FromSeconds(5)).Success);
    }

    private static string[] Names(AppDriver app, IReadOnlyList<long> ids) => [.. ids.Select(id => app.Element($"SegmentSpeaker_{id}").Name)];
}
