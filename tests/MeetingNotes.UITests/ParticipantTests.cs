using System.Diagnostics;
using System.Text.Json;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;
using MeetingNotes.TestSupport;
using MeetingNotes.UITests.Support;

namespace MeetingNotes.UITests;

[TestClass]
public sealed class ParticipantTests
{
    private const string Transcriptions = "/v1/audio/transcriptions";

    [TestMethod]
    public void TeamsParticipantsAndSpeakerSuggestionAreShownConfirmedAndKept()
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
        TeamsFile.Write(profile, inMeeting: true, ["Anna Beispiel", "Ben Test"], "Anna Beispiel");
        using var app = AppDriver.Launch(profile, new Dictionary<string, string>
        {
            ["MEETINGNOTES_AUDIO_FILES"] = audio.Folder,
            ["MEETINGNOTES_TARGET_PROCESS"] = Process.GetCurrentProcess().ProcessName,
            ["MEETINGNOTES_OPENAI_BASEURL"] = stub.BaseUrl,
        });

        app.Element("StartRecordingButton").Click();

        var list = app.Element("ParticipantsList");
        Assert.IsTrue(Retry.WhileFalse(() => list.FindFirstDescendant(cf => cf.ByName("Anna Beispiel")) is not null && list.FindFirstDescendant(cf => cf.ByName("Ben Test")) is not null, TimeSpan.FromSeconds(10)).Success);
        var line = Retry.WhileNull(() => app.Element("LiveTranscript").FindFirstDescendant(cf => cf.ByName(Sentence)), TimeSpan.FromSeconds(20)).Result;
        Assert.IsNotNull(line, "The sentence did not appear in the live transcript.");
        var id = line.AutomationId["Segment_".Length..];
        Assert.AreEqual("Anna Beispiel?", app.Element($"SegmentSpeaker_{id}").Name);

        app.Element($"ConfirmSpeaker_{id}").Click();

        Assert.IsTrue(Retry.WhileFalse(() => app.Element($"SegmentSpeaker_{id}").Name == "Anna Beispiel", TimeSpan.FromSeconds(5)).Success);
        app.Element("StopRecordingButton").Click();

        Assert.AreEqual("Teilnehmer: Anna Beispiel, Ben Test", app.Element("ParticipantsSummary").Name);
        var transcript = app.Element("TranscriptList");
        Assert.IsNotNull(Retry.WhileNull(() => transcript.FindFirstDescendant(cf => cf.ByName(Sentence)), TimeSpan.FromSeconds(20)).Result);
        Assert.AreEqual("Anna Beispiel", app.Element($"SegmentSpeaker_{id}").Name);
        app.Element("PeopleButton").Click();
        Assert.IsNotNull(Retry.WhileNull(() => app.Element("PeopleList").FindFirstDescendant(cf => cf.ByName("Anna Beispiel")), TimeSpan.FromSeconds(5)).Result);
    }

    [TestMethod]
    public void ParticipantsOfAMeetingAreAddedAndRemovedByHand()
    {
        using var profile = TestProfile.Create();
        Seed.Done(profile, "Planung", DateTimeOffset.Now.AddMinutes(-1), "## Kurz", Seed.Section(MeetingNotes.Core.Model.Track.Others, 1000, "Hallo"));
        using var app = AppDriver.Launch(profile);

        Assert.AreEqual("Teilnehmer: keine", app.Element("ParticipantsSummary").Name);
        app.Element("EditParticipantsButton").Click();
        app.Element("ParticipantNameBox").Click();
        Keyboard.Type("Clara");
        Keyboard.Type(VirtualKeyShort.ENTER);

        Assert.IsTrue(Retry.WhileFalse(() => app.Element("ParticipantsSummary").Name == "Teilnehmer: Clara", TimeSpan.FromSeconds(5)).Success);

        app.Element("RemoveParticipant_Clara").Click();

        Assert.IsTrue(Retry.WhileFalse(() => app.Element("ParticipantsSummary").Name == "Teilnehmer: keine", TimeSpan.FromSeconds(5)).Success);
    }

    [TestMethod]
    public void DuplicateNameShowsItsErrorInsideTheWindowWithoutScrolling()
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
        app.Element("ParticipantNameBox").Click();
        Keyboard.Type("Clara");
        Keyboard.Type(VirtualKeyShort.ENTER);
        Assert.IsNotNull(Retry.WhileNull(() => app.Element("ParticipantsList").FindFirstDescendant(cf => cf.ByName("Clara")), TimeSpan.FromSeconds(5)).Result);

        app.Element("ParticipantNameBox").Click();
        Keyboard.Type("Clara");
        Keyboard.Type(VirtualKeyShort.ENTER);

        var error = app.Element("ParticipantNameError");
        Assert.IsTrue(Retry.WhileFalse(() => !error.IsOffscreen && app.Window.BoundingRectangle.Contains(error.BoundingRectangle), TimeSpan.FromSeconds(5)).Success, "The error is outside the visible area.");
    }
}
