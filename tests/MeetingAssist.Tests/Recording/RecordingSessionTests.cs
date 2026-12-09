using System.Diagnostics;
using MeetingAssist.Core.Recording;
using MeetingAssist.Platform.Audio;
using MeetingAssist.TestSupport;

namespace MeetingAssist.Tests.Recording;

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

    private sealed class StubSource : IAudioSource
    {
        public bool FailOnStart { get; init; }

        public bool Disposed { get; private set; }

        public void Start(PcmHandler onData, Action onFailed)
        {
            if (FailOnStart)
            {
                throw new InvalidOperationException("device lost");
            }
        }

        public void Dispose() => Disposed = true;
    }
}
