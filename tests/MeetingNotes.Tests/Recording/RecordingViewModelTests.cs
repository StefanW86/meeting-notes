using System.Collections.Specialized;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Live;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.OpenAi;
using MeetingNotes.Core.Recording;
using MeetingNotes.Core.Speakers;
using MeetingNotes.Core.Teams;
using MeetingNotes.Tests.Meetings;
using MeetingNotes.Tests.Processing;
using MeetingNotes.Tests.Speakers;
using MeetingNotes.Tests.Teams;
using MeetingNotes.TestSupport;

namespace MeetingNotes.Tests.Recording;

[TestClass]
public sealed class RecordingViewModelTests : MeetingWatcherTestBase
{
    private readonly FakeClipboard clipboard = new();
    private readonly ActiveSpeakerLog speakerLog = new();
    private LiveTranscription live = null!;
    private ParticipantCollector collector = null!;
    private RecordingViewModel viewModel = null!;

    [TestInitialize]
    public void CreateViewModel()
    {
        // Without a key every live transcription fails before it reaches the network.
        var openAi = new OpenAiClient("http://127.0.0.1:9", new MemoryApiKeyStore(), timeout: null);
        live = new LiveTranscription(Service, new MeetingTranscriber(Segments, new FakeSegmenter(), openAi, new SpeakerAssigner(Speakers, Persons, Segments, new FakeEmbedder(), Settings), new SpeakerSuggester(Speakers, speakerLog), ProfileFolder), Time);
        collector = new ParticipantCollector(Service, Watcher, Participants, speakerLog);
        viewModel = NewViewModel();
    }

    [TestMethod]
    public async Task BlankTitleIsRejectedAndNewTitleIsSaved()
    {
        WindowTitle.Titles.Add("Alt | Microsoft Teams");
        await Service.StartAsync();
        var id = Service.Current!.MeetingId;
        viewModel.BeginEditTitleCommand.Execute(null);

        viewModel.TitleEdit = "  ";
        viewModel.CommitTitleCommand.Execute(null);

        Assert.AreEqual("Alt", viewModel.Title);
        Assert.AreEqual("Alt", Meetings.Get(id)!.Title);

        viewModel.TitleEdit = "Neu";
        viewModel.CommitTitleCommand.Execute(null);

        Assert.AreEqual("Neu", viewModel.Title);
        Assert.AreEqual("Neu", Meetings.Get(id)!.Title);
        Assert.IsFalse(viewModel.IsEditingTitle);
    }

    [TestMethod]
    public async Task ViewCreatedAfterStartShowsTheRunningRecording()
    {
        await Service.StartAsync();

        var late = NewViewModel();

        Assert.AreEqual("Meeting vom 08.12.2026, 10:00", late.Title);
        Assert.AreEqual(SettingsDefaults.ConsentText, late.ConsentText);
    }

    [TestMethod]
    public async Task CancelKeepsOldTitle()
    {
        await Service.StartAsync();
        viewModel.BeginEditTitleCommand.Execute(null);
        viewModel.TitleEdit = "Verworfen";

        viewModel.CancelEditTitleCommand.Execute(null);

        Assert.AreEqual("Meeting vom 08.12.2026, 10:00", viewModel.Title);
        Assert.IsFalse(viewModel.IsEditingTitle);
    }

    [TestMethod]
    public async Task FailedOthersTrackShowsTeamsWarningAndRecordingContinues()
    {
        await Service.StartAsync();

        Session.RaiseTrackFailed(Track.Others);

        Assert.IsTrue(viewModel.OthersTrackFailed);
        Assert.IsFalse(viewModel.MeTrackFailed);
        Assert.IsTrue(Service.IsRecording);
    }

    [TestMethod]
    public async Task LevelsAreShownInPercent()
    {
        await Service.StartAsync();

        Session.RaiseLevels(0.5, 0.2);

        Assert.AreEqual(50, viewModel.LevelMe, 0.01);
        Assert.AreEqual(20, viewModel.LevelOthers, 0.01);
    }

    [TestMethod]
    public async Task EndedMeetingShowsTheRemainingTimeEverySecond()
    {
        Watcher.Start();
        await Service.StartAsync();
        Teams.InMeeting = true;
        Time.Advance(TimeSpan.FromSeconds(2));
        Session.RaiseLevels(0, 0);
        Assert.IsFalse(viewModel.IsStopPending);

        Teams.InMeeting = false;
        Time.Advance(TimeSpan.FromSeconds(2));
        Session.RaiseLevels(0, 0);

        Assert.IsTrue(viewModel.IsStopPending);
        Assert.AreEqual("Meeting beendet. Die Aufnahme stoppt in 30 s.", viewModel.StopCountdownText);

        Time.Advance(TimeSpan.FromSeconds(1));
        Session.RaiseLevels(0, 0);

        Assert.AreEqual("Meeting beendet. Die Aufnahme stoppt in 29 s.", viewModel.StopCountdownText);
    }

    [TestMethod]
    public async Task NextRecordingStartsWithoutTheNoticeOfTheEndedMeeting()
    {
        Watcher.Start();
        await Service.StartAsync();
        Teams.InMeeting = true;
        Time.Advance(TimeSpan.FromSeconds(2));
        Teams.InMeeting = false;
        Time.Advance(TimeSpan.FromSeconds(2));
        Session.RaiseLevels(0, 0);
        Assert.IsTrue(viewModel.IsStopPending);
        await Service.StopAsync();

        await Service.StartAsync();

        Assert.IsFalse(viewModel.IsStopPending);
    }

    [TestMethod]
    public async Task ContinueRecordingHidesTheNoticeAndKeepsRecording()
    {
        Watcher.Start();
        await Service.StartAsync();
        Teams.InMeeting = true;
        Time.Advance(TimeSpan.FromSeconds(2));
        Teams.InMeeting = false;
        Time.Advance(TimeSpan.FromSeconds(2));
        Session.RaiseLevels(0, 0);

        viewModel.ContinueRecordingCommand.Execute(null);

        Assert.IsFalse(viewModel.IsStopPending);
        Wait(40);
        Assert.IsTrue(Service.IsRecording);
    }

    [TestMethod]
    public async Task ShowsConsentTextFallbackNoticeAndStartTime()
    {
        Settings.ConsentText = "Bitte zustimmen";
        Session.UsedFallbackMicrophone = true;
        await Service.StartAsync();

        Assert.AreEqual("Bitte zustimmen", viewModel.ConsentText);
        Assert.IsTrue(viewModel.UsedFallbackMicrophone);
        Assert.AreEqual("10:00", viewModel.StartedTime);
        Assert.AreEqual("Standardmikrofon", viewModel.MicrophoneName);
    }

    [TestMethod]
    public async Task CopyingTheNoticeFillsClipboardAndShowsCopiedForTwoSeconds()
    {
        await Service.StartAsync();

        var copying = viewModel.CopyConsentCommand.ExecuteAsync(null);

        Assert.AreEqual(SettingsDefaults.ConsentText, clipboard.Text);
        Assert.IsTrue(viewModel.IsCopied);
        Time.Advance(TimeSpan.FromSeconds(2));
        await copying;
        Assert.IsFalse(viewModel.IsCopied);
    }

    [TestMethod]
    public async Task LiveLinesFollowTheStartTimeWithoutEmptyOnesAndMarkTheOpenOne()
    {
        await Service.StartAsync();
        var id = Service.Current!.MeetingId;
        var audio = new MeetingAudio(ProfileFolder, id);
        TestAudio.WriteWav(audio.Wav(Track.Me), (0, 10));
        TestAudio.WriteWav(audio.Wav(Track.Others), (0, 10));
        Segments.Add(id, [
            new Segment(0, id, Track.Others, 5000, 6000, "Hallo zusammen"),
            new Segment(0, id, Track.Me, 1000, 2000, "Guten Morgen"),
            new Segment(0, id, Track.Me, 3000, 4000, string.Empty),
            new Segment(0, id, Track.Others, 7000, 8000, null)]);

        Time.Advance(TimeSpan.FromSeconds(2));
        await WaitForAsync(() => viewModel.LivePausedText is not null);

        CollectionAssert.AreEqual(
            new[] { "00:00:01 Ich Guten Morgen False", "00:00:05 Andere Hallo zusammen False", "00:00:07 Andere  True" },
            viewModel.Lines.Select(line => $"{line.Time} {line.Speaker} {line.Text} {line.IsOpen}").ToArray());
        Assert.AreEqual("Live-Transkript pausiert: Es ist kein OpenAI-Schlüssel hinterlegt. Es wird nach dem Stopp nachgeholt.", viewModel.LivePausedText);

        await Service.StopAsync();
        await Service.StartAsync();

        Assert.IsEmpty(viewModel.Lines);
        Assert.IsNull(viewModel.LivePausedText);
    }

    [TestMethod]
    public async Task NextRecordingEmptiesTheLiveLinesWithoutResettingTheList()
    {
        await Service.StartAsync();
        var id = Service.Current!.MeetingId;
        var audio = new MeetingAudio(ProfileFolder, id);
        TestAudio.WriteWav(audio.Wav(Track.Me), (0, 10));
        TestAudio.WriteWav(audio.Wav(Track.Others), (0, 10));
        Segments.Add(id, [new Segment(0, id, Track.Me, 1000, 2000, "Guten Morgen"), new Segment(0, id, Track.Others, 5000, 6000, null)]);
        Time.Advance(TimeSpan.FromSeconds(2));
        await WaitForAsync(() => viewModel.Lines.Count == 2);
        await Service.StopAsync();
        List<NotifyCollectionChangedAction> changes = [];
        viewModel.Lines.CollectionChanged += (_, e) => changes.Add(e.Action);

        await Service.StartAsync();

        Assert.IsEmpty(viewModel.Lines);
        CollectionAssert.AreEqual(new[] { NotifyCollectionChangedAction.Remove, NotifyCollectionChangedAction.Remove }, changes);
    }

    [TestMethod]
    public async Task LiveLinesShowTheNameOfTheirSpeaker()
    {
        await Service.StartAsync();
        var id = Service.Current!.MeetingId;
        var speaker = Speakers.Create(id, Persons.Create("Anna"), null);
        var audio = new MeetingAudio(ProfileFolder, id);
        TestAudio.WriteWav(audio.Wav(Track.Me), (0, 10));
        TestAudio.WriteWav(audio.Wav(Track.Others), (0, 10));
        // The open segment makes the live run start, and fail without a key, so the lines are loaded.
        Segments.Add(id, [new Segment(0, id, Track.Others, 5000, 6000, "Hallo", speaker.Id), new Segment(0, id, Track.Others, 7000, 8000, null)]);

        Time.Advance(TimeSpan.FromSeconds(2));
        await WaitForAsync(() => viewModel.LivePausedText is not null);

        Assert.AreEqual("Anna", viewModel.Lines.First().Speaker);
    }

    [TestMethod]
    public async Task ParticipantsOfTheRunningRecordingGrowWithWhatTeamsReports()
    {
        Watcher.Start();
        await Service.StartAsync();

        Probe(2, null, "Anna", "Ben");

        CollectionAssert.AreEqual(new[] { "Anna", "Ben" }, viewModel.Participants!.Items.ToArray());
    }

    [TestMethod]
    public async Task SpeakerPickerOpenedAfterTheStopStillWorksOnTheStoppedMeeting()
    {
        await Service.StartAsync();
        var id = Service.Current!.MeetingId;
        Segments.Replace(id, [new Segment(0, 0, Track.Others, 0, 1000, "Hallo")]);
        var segment = Segments.GetByMeeting(id)[0].Id;
        await Service.StopAsync();

        var picker = viewModel.OpenSpeakerPicker(segment);
        picker.Name = "Anna";
        picker.AssignCommand.Execute(null);

        Assert.AreEqual("Anna", Persons.GetAll().Single().Name);
    }

    private RecordingViewModel NewViewModel() =>
        new(Service, live, Watcher, collector, Segments, Speakers, Persons, Participants, Settings, ResxStrings.Instance, clipboard, new InlineDispatcher(), Time);

    private static async Task WaitForAsync(Func<bool> condition)
    {
        for (var waited = 0; !condition(); waited += 20)
        {
            Assert.IsLessThan(10_000, waited, "Timed out.");
            await Task.Delay(20);
        }
    }
}
