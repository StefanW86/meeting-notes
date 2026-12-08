using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Settings;

namespace MeetingAssist.Tests.Settings;

internal sealed class FakeHotkeys : IHotkeyService
{
    public HotkeyRegistration Answer { get; set; } = HotkeyRegistration.Registered;

    public List<Hotkey> Tried { get; } = [];

    public HotkeyRegistration TryRegister(Hotkey hotkey)
    {
        Tried.Add(hotkey);
        return Answer;
    }
}

internal sealed class FakeStartup(StartupState state) : IStartupService
{
    public List<bool> Set { get; } = [];

    public StartupState GetState() => state;

    public void SetEnabled(bool enabled) => Set.Add(enabled);
}
