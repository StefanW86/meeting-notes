using MeetingAssist.Core.Abstractions;
using Windows.ApplicationModel;

namespace MeetingAssist.Platform;

/// <summary>Starting with Windows through the package's startup task; unpackaged it is unavailable.</summary>
public sealed class StartupService : IStartupService
{
    /// <summary>The TaskId of the startup task in the package manifest.</summary>
    private const string TaskId = "MeetingAssistStartup";

    public StartupState GetState() => Task()?.State switch
    {
        null => StartupState.Unavailable,
        StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy => StartupState.Enabled,
        StartupTaskState.Disabled => StartupState.Disabled,
        _ => StartupState.DisabledByUser,
    };

    public void SetEnabled(bool enabled)
    {
        if (Task() is not { } task)
        {
            return;
        }

        if (enabled)
        {
            task.RequestEnableAsync().AsTask().GetAwaiter().GetResult();
        }
        else
        {
            task.Disable();
        }
    }

    private static StartupTask? Task() =>
        PackageFolders.LocalFolderOrNull() is null ? null : StartupTask.GetAsync(TaskId).AsTask().GetAwaiter().GetResult();
}
