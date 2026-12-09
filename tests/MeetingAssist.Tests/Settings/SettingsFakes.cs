using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Data;
using MeetingAssist.Core.Settings;

namespace MeetingAssist.Tests.Settings;

internal sealed class FakeHotkeys : IHotkeyService
{
    public event EventHandler? Pressed;

    public event EventHandler? RegisteredChanged;

    public HotkeyRegistration Answer { get; set; } = HotkeyRegistration.Registered;

    public List<Hotkey> Tried { get; } = [];

    public Hotkey? Registered { get; set; } = Hotkey.Parse(SettingsDefaults.Hotkey);

    public HotkeyRegistration TryRegister(Hotkey hotkey)
    {
        Tried.Add(hotkey);
        if (Answer == HotkeyRegistration.Registered)
        {
            Registered = hotkey;
            RegisteredChanged?.Invoke(this, EventArgs.Empty);
        }

        return Answer;
    }

    public void Unregister()
    {
        Registered = null;
        RegisteredChanged?.Invoke(this, EventArgs.Empty);
    }

    public void RaisePressed() => Pressed?.Invoke(this, EventArgs.Empty);
}

internal sealed class FakeStartup(StartupState state) : IStartupService
{
    public List<bool> Set { get; } = [];

    public StartupState GetState() => state;

    public void SetEnabled(bool enabled) => Set.Add(enabled);
}
