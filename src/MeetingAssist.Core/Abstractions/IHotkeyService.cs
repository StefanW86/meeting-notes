using MeetingAssist.Core.Settings;

namespace MeetingAssist.Core.Abstractions;

/// <summary>The global shortcut that starts and stops a recording.</summary>
public interface IHotkeyService
{
    /// <summary>Raised on the UI thread.</summary>
    event EventHandler? Pressed;

    event EventHandler? RegisteredChanged;

    /// <summary>The shortcut that is registered now, or null.</summary>
    Hotkey? Registered { get; }

    /// <summary>On success the new shortcut replaces the registered one; otherwise the registered one stays.</summary>
    HotkeyRegistration TryRegister(Hotkey hotkey);

    void Unregister();
}
