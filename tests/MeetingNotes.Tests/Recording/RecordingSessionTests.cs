using System.Diagnostics;
using MeetingNotes.Core.Recording;
using MeetingNotes.Platform.Audio;
using MeetingNotes.TestSupport;

namespace MeetingNotes.Tests.Recording;

[TestClass]
public sealed class RecordingSessionTests
{
    [TestMethod]
    public void StartFailingOnASourceDisposesBothSourcesAndRemovesTheFiles()
    {
        using var profile = TestProfile.Create();
        var me = new StubSource();
        var others = new StubSource { FailOnStart = true };

        Assert.ThrowsExactly<InvalidOperationException>(
            () => RecordingSession.Start(Process.GetCurrentProcess(), profile.Folder, me, others, usedFallbackMicrophone: false));

        Assert.IsTrue(me.Disposed);
        Assert.IsTrue(others.Disposed);
        Assert.IsEmpty(Directory.GetFiles(profile.Folder));
    }

    [TestMethod]
    public void StartFailingOnTheSecondFileDisposesBothSourcesAndKeepsOnlyTheFileThatWasThereBefore()
    {
        using var profile = TestProfile.Create();
        var existing = Path.Combine(profile.Folder, "others.wav");
        File.WriteAllText(existing, "old");
        var me = new StubSource();
        var others = new StubSource();

        Assert.ThrowsExactly<IOException>(
            () => RecordingSession.Start(Process.GetCurrentProcess(), profile.Folder, me, others, usedFallbackMicrophone: false));

        Assert.IsTrue(me.Disposed);
        Assert.IsTrue(others.Disposed);
        Assert.AreEqual(existing, Assert.ContainsSingle(Directory.GetFiles(profile.Folder)));
    }

    [TestMethod]
    public async Task MutedMicrophoneIsRecordedAsSilenceWhileTheOtherTrackKeepsItsSound()
    {
        using var profile = TestProfile.Create();
        var me = new StubSource();
        var others = new StubSource();
        var session = RecordingSession.Start(Process.GetCurrentProcess(), profile.Folder, me, others, usedFallbackMicrophone: false);

        session.SetMicrophoneMuted(true);
        me.Deliver(TestAudio.Pcm(440, 0.5));
        others.Deliver(TestAudio.Pcm(440, 0.5));
        await session.StopAsync();

        Assert.AreEqual(0, TestAudio.Peak(Path.Combine(profile.Folder, "me.wav")));
        Assert.IsGreaterThan(0.1, TestAudio.Peak(Path.Combine(profile.Folder, "others.wav")));
    }

    private sealed class StubSource : IAudioSource
    {
        private PcmHandler? onData;

        public bool FailOnStart { get; init; }

        public bool Disposed { get; private set; }

        public void Start(PcmHandler onData, Action onFailed)
        {
            if (FailOnStart)
            {
                throw new InvalidOperationException("device lost");
            }

            this.onData = onData;
        }

        public void Deliver(byte[] pcm) => onData!(pcm, null);

        public void Dispose() => Disposed = true;
    }
}
