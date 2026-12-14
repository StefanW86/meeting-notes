using MeetingNotes.Core.Model;
using MeetingNotes.Core.Recording;
using MeetingNotes.Platform.Audio;
using MeetingNotes.TestSupport;

namespace MeetingNotes.Tests.Recording;

[TestClass]
public sealed class FileAudioRecorderTests : RecordingTestBase
{
    [TestMethod]
    public async Task SwitchedOffMicrophoneLeavesMeTrackSilentAtFullLength()
    {
        using var input = TestProfile.Create();
        using var output = TestProfile.Create();
        TestAudio.WriteWav(Path.Combine(input.Folder, "me.wav"), (440, 3));
        TestAudio.WriteWav(Path.Combine(input.Folder, "others.wav"), (1000, 3));

        var duration = await RecordAsync(new FileAudioRecorder(input.Folder), new RecordingTarget(Environment.ProcessId, "", RecordMicrophone: false), output.Folder, TimeSpan.FromSeconds(2));

        var me = Path.Combine(output.Folder, "me.wav");
        Assert.AreEqual(0, TestAudio.Peak(me));
        Assert.AreEqual(duration.TotalSeconds, TestAudio.Duration(me).TotalSeconds, 0.1);
        Assert.IsGreaterThan(0.1, TestAudio.Peak(Path.Combine(output.Folder, "others.wav")));
        Assert.IsTrue(Levels.All(level => level.Me == 0), "Pegel Mikrofon");
    }

    [TestMethod]
    public async Task PlaysBothFilesIntoTracksOnOneTimeline()
    {
        using var input = TestProfile.Create();
        using var output = TestProfile.Create();
        TestAudio.WriteWav(Path.Combine(input.Folder, "me.wav"), (440, 3));
        TestAudio.WriteWav(Path.Combine(input.Folder, "others.wav"), (0, 1), (1000, 2));
        var recorder = new FileAudioRecorder(input.Folder);

        await RecordAsync(recorder, new RecordingTarget(Environment.ProcessId, ""), output.Folder, TimeSpan.FromSeconds(3));

        var me = Path.Combine(output.Folder, "me.wav");
        var others = Path.Combine(output.Folder, "others.wav");
        foreach (var path in new[] { me, others })
        {
            var format = TestAudio.Format(path);
            Assert.AreEqual((16000, 1, 16), (format.SampleRate, format.Channels, format.BitsPerSample), path);
        }

        Assert.AreEqual(TestAudio.Duration(me).TotalSeconds, TestAudio.Duration(others).TotalSeconds, 0.1);
        Assert.IsLessThan(0.01, TestAudio.Peak(others, 0, 0.9));
        Assert.IsGreaterThan(0.1, TestAudio.Peak(others, 1.1, 2.9));
        Assert.IsTrue(Levels.Any(level => level.Me > 0.1), "Pegel Mikrofon");
        Assert.IsTrue(Levels.Any(level => level.Others > 0.1), "Pegel Teams");
        Assert.IsEmpty(FailedTracks);
    }

    [TestMethod]
    public async Task ExitedTargetProcessStartsNoRecording()
    {
        using var input = TestProfile.Create();
        using var output = TestProfile.Create();
        TestAudio.WriteWav(Path.Combine(input.Folder, "me.wav"), (440, 1));
        TestAudio.WriteWav(Path.Combine(input.Folder, "others.wav"), (440, 1));
        var exited = StartChild("cmd.exe", "/c exit");
        await exited.WaitForExitAsync();

        await Assert.ThrowsExactlyAsync<TargetProcessNotFoundException>(
            () => new FileAudioRecorder(input.Folder).StartAsync(new RecordingTarget(exited.Id, ""), output.Folder));

        Assert.IsEmpty(Directory.GetFileSystemEntries(output.Folder));
    }

    [TestMethod]
    public async Task EndOfTargetProcessFailsOthersTrackOnceAndFillsSilence()
    {
        using var input = TestProfile.Create();
        using var output = TestProfile.Create();
        TestAudio.WriteWav(Path.Combine(input.Folder, "me.wav"), (440, 3));
        TestAudio.WriteWav(Path.Combine(input.Folder, "others.wav"), (1000, 3));
        var target = StartChild("powershell.exe", "-NoProfile -Command Start-Sleep 30");

        var duration = await RecordAsync(
            new FileAudioRecorder(input.Folder), new RecordingTarget(target.Id, ""), output.Folder, TimeSpan.FromSeconds(3), () => target.Kill());

        var others = Path.Combine(output.Folder, "others.wav");
        CollectionAssert.AreEqual(new[] { Track.Others }, FailedTracks.ToArray());
        Assert.AreEqual(duration.TotalSeconds, TestAudio.Duration(others).TotalSeconds, 0.1);
        Assert.IsLessThan(0.01, TestAudio.Peak(others, 1.5));
    }
}
