using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Settings;
using MeetingAssist.Platform;

namespace MeetingAssist.Tests.Shell;

/// <summary>Registers real global shortcuts; the combinations are exotic so they do not clash with the installed app. The tests share them, so they run one after another.</summary>
[TestClass]
[DoNotParallelize]
public sealed class HotkeyServiceTests
{
    private static readonly Hotkey F11 = Hotkey.Parse("Ctrl+Alt+Shift+F11")!;
    private static readonly Hotkey F12 = Hotkey.Parse("Ctrl+Alt+Shift+F12")!;

    [TestMethod]
    public void CombinationRegisteredByAnotherServiceIsInUseUntilItIsFree()
    {
        using var first = new HotkeyService();
        using var second = new HotkeyService();

        Assert.AreEqual(HotkeyRegistration.Registered, first.TryRegister(F11));
        Assert.AreEqual(HotkeyRegistration.InUse, second.TryRegister(F11));
        Assert.IsNull(second.Registered);

        first.Unregister();

        Assert.AreEqual(HotkeyRegistration.Registered, second.TryRegister(F11));
        Assert.AreEqual(F11, second.Registered);
    }

    [TestMethod]
    public void NewCombinationFreesTheOldOne()
    {
        using var first = new HotkeyService();
        using var second = new HotkeyService();
        first.TryRegister(F11);

        Assert.AreEqual(HotkeyRegistration.Registered, first.TryRegister(F12));

        Assert.AreEqual(F12, first.Registered);
        Assert.AreEqual(HotkeyRegistration.Registered, second.TryRegister(F11));
    }

    [TestMethod]
    public void CombinationInUseKeepsTheRegisteredOne()
    {
        using var first = new HotkeyService();
        using var second = new HotkeyService();
        first.TryRegister(F11);
        second.TryRegister(F12);

        Assert.AreEqual(HotkeyRegistration.InUse, second.TryRegister(F11));

        Assert.AreEqual(F12, second.Registered);
    }
}
