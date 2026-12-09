using System.Globalization;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using MeetingAssist.Core.Model;
using MeetingAssist.TestSupport;
using MeetingAssist.UITests.Support;

namespace MeetingAssist.UITests;

[TestClass]
public sealed class AudioTests
{
    private static readonly DateTimeOffset Started = DateTimeOffset.Now.AddMinutes(-1);

    private static TimeSpan PositionOf(AppDriver app) =>
        TimeSpan.Parse(app.Element("AudioPosition").Name.Split(" / ")[0], CultureInfo.InvariantCulture);

    [TestMethod]
    public void PlaysFromTheClickedSectionAndPauses()
    {
        using var profile = TestProfile.Create();
        profile.StoreStubKey();
        var meeting = Seed.Done(profile, "Wochenplanung", Started, "## Kurz", Seed.Section(Track.Me, 1000, "Guten Morgen"), Seed.Section(Track.Others, 5000, "Hallo zusammen"));
        Seed.Audio(profile, meeting);
        var ids = UiActions.SectionIds(profile, meeting);
        using var app = AppDriver.Launch(profile);
        var expected = Started.AddHours(1).AddDays(30).LocalDateTime.ToString("d. MMMM yyyy", CultureInfo.GetCultureInfo("de-DE"));

        Assert.AreEqual($"Audio wird am {expected} gelöscht", app.Element("AudioDeleteInfo").Name);
        app.Element($"Segment_{ids[1]}").FindFirstDescendant(cf => cf.ByName("Hallo zusammen"))!.Click();
        app.Element($"PlaySegment_{ids[1]}").Click();
        Thread.Sleep(TimeSpan.FromSeconds(2));

        Assert.IsGreaterThanOrEqualTo(TimeSpan.FromSeconds(5), PositionOf(app));
        Assert.AreEqual("Pause", app.Element("PlayPauseButton").Name);
        app.Element("PlayPauseButton").Click();
        Assert.IsTrue(Retry.WhileFalse(() => app.Element("PlayPauseButton").Name == "Wiedergabe", TimeSpan.FromSeconds(5)).Success);
        var paused = PositionOf(app);
        Thread.Sleep(TimeSpan.FromSeconds(1));
        Assert.AreEqual(paused, PositionOf(app));
    }

    [TestMethod]
    public void PositionSliderKeepsAUsableWidthNextToTheDeleteInfo()
    {
        using var profile = TestProfile.Create();
        var meeting = Seed.Done(profile, "Wochenplanung", Started, "## Kurz", Seed.Section(Track.Me, 1000, "Guten Morgen"));
        Seed.Audio(profile, meeting);
        using var app = AppDriver.Launch(profile);

        Assert.IsGreaterThanOrEqualTo(120, app.Element("AudioSlider").BoundingRectangle.Width);
    }

    [TestMethod]
    public void DeleteInfoIsNotClippedByTheAudioBar()
    {
        using var profile = TestProfile.Create();
        var meeting = Seed.Done(profile, "Wochenplanung", Started, "## Kurz", Seed.Section(Track.Me, 1000, "Guten Morgen"));
        Seed.Audio(profile, meeting);
        using var app = AppDriver.Launch(profile);

        using var image = FlaUI.Core.Capturing.Capture.Element(app.Element("AudioDeleteInfo")).Bitmap;
        var background = image.GetPixel(0, 0);
        var lastColumn = Enumerable.Range(0, image.Height).Select(y => image.GetPixel(image.Width - 1, y));

        Assert.IsTrue(lastColumn.All(p => p == background), "Der Löschhinweis ist am rechten Rand abgeschnitten.");
    }

    [TestMethod]
    public void DraggingOverASectionTextSelectsItWithoutPlayingIt()
    {
        using var profile = TestProfile.Create();
        profile.StoreStubKey();
        var meeting = Seed.Done(profile, "Wochenplanung", Started, "## Kurz", Seed.Section(Track.Me, 1000, "Guten Morgen zusammen"));
        Seed.Audio(profile, meeting);
        var ids = UiActions.SectionIds(profile, meeting);
        using var app = AppDriver.Launch(profile);

        var text = app.Element($"Segment_{ids[0]}").FindFirstDescendant(cf => cf.ByName("Guten Morgen zusammen"))!;
        var area = text.BoundingRectangle;
        var y = area.Top + area.Height / 2;
        Mouse.MoveTo(new System.Drawing.Point(area.Left + 2, y));
        Mouse.Down(MouseButton.Left);
        Mouse.MoveTo(new System.Drawing.Point(area.Left + 60, y));
        Mouse.Up(MouseButton.Left);
        Thread.Sleep(TimeSpan.FromSeconds(1));

        Assert.IsNotEmpty(text.Patterns.Text.Pattern.GetSelection());
        Assert.AreEqual("Wiedergabe", app.Element("PlayPauseButton").Name);
    }

    [TestMethod]
    public void DeletedAudioOnlyShowsTheDateAndOffersNoPlayback()
    {
        using var profile = TestProfile.Create();
        profile.StoreStubKey();
        var meeting = Seed.Done(profile, "Wochenplanung", Started, "## Kurz", Seed.Section(Track.Me, 1000, "Guten Morgen"));
        var deleted = DateTimeOffset.Now.AddDays(-2);
        Seed.AudioDeleted(profile, meeting, deleted);
        var ids = UiActions.SectionIds(profile, meeting);
        using var app = AppDriver.Launch(profile);

        Assert.AreEqual($"Das Audio wurde am {deleted.LocalDateTime.ToString("d. MMMM yyyy", CultureInfo.GetCultureInfo("de-DE"))} gelöscht.", app.Element("AudioDeleteInfo").Name);
        app.Element($"Segment_{ids[0]}").FindFirstDescendant(cf => cf.ByName("Guten Morgen"))!.Click();
        Thread.Sleep(TimeSpan.FromSeconds(1));

        Assert.IsNull(app.Window.FindFirstDescendant(cf => cf.ByAutomationId($"PlaySegment_{ids[0]}")));
        Assert.IsNull(app.Window.FindFirstDescendant(cf => cf.ByAutomationId("PlayPauseButton")));
    }
}
