using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;
using MeetingAssist.Core.Model;
using MeetingAssist.TestSupport;
using MeetingAssist.UITests.Support;

namespace MeetingAssist.UITests;

[TestClass]
public sealed class SearchTests
{
    private static void Type(AppDriver app, string text)
    {
        app.Element("SearchBox").Click();
        Keyboard.Type(text);
    }

    private static void WaitFor(AppDriver app, string automationId, string name) =>
        Assert.IsTrue(Retry.WhileFalse(() => app.Element(automationId).Name == name, TimeSpan.FromSeconds(10)).Success, $"{automationId} stays '{app.Element(automationId).Name}'.");

    [TestMethod]
    public void FindsTheTermAndOpensTheMeetingAtTheMarkedSection()
    {
        using var profile = TestProfile.Create();
        profile.StoreStubKey();
        var sections = Enumerable.Range(0, 40)
            .Select(i => Seed.Section(i % 2 == 0 ? Track.Me : Track.Others, i * 1000, i == 35 ? "Die Freigabe liegt bei der Lizenzabteilung." : $"Füllsatz Nummer {i}"))
            .ToArray();
        var license = Seed.Done(profile, "Freigabeklärung", DateTimeOffset.Now.AddDays(-2), "## Offene Lizenzfrage", sections);
        Seed.Audio(profile, license);
        var newest = Seed.Done(profile, "Wochenplanung", DateTimeOffset.Now.AddMinutes(-1), "## Kurz", Seed.Section(Track.Me, 0, "Guten Morgen"));
        var ids = UiActions.SectionIds(profile, license);
        using var app = AppDriver.Launch(profile);
        Assert.AreEqual("Wochenplanung", app.Element("MeetingTitle").Name);

        Type(app, "Lizenz");

        WaitFor(app, "SearchSummary", "2 Treffer in 1 Meeting");
        app.Element("SearchResultList");
        var hit = app.Element("SearchHit_0");
        var snippet = hit.FindAllDescendants().Last(element => element.Name.Contains("Lizenzabteilung"));
        snippet.Click();

        Assert.AreEqual("Freigabeklärung", app.Element("MeetingTitle").Name);
        var section = app.Element($"Segment_{ids[35]}");
        var transcript = app.Element("TranscriptList").BoundingRectangle;
        Assert.IsTrue(transcript.Contains(section.BoundingRectangle), $"Section {section.BoundingRectangle} is outside of {transcript}.");
        app.Element($"PlaySegment_{ids[35]}");

        app.Element("SearchBox").Click();
        Keyboard.Press(VirtualKeyShort.ESCAPE);

        app.Element($"MeetingItem_{license}");
        app.Element($"MeetingItem_{newest}");
        Assert.AreEqual("Freigabeklärung", app.Element("MeetingTitle").Name);
    }

    [TestMethod]
    public void JumpsToEachHitOfTheMeetingThatIsAlreadyOpen()
    {
        using var profile = TestProfile.Create();
        profile.StoreStubKey();
        var sections = Enumerable.Range(0, 40)
            .Select(i => Seed.Section(i % 2 == 0 ? Track.Me : Track.Others, i * 1000, i is 15 or 35 ? $"Die Lizenzfrage {i} bleibt offen." : $"Füllsatz Nummer {i}"))
            .ToArray();
        var meeting = Seed.Done(profile, "Freigabeklärung", DateTimeOffset.Now.AddDays(-2), "## Kurz", sections);
        Seed.Audio(profile, meeting);
        var ids = UiActions.SectionIds(profile, meeting);
        using var app = AppDriver.Launch(profile);
        Type(app, "Lizenzfrage");
        WaitFor(app, "SearchSummary", "2 Treffer in 1 Meeting");

        foreach (var (hit, index) in new[] { ("SearchHit_0", 15), ("SearchHit_1", 35) })
        {
            UiActions.ClickWhenSettled(app.Element(hit));

            Assert.AreEqual("Freigabeklärung", app.Element("MeetingTitle").Name);
            var section = app.Element($"Segment_{ids[index]}");
            var transcript = app.Element("TranscriptList").BoundingRectangle;
            Assert.IsTrue(transcript.Contains(section.BoundingRectangle), $"Section {index} {section.BoundingRectangle} is outside of {transcript}.");
        }
    }

    [TestMethod]
    public void NamesTheTermWhenNothingIsFound()
    {
        using var profile = TestProfile.Create();
        profile.StoreStubKey();
        Seed.Done(profile, "Wochenplanung", DateTimeOffset.Now.AddMinutes(-1), "## Kurz", Seed.Section(Track.Me, 0, "Guten Morgen"));
        using var app = AppDriver.Launch(profile);

        Type(app, "gibtsnicht");

        WaitFor(app, "SearchNoResults", "Keine Treffer für ‚gibtsnicht‘.");
    }
}
