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
        using (var stream = File.OpenWrite(path))
        {
            stream.Position = 4;
            stream.Write(new byte[4]);
            stream.Position = 40;
            stream.Write(new byte[4]);
        }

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
