using MeetingAssist.Core.Audio;
using MeetingAssist.Core.Data;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.Recording;
using MeetingAssist.Tests.Meetings;

namespace MeetingAssist.Tests.Audio;

[TestClass]
public sealed class AudioRetentionServiceTests : MeetingsTestBase
{
    private FakeAudioPlayer _player = null!;
    private CountingSettings _settings = null!;

    private AudioRetentionService Service => new(Meetings, _settings, _player, Time, ProfileFolder);

    [TestInitialize]
    public void CreateService()
    {
        _player = new FakeAudioPlayer();
        _settings = new CountingSettings(Settings);
    }

    private long AddProcessed(int daysAgo, MeetingStatus status = MeetingStatus.Done)
    {
        var id = Add("Sprint", Now.AddDays(-daysAgo), status);
        Segments.Replace(id, [Seg(Track.Me, 1000, "Guten Tag")]);
        Meetings.SetSummary(id, "## Kurz");
        if (status == MeetingStatus.Done)
        {
            Meetings.MarkDone(id, Now.AddDays(-daysAgo));
        }

        var audio = new MeetingAudio(ProfileFolder, id);
        Directory.CreateDirectory(audio.Folder);
        File.WriteAllText(audio.Compressed, "x");
        File.WriteAllText(audio.Wav(Track.Me), "x");
        return id;
    }

    private bool HasAudio(long id) => Directory.Exists(new MeetingAudio(ProfileFolder, id).Folder);

    [TestMethod]
    public void DeletesTheAudioAfterTheRetentionAndKeepsTranscriptAndSummary()
    {
        var id = AddProcessed(daysAgo: 31);

        Service.Check();

        Assert.IsFalse(HasAudio(id));
        Assert.AreEqual(Now, Meetings.Get(id)!.AudioDeletedAt);
        Assert.HasCount(1, Segments.GetByMeeting(id));
        Assert.AreEqual("## Kurz", Meetings.Get(id)!.Summary);
    }

    [TestMethod]
    public void KeepsTheAudioWithinTheRetentionUntilTheRetentionIsShortened()
    {
        var id = AddProcessed(daysAgo: 29);
        var service = Service;

        service.Check();
        Assert.IsTrue(HasAudio(id));
        Settings.AudioRetentionDays = 14;
        service.Check();

        Assert.IsFalse(HasAudio(id));
    }

    [TestMethod]
    public void KeepsTheAudioOfAMeetingThatIsNotDone()
    {
        var id = AddProcessed(daysAgo: 100, MeetingStatus.Failed);

        Service.Check();

        Assert.IsTrue(HasAudio(id));
        Assert.IsNull(Meetings.Get(id)!.AudioDeletedAt);
    }

    [TestMethod]
    public void WaitsWithAPlayingAudioUntilThePlaybackEnded()
    {
        var id = AddProcessed(daysAgo: 31);
        _player.Open(new MeetingAudio(ProfileFolder, id).Compressed);
        _player.IsPlaying = true;
        var service = Service;

        service.Check();
        Assert.IsTrue(HasAudio(id));
        _player.IsPlaying = false;
        service.Check();
        Assert.IsTrue(HasAudio(id));
        _player.Close();
        service.Check();

        Assert.IsFalse(HasAudio(id));
    }

    [TestMethod]
    public void KeepsAnOpenPausedAudioUntilItIsClosed()
    {
        var id = AddProcessed(daysAgo: 31);
        _player.Open(new MeetingAudio(ProfileFolder, id).Compressed);
        var service = Service;

        service.Check();
        Assert.IsTrue(HasAudio(id));
        _player.Close();
        service.Check();

        Assert.IsFalse(HasAudio(id));
    }

    [TestMethod]
    public void AnotherMeetingWhoseIdStartsWithTheSameDigitsDoesNotHoldTheAudio()
    {
        var id = AddProcessed(daysAgo: 31);
        _player.Open(new MeetingAudio(ProfileFolder, id * 10 + 2).Compressed);
        _player.IsPlaying = true;

        Service.Check();

        Assert.IsFalse(HasAudio(id));
    }

    [TestMethod]
    public void ChecksAtStartAndThenEveryHour()
    {
        using var service = Service;

        service.Start();
        Assert.AreEqual(1, _settings.Reads);
        Time.Advance(TimeSpan.FromMinutes(59));
        Assert.AreEqual(1, _settings.Reads);
        Time.Advance(TimeSpan.FromMinutes(1));
        Assert.AreEqual(2, _settings.Reads);
    }
}
