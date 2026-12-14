using System.Text.Json;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;
using MeetingNotes.Core.Model;
using MeetingNotes.TestSupport;
using MeetingNotes.UITests.Support;

namespace MeetingNotes.UITests;

[TestClass]
public sealed class MeetingEditTests
{
    private const string Summary = "## Kurzfassung\n\nWir planen die Woche.";

    private static readonly DateTimeOffset Today = DateTimeOffset.Now.AddMinutes(-1);

    private static Dictionary<string, string> Env(OpenAiStub stub) => new() { ["MEETINGNOTES_OPENAI_BASEURL"] = stub.BaseUrl };

    [TestMethod]
    public void CorrectsTheTranscriptKeepsItAfterRestartAndRegeneratesTheSummaryFromIt()
    {
        using var profile = TestProfile.Create();
        profile.StoreStubKey();
        using var stub = new OpenAiStub();
        var meeting = Seed.Done(profile, "Wochenplanung", Today, Summary, Seed.Section(Track.Me, 1000, "Guten Morgen"), Seed.Section(Track.Others, 5000, "Hallo zusammen"));
        var ids = UiActions.SectionIds(profile, meeting);

        using (var app = AppDriver.Launch(profile, Env(stub)))
        {
            UiActions.ClickWhenSettled(app.Element("EditTranscriptButton"));
            var editor = app.Element($"SegmentEditor_{ids[1]}");
            editor.Click();
            Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_A);
            Keyboard.Type("Korrigierter Satz");
            app.Element("SaveTranscriptButton").Click();

            Assert.IsTrue(Retry.WhileFalse(() => app.Element($"Segment_{ids[1]}").Name == "Korrigierter Satz", TimeSpan.FromSeconds(5)).Success);
        }

        using (var app = AppDriver.Launch(profile, Env(stub)))
        {
            Assert.AreEqual("Korrigierter Satz", app.Element($"Segment_{ids[1]}").Name);
            stub.Enqueue(
                "/v1/responses", 200, JsonSerializer.Serialize(new { output = new[] { new { type = "message", content = new[] { new { type = "output_text", text = "## Kurzfassung\nNeu" } } } } }));

            UiActions.ClickWhenSettled(app.Element("RegenerateSummaryButton"));

            Assert.IsTrue(Retry.WhileFalse(() => app.Element("SummaryView").FindAllDescendants().Any(e => e.Properties.Name.ValueOrDefault?.Contains("Neu") == true), TimeSpan.FromSeconds(10)).Success);
            var request = Assert.ContainsSingle(stub.Requests.Where(r => r.Path == "/v1/responses"));
            StringAssert.Contains(request.Body, "Korrigierter Satz");
        }
    }

    [TestMethod]
    public void CopiesTheSummaryAsMarkdown()
    {
        using var profile = TestProfile.Create();
        profile.StoreStubKey();
        Seed.Done(profile, "Wochenplanung", Today, Summary, Seed.Section(Track.Me, 1000, "Guten Morgen"));
        using var app = AppDriver.Launch(profile);

        UiActions.ClickWhenSettled(app.Element("CopyButton"));
        app.Element("CopySummaryItem").Click();

        Assert.IsTrue(Retry.WhileFalse(() => UiActions.ReadClipboard().StartsWith(Summary, StringComparison.Ordinal), TimeSpan.FromSeconds(5)).Success);
    }

    [TestMethod]
    public void ShowsPersonNameNumberedSpeakerAndOthersAndCopiesThem()
    {
        using var profile = TestProfile.Create();
        profile.StoreStubKey();
        var meeting = Seed.Done(
            profile, "Wochenplanung", Today, Summary,
            Seed.Section(Track.Others, 1000, "Hallo zusammen"), Seed.Section(Track.Others, 5000, "Guten Tag"), Seed.Section(Track.Others, 9000, "Wer ist da?"));
        Seed.Says(profile, meeting, Seed.Speaker(profile, meeting, Seed.Person(profile, "Anna")), 1000);
        Seed.Says(profile, meeting, Seed.Speaker(profile, meeting), 5000);
        var ids = UiActions.SectionIds(profile, meeting);
        using var app = AppDriver.Launch(profile);

        Assert.AreEqual("Anna", app.Element($"SegmentSpeaker_{ids[0]}").Name);
        Assert.AreEqual("Sprecher 2", app.Element($"SegmentSpeaker_{ids[1]}").Name);
        Assert.AreEqual("Andere", app.Element($"SegmentSpeaker_{ids[2]}").Name);
        UiActions.ClickWhenSettled(app.Element("CopyButton"));
        app.Element("CopyTranscriptItem").Click();

        Assert.IsTrue(
            Retry.WhileFalse(() => UiActions.ReadClipboard() is var text && text.Contains("Anna:", StringComparison.Ordinal) && text.Contains("Sprecher 2:", StringComparison.Ordinal), TimeSpan.FromSeconds(5)).Success);
    }

    [TestMethod]
    public void ChangingTheMeetingWhileEditingAsksBeforeDiscarding()
    {
        using var profile = TestProfile.Create();
        profile.StoreStubKey();
        var newer = Seed.Done(profile, "Neu", Today, Summary, Seed.Section(Track.Me, 1000, "Guten Morgen"));
        var older = Seed.Done(profile, "Alt", DateTimeOffset.Now.AddDays(-10), "## Alt", Seed.Section(Track.Me, 0, "Text"));
        var ids = UiActions.SectionIds(profile, newer);
        using var app = AppDriver.Launch(profile);
        UiActions.ClickWhenSettled(app.Element("EditTranscriptButton"));
        var editor = app.Element($"SegmentEditor_{ids[0]}");
        editor.Click();
        Keyboard.Type(" mehr");

        app.Element($"MeetingItem_{older}").Click();
        app.Element("DiscardChangesDialog");
        app.Window.FindFirstDescendant(cf => cf.ByName("Weiter bearbeiten"))!.AsButton().Click();

        Assert.AreEqual("Neu", app.Element("MeetingTitle").Name);
        app.Element($"SegmentEditor_{ids[0]}");

        app.Element($"MeetingItem_{older}").Click();
        app.Element("DiscardChangesDialog");
        app.Window.FindFirstDescendant(cf => cf.ByName("Verwerfen"))!.AsButton().Click();

        Assert.IsTrue(Retry.WhileFalse(() => app.Element("MeetingTitle").Name == "Alt", TimeSpan.FromSeconds(5)).Success);
    }
}
