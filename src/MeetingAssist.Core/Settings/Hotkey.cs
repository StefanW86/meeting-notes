using MeetingAssist.Core.Data;

namespace MeetingAssist.Core.Settings;

/// <summary>A shortcut: at least one modifier and exactly one other key.</summary>
public sealed record Hotkey(HotkeyModifiers Modifiers, string Key)
{
    private static readonly ModifierName[] ModifierNames =
    [
        new(HotkeyModifiers.Ctrl, "Ctrl", "Strg", ["ctrl", "strg", "control"]),
        new(HotkeyModifiers.Alt, "Alt", "Alt", ["alt"]),
        new(HotkeyModifiers.Shift, "Shift", "Umschalt", ["shift", "umschalt"]),
        new(HotkeyModifiers.Win, "Win", "Windows", ["win", "windows"]),
    ];

    public string Display => string.Join(" + ", Parts(name => name.Shown));

    /// <summary>Accepts the stored form (Ctrl+Alt+R) and the displayed one (Strg + Alt + R).</summary>
    /// <returns>Null when the text is no valid shortcut.</returns>
    /// <summary>The stored shortcut, or the default when the stored text is not valid.</summary>
    public static Hotkey FromSettings(string stored) => Parse(stored) ?? Parse(SettingsDefaults.Hotkey)!;

    public static Hotkey? Parse(string text)
    {
        var modifiers = HotkeyModifiers.None;
        string? key = null;
        foreach (var token in text.Split('+', StringSplitOptions.TrimEntries))
        {
            var modifier = ModifierNames.FirstOrDefault(name => name.Names.Contains(token, StringComparer.OrdinalIgnoreCase));
            if (modifier is not null)
            {
                modifiers |= modifier.Modifier;
            }
            else if (key is null && token.Length > 0)
            {
                key = token.ToUpperInvariant();
            }
            else
            {
                return null;
            }
        }

        return modifiers == HotkeyModifiers.None || key is null ? null : new Hotkey(modifiers, key);
    }

    public override string ToString() => string.Join("+", Parts(name => name.Stored));

    private IEnumerable<string> Parts(Func<ModifierName, string> label) =>
        ModifierNames.Where(name => Modifiers.HasFlag(name.Modifier)).Select(label).Append(Key);

    private sealed record ModifierName(HotkeyModifiers Modifier, string Stored, string Shown, string[] Names);
}
