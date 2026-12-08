using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Settings;

namespace MeetingAssist.Platform;

/// <summary>Registers the global shortcut for a hidden message window.</summary>
public sealed class HotkeyService : IHotkeyService, IDisposable
{
    public event EventHandler? Pressed { add { } remove { } }

    public Hotkey? Registered => null;

    public HotkeyRegistration TryRegister(Hotkey hotkey) => throw new NotImplementedException();

    public void Unregister() => throw new NotImplementedException();

    public void Dispose()
    {
    }
}
