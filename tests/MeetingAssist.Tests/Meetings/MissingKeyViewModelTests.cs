using MeetingAssist.Core.Navigation;

namespace MeetingAssist.Tests.Meetings;

[TestClass]
public sealed class MissingKeyViewModelTests : MeetingsTestBase
{
    [TestMethod]
    public void ShowsHintWithoutKeyAndHidesItOnceKeyIsSaved()
    {
        Keys.Clear();
        Assert.IsTrue(MissingKey.IsMissing);

        Keys.Set("sk-new");

        Assert.IsFalse(MissingKey.IsMissing);
    }

    [TestMethod]
    public void OpenSettingsNavigatesToSettings()
    {
        MissingKey.OpenSettingsCommand.Execute(null);

        Assert.AreEqual((NavigationTarget.Settings, (object?)null), Assert.ContainsSingle(Navigation.Visited));
    }
}
