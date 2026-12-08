using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Settings;

namespace MeetingAssist.Platform;

/// <summary>Accepts every combination without registering it, until the global shortcut exists.</summary>
public sealed class NoHotkeyService : IHotkeyService
{
    public HotkeyRegistration TryRegister(Hotkey hotkey) => HotkeyRegistration.Registered;
}
