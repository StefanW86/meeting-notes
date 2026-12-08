using MeetingAssist.Core.Recording;
using MeetingAssist.Platform.Audio;

namespace MeetingAssist.Tests.Recording;

[TestClass]
public sealed class TargetProcessLocatorTests
{
    [TestMethod]
    public void MissingTargetProcessIsReportedAsNotFound()
    {
        var locator = new TargetProcessLocator($"meetingassist-missing-{Guid.NewGuid():N}");

        Assert.ThrowsExactly<TargetProcessNotFoundException>(() => RecordingTarget.Find(locator, ""));
    }

    [TestMethod]
    public void RunningTargetProcessIsFound()
    {
        using var current = System.Diagnostics.Process.GetCurrentProcess();

        Assert.AreEqual(Environment.ProcessId, new TargetProcessLocator(current.ProcessName).Find());
    }
}
