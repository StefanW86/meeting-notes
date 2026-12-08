using MeetingAssist.Core.Settings;

namespace MeetingAssist.Core.Abstractions;

/// <summary>The global shortcut that starts and stops a recording.</summary>
public interface IHotkeyService
{
    HotkeyRegistration TryRegister(Hotkey hotkey);
}
