using System.Diagnostics;
using System.Text.Json;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Model;
using MeetingNotes.TestSupport;
using MeetingNotes.UITests.Support;
using Microsoft.Data.Sqlite;

namespace MeetingNotes.UITests;

[TestClass]
public sealed class RecordingTests
{
    [TestMethod]
    public void RecordsWithTitleAndNoticeAndSavesMeeting()
    {
        using var profile = TestProfile.Create();
        using var audio = TestProfile.Create();
        TestAudio.WriteWav(Path.Combine(audio.Folder, "me.wav"), (440, 8));
        TestAudio.WriteWav(Path.Combine(audio.Folder, "others.wav"), (1000, 8));
        using var app = AppDriver.Launch(profile, new Dictionary<string, string>
        {
            ["MEETINGNOTES_AUDIO_FILES"] = audio.Folder,
            ["MEETINGNOTES_TARGET_PROCESS"] = Process.GetCurrentProcess().ProcessName,
        });

        // Click next to the label, on the edge of the button.
        var start = app.Element("StartRecordingButton");
        var bounds = start.BoundingRectangle;
        Mouse.Click(new System.Drawing.Point(bounds.Left + 4, bounds.Top + (bounds.Height / 2)));

        app.Element("StopRecordingButton");
        Thread.Sleep(3000);
        StringAssert.Matches(app.Element("RecordingElapsed").Name, new System.Text.RegularExpressions.Regex("^00:00:0[2-9]$"));
        Assert.IsGreaterThan(0, app.Element("LevelMe").AsProgressBar().Value);

        app.Element("CopyConsentButton").Click();
        Assert.AreEqual(SettingsDefaults.ConsentText, UiActions.ReadClipboard());

        app.Element("EditTitleButton").Click();
        var box = app.Element("TitleTextBox").AsTextBox();
        box.Focus();
        box.Text = "E2E-Meeting";
        Keyboard.Type(FlaUI.Core.WindowsAPI.VirtualKeyShort.ENTER);
        Assert.AreEqual("E2E-Meeting", app.Element("RecordingTitle").Name);

        app.Element("StopRecordingButton").Click();
        app.Element("StartRecordingButton");

        // Processing starts at once, so the status and the files depend on how far it got.
        Assert.AreEqual("E2E-Meeting", app.Element("MeetingTitle").Name);
        var meeting = Assert.ContainsSingle(UiActions.Meetings(profile));
        Assert.AreEqual("E2E-Meeting", meeting.Title);
        Assert.AreNotEqual(MeetingStatus.Recording, meeting.Status);
        Assert.IsGreaterThanOrEqualTo(2000, meeting.DurationMs);
        Assert.IsTrue(UiActions.HasAudio(Path.Combine(profile.Folder, "audio", meeting.Id.ToString())));
    }

    [TestMethod]
    public void SecondRecordingStartsWithAnEmptyLiveTranscript()
    {
        const string Sentence = "Guten Tag zusammen.";
        using var profile = TestProfile.Create();
        profile.StoreStubKey();
        using var audio = TestProfile.Create();
        using var stub = new OpenAiStub();
        TestAudio.WriteWav(Path.Combine(audio.Folder, "me.wav"), (0, 30));
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Assets", "sprache-de.wav"), Path.Combine(audio.Folder, "others.wav"));
        stub.Enqueue(Transcriptions, 200, JsonSerializer.Serialize(new { text = Sentence }));
        stub.Enqueue(Transcriptions, 200, JsonSerializer.Serialize(new { text = "Bis gleich." }));
        using var app = AppDriver.Launch(profile, new Dictionary<string, string>
        {
            ["MEETINGNOTES_AUDIO_FILES"] = audio.Folder,
            ["MEETINGNOTES_TARGET_PROCESS"] = Process.GetCurrentProcess().ProcessName,
            ["MEETINGNOTES_OPENAI_BASEURL"] = stub.BaseUrl,
        });
        app.Element("StartRecordingButton").Click();
        Assert.IsNotNull(FlaUI.Core.Tools.Retry.WhileNull(() => app.Element("LiveTranscript").FindFirstDescendant(cf => cf.ByName(Sentence)), TimeSpan.FromSeconds(20)).Result);
        app.Element("StopRecordingButton").Click();
        app.Element("MeetingTitle");

        app.Element("StartRecordingButton").Click();

        app.Element("LiveTranscriptEmpty");
        app.Element("StopRecordingButton").Click();
        app.Element("MeetingTitle");
        Assert.HasCount(2, UiActions.Meetings(profile));
    }

    [TestMethod]
    public void MissingTeamsShowsDialogAndCancelRecordsNothing()
    {
        using var profile = TestProfile.Create();
        using var app = AppDriver.Launch(profile, new Dictionary<string, string>
        {
            ["MEETINGNOTES_TARGET_PROCESS"] = "gibt-es-nicht",
        });

        app.Element("StartRecordingButton").Click();

        app.Element("TeamsNotFoundDialog");
        app.Window.FindFirstDescendant(cf => cf.ByName("Abbrechen"))!.AsButton().Click();
        Retry(() => app.Window.FindFirstDescendant(cf => cf.ByAutomationId("TeamsNotFoundDialog")) is null);
        Assert.IsNull(app.Window.FindFirstDescendant(cf => cf.ByAutomationId("StopRecordingButton")));
        Assert.IsEmpty(UiActions.Meetings(profile));
    }

    [TestMethod]
    public void LiveTranscriptShowsTheFinishedSentenceDuringTheRecordingAndInTheMeeting()
    {
        const string Sentence = "Guten Tag zusammen.";
        using var profile = TestProfile.Create();
        profile.StoreStubKey();
        using var audio = TestProfile.Create();
        using var stub = new OpenAiStub();
        TestAudio.WriteWav(Path.Combine(audio.Folder, "me.wav"), (0, 30));
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Assets", "sprache-de.wav"), Path.Combine(audio.Folder, "others.wav"));
        stub.Enqueue(Transcriptions, 200, JsonSerializer.Serialize(new { text = Sentence }));
        stub.Enqueue(Transcriptions, 200, JsonSerializer.Serialize(new { text = "Bis gleich." }));
        stub.Enqueue(
            "/v1/responses", 200, JsonSerializer.Serialize(new { output = new[] { new { type = "message", content = new[] { new { type = "output_text", text = "## Kurz" } } } } }));
        using var app = AppDriver.Launch(profile, new Dictionary<string, string>
        {
            ["MEETINGNOTES_AUDIO_FILES"] = audio.Folder,
            ["MEETINGNOTES_TARGET_PROCESS"] = Process.GetCurrentProcess().ProcessName,
            ["MEETINGNOTES_OPENAI_BASEURL"] = stub.BaseUrl,
        });

        app.Element("StartRecordingButton").Click();
        var live = app.Element("LiveTranscript");
        var line = FlaUI.Core.Tools.Retry.WhileNull(() => live.FindFirstDescendant(cf => cf.ByName(Sentence)), TimeSpan.FromSeconds(20)).Result;

        Assert.IsNotNull(line, "The sentence did not appear in the live transcript.");
        var segmentId = line.AutomationId["Segment_".Length..];
        Assert.AreEqual("Sprecher 1", app.Element($"SegmentSpeaker_{segmentId}").Name);
        app.Element("RecordingElapsed");

        app.Element("StopRecordingButton").Click();

        var transcript = app.Element("TranscriptList");
        Assert.IsNotNull(FlaUI.Core.Tools.Retry.WhileNull(() => transcript.FindFirstDescendant(cf => cf.ByName(Sentence)), TimeSpan.FromSeconds(20)).Result);
        // Every section went to the stub once: the live one is not sent again after the stop.
        var meeting = Assert.ContainsSingle(UiActions.Meetings(profile));
        Assert.HasCount(UiActions.SectionIds(profile, meeting.Id).Count, stub.Requests.Where(request => request.Path == Transcriptions));
    }

    [TestMethod]
    public void SpeakerOfALiveSectionGetsANameThatTheMeetingKeeps()
    {
        const string Sentence = "Guten Tag zusammen.";
        using var profile = TestProfile.Create();
        profile.StoreStubKey();
        using var audio = TestProfile.Create();
        using var stub = new OpenAiStub();
        TestAudio.WriteWav(Path.Combine(audio.Folder, "me.wav"), (0, 30));
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Assets", "sprache-de.wav"), Path.Combine(audio.Folder, "others.wav"));
        stub.Enqueue(Transcriptions, 200, JsonSerializer.Serialize(new { text = Sentence }));
        stub.Enqueue(Transcriptions, 200, JsonSerializer.Serialize(new { text = "Bis gleich." }));
        stub.Enqueue(
            "/v1/responses", 200, JsonSerializer.Serialize(new { output = new[] { new { type = "message", content = new[] { new { type = "output_text", text = "## Kurz" } } } } }));
        using var app = AppDriver.Launch(profile, new Dictionary<string, string>
        {
            ["MEETINGNOTES_AUDIO_FILES"] = audio.Folder,
            ["MEETINGNOTES_TARGET_PROCESS"] = Process.GetCurrentProcess().ProcessName,
            ["MEETINGNOTES_OPENAI_BASEURL"] = stub.BaseUrl,
        });

        app.Element("StartRecordingButton").Click();
        var line = FlaUI.Core.Tools.Retry.WhileNull(() => app.Element("LiveTranscript").FindFirstDescendant(cf => cf.ByName(Sentence)), TimeSpan.FromSeconds(20)).Result;
        Assert.IsNotNull(line, "The sentence did not appear in the live transcript.");
        var speaker = $"SegmentSpeaker_{line.AutomationId["Segment_".Length..]}";
        UiActions.ScrollAndClick(app.Element(speaker));
        app.Element("SpeakerNameBox");
        Keyboard.Type("Anna Beispiel");
        Keyboard.Type(FlaUI.Core.WindowsAPI.VirtualKeyShort.ENTER);

        Retry(() => app.Element(speaker).Name == "Anna Beispiel");

        app.Element("StopRecordingButton").Click();

        var transcript = app.Element("TranscriptList");
        Assert.IsNotNull(FlaUI.Core.Tools.Retry.WhileNull(() => transcript.FindFirstDescendant(cf => cf.ByName(Sentence)), TimeSpan.FromSeconds(20)).Result);
        Assert.AreEqual("Anna Beispiel", app.Element(speaker).Name);
    }

    private const string Transcriptions = "/v1/audio/transcriptions";

    private static void Retry(Func<bool> condition) =>
        Assert.IsTrue(FlaUI.Core.Tools.Retry.WhileFalse(condition, TimeSpan.FromSeconds(5)).Success);

    [TestMethod]
    public void NarrowWindowStacksTheCardsAndTheTranscriptInOneScrollingPage()
    {
        using var profile = TestProfile.Create();
        using var audio = TestProfile.Create();
        TestAudio.WriteWav(Path.Combine(audio.Folder, "me.wav"), (440, 20));
        TestAudio.WriteWav(Path.Combine(audio.Folder, "others.wav"), (1000, 20));
        using var app = AppDriver.Launch(profile, new Dictionary<string, string>
        {
            ["MEETINGNOTES_AUDIO_FILES"] = audio.Folder,
            ["MEETINGNOTES_TARGET_PROCESS"] = Process.GetCurrentProcess().ProcessName,
        });
        app.Element("StartRecordingButton").Click();
        app.Window.Patterns.Transform.Pattern.Resize(900, 860);

        // Nothing is cut off by a small scroll area of its own: the one that scrolls the cards is as high as the window.
        var scroller = FlaUI.Core.Tools.Retry.WhileNull(() => ScrollableAncestor(app.Element("LevelOthers")), TimeSpan.FromSeconds(5)).Result;
        Assert.IsNotNull(scroller, "No scrolling area holds the cards.");
        Assert.IsGreaterThanOrEqualTo(600, scroller.BoundingRectangle.Height, "The cards scroll in a small area of their own.");
        app.Element("ParticipantNameBox").Patterns.ScrollItem.Pattern.ScrollIntoView();
        Assert.IsTrue(InsideWindow(app, "ParticipantNameBox"));
        app.Element("LiveTranscriptEmpty").Patterns.ScrollItem.Pattern.ScrollIntoView();
        Assert.IsTrue(InsideWindow(app, "LiveTranscriptEmpty"));
    }

    [TestMethod]
    public void WideWindowShowsTheTranscriptBesideTheCards()
    {
        using var profile = TestProfile.Create();
        using var audio = TestProfile.Create();
        TestAudio.WriteWav(Path.Combine(audio.Folder, "me.wav"), (440, 20));
        TestAudio.WriteWav(Path.Combine(audio.Folder, "others.wav"), (1000, 20));
        using var app = AppDriver.Launch(profile, new Dictionary<string, string>
        {
            ["MEETINGNOTES_AUDIO_FILES"] = audio.Folder,
            ["MEETINGNOTES_TARGET_PROCESS"] = Process.GetCurrentProcess().ProcessName,
        });

        app.Element("StartRecordingButton").Click();

        Retry(() => app.Element("LiveTranscriptEmpty").BoundingRectangle.Left > app.Element("LevelOthers").BoundingRectangle.Right);
        Assert.IsTrue(InsideWindow(app, "LiveTranscriptEmpty"));
        app.Element("StopRecordingButton").Click();
        app.Element("MeetingTitle");
    }

    [TestMethod]
    public void MutingInTeamsPausesTheOwnTrackAndSaysSo()
    {
        using var profile = TestProfile.Create();
        using var audio = TestProfile.Create();
        TestAudio.WriteWav(Path.Combine(audio.Folder, "me.wav"), (440, 30));
        TestAudio.WriteWav(Path.Combine(audio.Folder, "others.wav"), (0, 30));
        TeamsFile.Write(profile, inMeeting: true, microphoneMuted: true);
        using var app = AppDriver.Launch(profile, new Dictionary<string, string>
        {
            ["MEETINGNOTES_AUDIO_FILES"] = audio.Folder,
            ["MEETINGNOTES_TARGET_PROCESS"] = Process.GetCurrentProcess().ProcessName,
        });

        app.Element("StartRecordingButton").Click();

        // In sight without scrolling, also in a narrow window beside Teams.
        Assert.IsTrue(InsideWindow(app, "MicrophoneMutedInfoBar"), "The muted note lies outside the window.");
        Thread.Sleep(1000);
        Assert.AreEqual(0, app.Element("LevelMe").AsProgressBar().Value);

        TeamsFile.Write(profile, inMeeting: true, microphoneMuted: false);

        Assert.IsTrue(FlaUI.Core.Tools.Retry.WhileFalse(() => app.Element("LevelMe").AsProgressBar().Value > 0, TimeSpan.FromSeconds(10)).Success, "The own track stays silent.");
        Retry(() => app.Window.FindFirstDescendant(cf => cf.ByAutomationId("MicrophoneMutedInfoBar")) is null);
        app.Element("StopRecordingButton").Click();
        app.Element("MeetingTitle");
    }

    [TestMethod]
    [DataRow(1360)]
    [DataRow(900)]
    public void LiveTranscriptFollowsTheNewestLine(int windowWidth)
    {
        using var profile = TestProfile.Create();
        profile.StoreStubKey();
        using var audio = TestProfile.Create();
        using var stub = new OpenAiStub();
        var speech = Path.Combine(AppContext.BaseDirectory, "Assets", "sprache-de.wav");
        // Many short lines as in a meeting; the pause after each speech closes its last section while the recording runs.
        TestAudio.WriteRepeated(speech, Path.Combine(audio.Folder, "me.wav"), 4, 2);
        TestAudio.WriteRepeated(speech, Path.Combine(audio.Folder, "others.wav"), 4, 2);
        for (var number = 1; number <= 20; number++)
        {
            stub.Enqueue(Transcriptions, 200, JsonSerializer.Serialize(new { text = $"Satz {number}: Wir besprechen die nächsten Schritte." }));
        }

        using var app = AppDriver.Launch(profile, new Dictionary<string, string>
        {
            ["MEETINGNOTES_AUDIO_FILES"] = audio.Folder,
            ["MEETINGNOTES_TARGET_PROCESS"] = Process.GetCurrentProcess().ProcessName,
            ["MEETINGNOTES_OPENAI_BASEURL"] = stub.BaseUrl,
        });

        app.Element("StartRecordingButton").Click();
        app.Window.Patterns.Transform.Pattern.Resize(windowWidth, 860);

        // Lines far above the visible part are not realized, so the stub tells when the transcript has overflowed.
        Assert.IsTrue(
            FlaUI.Core.Tools.Retry.WhileFalse(() => stub.Requests.Count(request => request.Path == Transcriptions) >= 12, TimeSpan.FromSeconds(60)).Success,
            $"Too few sections were transcribed: {stub.Requests.Count(request => request.Path == Transcriptions)}.");
        var live = app.Element("LiveTranscript");
        // Also in a narrow window beside Teams, the newest lines are in sight without scrolling the page.
        Assert.IsTrue(app.Window.BoundingRectangle.Contains(live.BoundingRectangle), "The live transcript lies outside the window.");
        var scroll = live.Patterns.Scroll.Pattern;
        Assert.IsTrue(
            FlaUI.Core.Tools.Retry.WhileFalse(() => scroll.VerticalScrollPercent.Value >= 99, TimeSpan.FromSeconds(5)).Success,
            $"The live transcript stays at {scroll.VerticalScrollPercent.Value:0} % instead of the end.");
        app.Element("StopRecordingButton").Click();
        app.Element("MeetingTitle");
    }

    // Scrolling into view is animated, so the place is only right a moment later.
    private static bool InsideWindow(AppDriver app, string automationId) => FlaUI.Core.Tools.Retry.WhileFalse(
        () => app.Window.BoundingRectangle.Contains(app.Element(automationId).BoundingRectangle), TimeSpan.FromSeconds(5)).Success;

    private static AutomationElement? ScrollableAncestor(AutomationElement element)
    {
        for (var parent = element.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent.Patterns.Scroll.PatternOrDefault is { VerticallyScrollable.ValueOrDefault: true })
            {
                return parent;
            }
        }

        return null;
    }
}
