using MeetingAssist.Core.Settings;

namespace MeetingAssist.Tests.Settings;

[TestClass]
public sealed class HotkeyTests
{
    [TestMethod]
    public void StoredFormAndDisplayConvertBothWays()
    {
        var hotkey = Hotkey.Parse("Ctrl+Alt+R")!;

        Assert.AreEqual("Strg + Alt + R", hotkey.Display);
        Assert.AreEqual("Ctrl+Alt+R", hotkey.ToString());
        Assert.AreEqual(hotkey, Hotkey.Parse("Strg + Alt + R"));
    }

    [TestMethod]
    [DataRow("R")]
    [DataRow("Strg")]
    [DataRow("Ctrl+Alt")]
    [DataRow("Ctrl+R+T")]
    [DataRow("")]
    public void WithoutModifierOrWithoutExactlyOneOtherKeyIsInvalid(string text) => Assert.IsNull(Hotkey.Parse(text));

    [TestMethod]
    [DataRow("Strg+Umschalt+F9", "Ctrl+Shift+F9", "Strg + Umschalt + F9")]
    [DataRow("Win+Y", "Win+Y", "Windows + Y")]
    [DataRow("Ctrl+NumberPad0", "Ctrl+NUMBERPAD0", "Strg + Ziffernblock 0")]
    [DataRow("Alt+Left", "Alt+LEFT", "Alt + Pfeil links")]
    [DataRow("Alt+Down", "Alt+DOWN", "Alt + Pfeil unten")]
    [DataRow("Ctrl+Space", "Ctrl+SPACE", "Strg + Leertaste")]
    [DataRow("Ctrl+PageUp", "Ctrl+PAGEUP", "Strg + Bild auf")]
    public void ModifiersWithOneKeyAreValid(string text, string stored, string display)
    {
        var hotkey = Hotkey.Parse(text)!;

        Assert.AreEqual(stored, hotkey.ToString());
        Assert.AreEqual(display, hotkey.Display);
    }
}
