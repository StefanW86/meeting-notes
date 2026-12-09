using MeetingAssist.Platform;
using MeetingAssist.TestSupport;

namespace MeetingAssist.Tests.OpenAi;

[TestClass]
public sealed class ApiKeyStoreTests
{
    [TestMethod]
    public void SetGetAndClearRoundTripAndRaiseChanged()
    {
        using var profile = TestProfile.Create();
        var store = profile.ApiKeys;
        var changes = 0;
        store.Changed += (_, _) => changes++;

        Assert.IsNull(store.Get());
        store.Set("sk-one");
        Assert.AreEqual("sk-one", store.Get());
        store.Set("sk-two");
        Assert.AreEqual("sk-two", store.Get());
        store.Clear();
        Assert.IsNull(store.Get());
        store.Clear();

        Assert.AreEqual(3, changes);
    }

    [TestMethod]
    public void AnotherProfileDoesNotSeeTheKey()
    {
        using var first = TestProfile.Create();
        using var second = TestProfile.Create();

        first.ApiKeys.Set("sk-first");

        Assert.IsNull(second.ApiKeys.Get());
    }

    [TestMethod]
    public void DisposingTheProfileRemovesTheVaultEntry()
    {
        var profile = TestProfile.Create();
        profile.ApiKeys.Set("sk-gone");
        var folder = profile.Folder;

        profile.Dispose();

        Assert.IsNull(new ApiKeyStore(folder).Get());
    }
}
