using MeetingAssist.Core.Audio;
using MeetingAssist.Core.Meetings;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.Recording;
using MeetingAssist.Tests.Meetings;
using MeetingAssist.Tests.Recording;

namespace MeetingAssist.Tests.Audio;

[TestClass]
public sealed class AudioBarViewModelTests : MeetingsTestBase
{
    private readonly TranscriptLine[] _lines =
    [
        new(1, "00:00:00", "Ich", true, "Guten Tag", 0, 60_000),
        new(2, "00:01:05", "Andere", false, "Hallo", 65_000, 80_000),
    ];

    private FakeAudioPlayer _player = null!;
    private AudioBarViewModel _bar = null!;

    [TestInitialize]
    public void CreateBar()
    {
        _player = new FakeAudioPlayer();
        _bar = new AudioBarViewModel(_player, new InlineDispatcher(), ResxStrings.Instance, Time, ProfileFolder, Recording);
    }

    private Meeting AddDone(bool withFile = true)
    {
        var id = Add("Sprint", Now.AddDays(-1));
        Meetings.MarkDone(id, Now.AddDays(-1));
        if (withFile)
        {
            var audio = new MeetingAudio(ProfileFolder, id);
            Directory.CreateDirectory(audio.Folder);
            File.WriteAllText(audio.Compressed, "x");
        }

        return Meetings.Get(id)!;
    }

    [TestMethod]
    public void ShowsTheDeletionDateAndOpensTheAudio()
    {
        var meeting = AddDone();

        _bar.Refresh(meeting, 30, _lines);

        Assert.IsTrue(_bar.IsAvailable);
        Assert.AreEqual("Audio wird am 6. Januar 2027 gelöscht", _bar.DeleteInfo);
        CollectionAssert.AreEqual(new[] { $"Open {new MeetingAudio(ProfileFolder, meeting.Id).Compressed}" }, _player.Calls);
    }

    [TestMethod]
    public void RefreshDoesNotOpenTheAudioAgain()
    {
        var meeting = AddDone();

        _bar.Refresh(meeting, 30, _lines);
        _bar.Refresh(meeting, 14, _lines);

        Assert.HasCount(1, _player.Calls);
        Assert.AreEqual("Audio wird am 21. Dezember 2026 gelöscht", _bar.DeleteInfo);
    }

    [TestMethod]
    public void PlayingASegmentJumpsToItsStartAndPlays()
    {
        _bar.Refresh(AddDone(), 30, _lines);

        _bar.PlaySegment(2);

        CollectionAssert.AreEqual(new[] { "Seek 00:01:05", "Play" }, _player.Calls.Skip(1).ToArray());
        Assert.IsTrue(_lines[1].IsSelected);
        Assert.IsFalse(_lines[0].IsSelected);
    }

    [TestMethod]
    public void SelectingASegmentDoesNotPlay()
    {
        _bar.Refresh(AddDone(), 30, _lines);

        _bar.Select(2);

        Assert.IsTrue(_lines[1].IsSelected);
        Assert.HasCount(1, _player.Calls);
    }

    [TestMethod]
    public void MarksTheSegmentContainingThePositionAndShowsPositionAndLength()
    {
        _bar.Refresh(AddDone(), 30, _lines);

        _player.Position = TimeSpan.FromSeconds(70);
        _player.Duration = TimeSpan.FromSeconds(80);
        _player.IsPlaying = true;
        _player.Raise();

        Assert.IsTrue(_lines[1].IsActive);
        Assert.IsFalse(_lines[0].IsActive);
        Assert.AreEqual("00:01:10 / 00:01:20", _bar.PositionText);
        Assert.AreEqual(70_000, _bar.PositionMs);
        Assert.AreEqual(80_000, _bar.DurationMs);
        Assert.AreEqual("Pause", _bar.PlayPauseLabel);
    }

    [TestMethod]
    public void PlayPauseSwitchesThePlayback()
    {
        _bar.Refresh(AddDone(), 30, _lines);

        _bar.PlayPauseCommand.Execute(null);
        _bar.PlayPauseCommand.Execute(null);

        CollectionAssert.AreEqual(new[] { "Play", "Pause" }, _player.Calls.Skip(1).ToArray());
    }

    [TestMethod]
    public async Task StartingARecordingPausesThePlayback()
    {
        _bar.Refresh(AddDone(), 30, _lines);
        _bar.PlayPauseCommand.Execute(null);

        await Recording.StartAsync();

        Assert.IsFalse(_player.IsPlaying);
        _bar.Dispose();
        _player.Calls.Clear();
        await Recording.StopAsync();
        Assert.IsEmpty(_player.Calls);
    }

    [TestMethod]
    public void PlayingAfterTheEndStartsFromTheBeginning()
    {
        _bar.Refresh(AddDone(), 30, _lines);
        _player.Position = _player.Duration;

        _bar.PlayPauseCommand.Execute(null);

        CollectionAssert.AreEqual(new[] { "Seek 00:00:00", "Play" }, _player.Calls.Skip(1).ToArray());
    }

    [TestMethod]
    public void DraggingTheSliderSeeksButFollowingThePlayerDoesNot()
    {
        _bar.Refresh(AddDone(), 30, _lines);
        _player.Position = TimeSpan.FromSeconds(10);
        _player.Raise();

        _bar.SeekTo(10_000);
        _bar.SeekTo(42_000);

        CollectionAssert.AreEqual(new[] { "Seek 00:00:42" }, _player.Calls.Skip(1).ToArray());
    }

    [TestMethod]
    public void LeavingPausesAndReleasesTheAudio()
    {
        _bar.Refresh(AddDone(), 30, _lines);

        _bar.Dispose();

        CollectionAssert.AreEqual(new[] { "Pause", "Close" }, _player.Calls.Skip(1).ToArray());
    }

    [TestMethod]
    public void DeletedAudioOnlyReportsTheDateAndOffersNoPlayback()
    {
        var meeting = AddDone();
        Meetings.MarkAudioDeleted(meeting.Id, Now.AddDays(-3));

        _bar.Refresh(Meetings.Get(meeting.Id)!, 30, _lines);
        _bar.PlaySegment(2);

        Assert.IsFalse(_bar.IsAvailable);
        Assert.AreEqual("Das Audio wurde am 5. Dezember 2026 gelöscht.", _bar.DeleteInfo);
        Assert.IsEmpty(_player.Calls);
        Assert.IsFalse(_lines[1].IsSelected);
    }

    [TestMethod]
    public void MissingFileReportsItAndOffersNoPlayback()
    {
        _bar.Refresh(AddDone(withFile: false), 30, _lines);

        Assert.IsFalse(_bar.IsAvailable);
        Assert.AreEqual("Das Audio ist nicht mehr vorhanden.", _bar.DeleteInfo);
        Assert.IsEmpty(_player.Calls);
    }

    [TestMethod]
    public void AudioDeletedWhileOpenIsReleased()
    {
        var meeting = AddDone();
        _bar.Refresh(meeting, 30, _lines);
        Meetings.MarkAudioDeleted(meeting.Id, Now);

        _bar.Refresh(Meetings.Get(meeting.Id)!, 30, _lines);

        Assert.AreEqual("Close", _player.Calls[^1]);
    }

    [TestMethod]
    public void MeetingViewShowsTheAudioBarOfAFinishedMeetingAndStopsThePlaybackWhenLeft()
    {
        var meeting = AddDone();
        Segments.Replace(meeting.Id, [Seg(Track.Me, 1000, "Guten Tag"), Seg(Track.Others, 65_000, "Hallo")]);
        Meetings.SetSummary(meeting.Id, "## Kurz");
        var viewModel = Open(meeting.Id);

        viewModel.Audio.PlaySegment(viewModel.Lines[1].Id);
        Player.Raise();

        Assert.IsTrue(viewModel.Audio.IsAvailable);
        CollectionAssert.AreEqual(new[] { "Seek 00:01:05", "Play" }, Player.Calls.Skip(1).ToArray());
        Assert.IsTrue(viewModel.Lines[1].IsActive);
        viewModel.Dispose();
        Assert.AreEqual("Close", Player.Calls[^1]);
    }
}
