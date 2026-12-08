using MeetingAssist.Core.Settings;

namespace MeetingAssist.Tests.Settings;

[TestClass]
public sealed class ApiKeyMaskTests
{
    [TestMethod]
    public void ShowsDotsAndTheLastFourCharacters() => Assert.AreEqual("••••••••3fQa", ApiKeyMask.Of("sk-abcdefgh3fQa"));

    [TestMethod]
    public void ShortKeyShowsOnlyDots() => Assert.AreEqual("••••••••", ApiKeyMask.Of("sk-test"));
}
