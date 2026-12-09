namespace MeetingNotes.Core.Navigation;

public sealed class NavigatedEventArgs(NavigationTarget target, object? parameter) : EventArgs
{
    public NavigationTarget Target { get; } = target;

    public object? Parameter { get; } = parameter;
}
