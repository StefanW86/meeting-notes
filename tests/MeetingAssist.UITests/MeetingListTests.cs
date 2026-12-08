using System.Text.Json;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using MeetingAssist.Core.Model;
using MeetingAssist.TestSupport;
using MeetingAssist.UITests.Support;

namespace MeetingAssist.UITests;

[TestClass]
public sealed class MeetingListTests
{
    private static readonly DateTimeOffset Today = DateTimeOffset.Now.AddMinutes(-1);

    [TestMethod]
    public void OpensFinishedAndFailedMeetingsAndRetriesTheFailedOne()
    {
        using var profile = TestProfile.Create();
        profile.StoreStubKey();
        using var stub = new OpenAiStub();
        var done = Seed.Done(profile, "Wochenplanung", Today, "## Kurzfassung\n\nWir planen die Woche.", Seed.Section(Track.Others, 5000, "Hallo zusammen"), Seed.Section(Track.Me, 1000, "Guten Morgen"));
        var lastWeek = Seed.Done(profile, "Rückblick", DateTimeOffset.Now.AddDays(-10), "## Rückblick", Seed.Section(Track.Me, 0, "Text"));
        var failed = Seed.Failed(
            profile, "Fehlgeschlagen-Meeting", DateTimeOffset.Now.AddDays(-2),
            Seed.Section(Track.Me, 0, "a"), Seed.Section(Track.Others, 1000, "b"), Seed.Section(Track.Me, 2000, "c"), Seed.Section(Track.Others, 3000, null), Seed.Section(Track.Me, 4000, null));
        stub.Enqueue("/v1/audio/transcriptions", 200, JsonSerializer.Serialize(new { text = "d" }));
        stub.Enqueue("/v1/audio/transcriptions", 200, JsonSerializer.Serialize(new { text = "e" }));
        stub.Enqueue(
            "/v1/responses", 200, JsonSerializer.Serialize(new { output = new[] { new { type = "message", content = new[] { new { type = "output_text", text = "## Neu" } } } } }));
        using var app = AppDriver.Launch(profile, new Dictionary<string, string> { ["MEETINGASSIST_OPENAI_BASEURL"] = stub.BaseUrl });

        // Click in the row, right of the title.
        var row = app.Element($"MeetingItem_{done}").BoundingRectangle;
        Mouse.Click(new System.Drawing.Point(row.Right - 8, row.Top + (row.Height / 2)));

        Assert.AreEqual("Wochenplanung", app.Element("MeetingTitle").Name);
        app.Element("MeetingDate");
        app.Element("SummaryView");
        var ids = SectionIds(profile, done);
        Assert.IsLessThan(app.Element($"Segment_{ids[1]}").BoundingRectangle.Top, app.Element($"Segment_{ids[0]}").BoundingRectangle.Top);
        Assert.AreEqual("Ich", app.Element($"SegmentSpeaker_{ids[0]}").Name);
        Assert.AreEqual("Andere", app.Element($"SegmentSpeaker_{ids[1]}").Name);
        app.Element($"MeetingItem_{lastWeek}");
        app.Element($"MeetingStatus_{failed}");

        app.Element($"MeetingItem_{failed}").Click();
        app.Element("FailedInfoBar");
        app.Element("ProcessingView");
        Assert.IsNotNull(app.Window.FindFirstDescendant(cf => cf.ByText("OpenAI war nicht erreichbar.")));
        ClickWhenSettled(app.Element("RetryNowButton"));

        app.Element("SummaryView");
        Assert.AreEqual("Fehlgeschlagen-Meeting", app.Element("MeetingTitle").Name);
        Assert.IsTrue(Retry.WhileTrue(() => app.Window.FindFirstDescendant(cf => cf.ByAutomationId($"MeetingStatus_{failed}")) is not null, TimeSpan.FromSeconds(10)).Success);
    }

    [TestMethod]
    public void EmptyProfileWithoutKeyShowsHintsAndOpensSettings()
    {
        using var profile = TestProfile.Create();
        using var app = AppDriver.Launch(profile);

        app.Element("EmptyState");
        app.Element("MissingKeyInfoBar");
        app.Element("OpenSettingsFromInfoBar").Click();

        app.Element("SettingsPage");
    }

    [TestMethod]
    public void RenamesAndDeletesAMeeting()
    {
        using var profile = TestProfile.Create();
        profile.StoreStubKey();
        var newer = Seed.Done(profile, "Neu", Today, "## A", Seed.Section(Track.Me, 0, "Text"));
        var older = Seed.Done(profile, "Alt", DateTimeOffset.Now.AddDays(-10), "## B", Seed.Section(Track.Me, 0, "Text"));
        using var app = AppDriver.Launch(profile);

        app.Element("EditTitleButton").Click();
        var box = app.Element("TitleTextBox").AsTextBox();
        box.Focus();
        box.Text = "Umbenannt";
        Keyboard.Type(FlaUI.Core.WindowsAPI.VirtualKeyShort.ENTER);
        Assert.AreEqual("Umbenannt", app.Element("MeetingTitle").Name);
        Assert.IsTrue(Retry.WhileFalse(() => app.Element($"MeetingItem_{newer}").FindFirstDescendant(cf => cf.ByText("Umbenannt")) is not null, TimeSpan.FromSeconds(5)).Success);

        app.Element("MoreActionsButton").Click();
        app.Element("DeleteMeetingItem").Click();
        app.Element("ConfirmDeleteDialog");
        app.Window.FindFirstDescendant(cf => cf.ByName("Löschen"))!.AsButton().Click();

        Assert.IsTrue(Retry.WhileTrue(() => app.Window.FindFirstDescendant(cf => cf.ByAutomationId($"MeetingItem_{newer}")) is not null, TimeSpan.FromSeconds(5)).Success);
        Assert.AreEqual("Alt", app.Element("MeetingTitle").Name);
        app.Element($"MeetingItem_{older}");
    }

    /// <summary>The page slides in for about 300 ms after the element appears; a click during that, or right before it starts, lands beside the button.</summary>
    private static void ClickWhenSettled(AutomationElement element)
    {
        var interval = TimeSpan.FromMilliseconds(500);
        var deadline = DateTime.UtcNow.AddSeconds(10);
        var previous = element.BoundingRectangle;
        while (true)
        {
            Thread.Sleep(interval);
            var current = element.BoundingRectangle;
            if (current == previous)
            {
                break;
            }

            Assert.IsLessThan(deadline, DateTime.UtcNow, "The element keeps moving.");
            previous = current;
        }

        element.Click();
    }

    /// <summary>The ids of the sections in time order.</summary>
    private static IReadOnlyList<long> SectionIds(TestProfile profile, long meetingId)
    {
        try
        {
            return new MeetingAssist.Core.Data.SegmentRepository(new MeetingAssist.Core.Data.Database(profile.Folder)).GetByMeeting(meetingId).Select(segment => segment.Id).ToList();
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        }
    }
}
