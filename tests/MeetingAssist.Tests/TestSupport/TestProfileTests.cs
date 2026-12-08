using MeetingAssist.TestSupport;

namespace MeetingAssist.Tests.TestSupport;

[TestClass]
public sealed class TestProfileTests
{
    [TestMethod]
    public void CreateReturnsDistinctExistingFoldersThatDisposeDeletes()
    {
        var first = TestProfile.Create();
        var second = TestProfile.Create();

        Assert.AreNotEqual(first.Folder, second.Folder);
        Assert.IsTrue(Directory.Exists(first.Folder));
        Assert.IsTrue(Directory.Exists(second.Folder));
        Assert.StartsWith("MeetingAssist.Test.", Path.GetFileName(first.Folder));

        File.WriteAllText(Path.Combine(first.Folder, "data.txt"), "x");
        first.Dispose();
        second.Dispose();

        Assert.IsFalse(Directory.Exists(first.Folder));
        Assert.IsFalse(Directory.Exists(second.Folder));
    }
}
