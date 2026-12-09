using MeetingAssist.Core.Abstractions;

namespace MeetingAssist.Tests.Shell;

internal sealed class FakeShell : IAppShell
{
    public List<string> Calls { get; } = [];

    public Action? OnExit { get; set; }

    public void ShowWindow() => Calls.Add(nameof(ShowWindow));

    public void HideWindow() => Calls.Add(nameof(HideWindow));

    public void ShowTrayNotice() => Calls.Add(nameof(ShowTrayNotice));

    public void Exit()
    {
        OnExit?.Invoke();
        Calls.Add(nameof(Exit));
    }
}
