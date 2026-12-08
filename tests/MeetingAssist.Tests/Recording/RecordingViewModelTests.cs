using MeetingAssist.Core.Data;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.Recording;

namespace MeetingAssist.Tests.Recording;

[TestClass]
public sealed class RecordingViewModelTests : RecordingServiceTestBase
{
    private readonly FakeClipboard clipboard = new();
    private RecordingViewModel viewModel = null!;

    [TestInitialize]
    public void CreateViewModel() =>
        viewModel = new RecordingViewModel(Service, Settings, clipboard, new InlineDispatcher(), Time);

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

        var late = new RecordingViewModel(Service, Settings, clipboard, new InlineDispatcher(), Time);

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
}
