using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;
using MeetingNotes.Core.Model;
using MeetingNotes.TestSupport;
using MeetingNotes.UITests.Support;

namespace MeetingNotes.UITests;

[TestClass]
public sealed class PeopleTests
{
    [TestMethod]
    public void RenamedPersonShowsInTheListAndInTheirMeeting()
    {
        using var profile = TestProfile.Create();
        var (anna, _, annaMeeting, _) = SeedAnnaAndBen(profile);
        using var app = AppDriver.Launch(profile);

        app.Element("PeopleButton").Click();
        app.Element("PeopleList");
        Assert.AreEqual("Anna", app.Element("PersonRow_" + anna).Name);
        app.Element($"PersonMenu_{anna}").Click();
        app.Element($"RenamePerson_{anna}").Click();
        app.Element("PersonNameBox");
        Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_A);
        Keyboard.Type("Anna Beispiel");
        Keyboard.Type(VirtualKeyShort.ENTER);

        Assert.IsTrue(Retry.WhileFalse(() => app.Element("PersonRow_" + anna).Name == "Anna Beispiel", TimeSpan.FromSeconds(5)).Success);
        app.Element($"MeetingItem_{annaMeeting}").Click();
        var sectionId = UiActions.SectionIds(profile, annaMeeting)[0];
        Assert.AreEqual("Anna Beispiel", app.Element($"SegmentSpeaker_{sectionId}").Name);
    }

    [TestMethod]
    public void DeletedPersonLeavesTheListAndTheirMeetingShowsSpeakerOne()
    {
        using var profile = TestProfile.Create();
        var (_, ben, _, benMeeting) = SeedAnnaAndBen(profile);
        using var app = AppDriver.Launch(profile);

        app.Element("PeopleButton").Click();
        app.Element($"PersonMenu_{ben}").Click();
        app.Element($"DeletePerson_{ben}").Click();
        app.Element("ConfirmDeletePersonDialog");
        app.Window.FindFirstDescendant(cf => cf.ByName("Löschen"))!.AsButton().Click();

        Assert.IsTrue(Retry.WhileTrue(() => app.Window.FindFirstDescendant(cf => cf.ByAutomationId($"PersonMenu_{ben}")) is not null, TimeSpan.FromSeconds(5)).Success);
        app.Element($"MeetingItem_{benMeeting}").Click();
        var sectionId = UiActions.SectionIds(profile, benMeeting)[0];
        Assert.AreEqual("Sprecher 1", app.Element($"SegmentSpeaker_{sectionId}").Name);
    }

    [TestMethod]
    public void WithoutPersonsTheListExplainsHowToAddOne()
    {
        using var profile = TestProfile.Create();
        using var app = AppDriver.Launch(profile);

        app.Element("PeopleButton").Click();

        app.Element("PeopleEmpty");
    }

    private static (long Anna, long Ben, long AnnaMeeting, long BenMeeting) SeedAnnaAndBen(TestProfile profile)
    {
        var anna = Seed.Person(profile, "Anna");
        var ben = Seed.Person(profile, "Ben");
        var annaMeeting = SeedMeeting(profile, "Mit Anna", anna, DateTimeOffset.Now.AddMinutes(-1));
        var benMeeting = SeedMeeting(profile, "Mit Ben", ben, DateTimeOffset.Now.AddMinutes(-5));
        return (anna, ben, annaMeeting, benMeeting);
    }

    private static long SeedMeeting(TestProfile profile, string title, long personId, DateTimeOffset startedAt)
    {
        var meeting = Seed.Done(profile, title, startedAt, "## Kurz", Seed.Section(Track.Others, 1000, "Hallo zusammen"));
        Seed.Says(profile, meeting, Seed.Speaker(profile, meeting, personId), 1000);
        return meeting;
    }
}
