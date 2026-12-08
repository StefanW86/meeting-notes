using MeetingAssist.Core.Abstractions;

namespace MeetingAssist.Platform;

/// <summary>Reports starting with Windows as unavailable, until it is implemented.</summary>
public sealed class NoStartupService : IStartupService
{
    public StartupState GetState() => StartupState.Unavailable;

    public void SetEnabled(bool enabled)
    {
    }
}
