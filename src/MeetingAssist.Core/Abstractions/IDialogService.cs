using MeetingAssist.Core.Recording;

namespace MeetingAssist.Core.Abstractions;

public interface IDialogService
{
    /// <returns>True when the user wants to try again.</returns>
    Task<bool> ShowStartFailedAsync(RecordingStartResult failure);

    Task ShowStopFailedAsync();
}
