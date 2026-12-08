using MeetingAssist.Core.Recording;
using MeetingAssist.TestSupport;

namespace MeetingAssist.Tests.Recording;

[TestClass]
public sealed class WavRepairTests
{
    [TestMethod]
    public void RepairSetsLengthFieldsFromFileSize()
    {
        using var profile = TestProfile.Create();
        var path = Path.Combine(profile.Folder, "broken.wav");
        TestAudio.WriteWav(path, (440, 3));
        var bytes = File.ReadAllBytes(path);
        var dataSizeOffset = bytes.AsSpan().IndexOf("data"u8) + 4;
        bytes.AsSpan(4, 4).Clear();
        bytes.AsSpan(dataSizeOffset, 4).Clear();
        File.WriteAllBytes(path, bytes);

        WavRepair.Repair(path);

        Assert.AreEqual(3.0, TestAudio.Duration(path).TotalSeconds, 0.001);
    }

    [TestMethod]
    public void IntactFileStaysByteIdentical()
    {
        using var profile = TestProfile.Create();
        var path = Path.Combine(profile.Folder, "intact.wav");
        TestAudio.WriteWav(path, (440, 1));
        var before = File.ReadAllBytes(path);

        WavRepair.Repair(path);

        CollectionAssert.AreEqual(before, File.ReadAllBytes(path));
    }
}
