using MeetingAssist.Core.Recording;

namespace MeetingAssist.Core.Abstractions;

public interface IDialogService
{
    /// <returns>True when the user wants to try again.</returns>
    Task<bool> ShowStartFailedAsync(RecordingStartResult failure);

    Task ShowStopFailedAsync();

    /// <returns>True when the user confirms deleting the meeting.</returns>
    Task<bool> ConfirmDeleteMeetingAsync(string title);

    /// <returns>True when the user confirms replacing the summary that was edited by hand.</returns>
    Task<bool> ConfirmRegenerateSummaryAsync();

    /// <returns>True when the user wants to discard the unsaved changes.</returns>
    Task<bool> ConfirmDiscardChangesAsync();

    /// <returns>True when the user wants to stop the recording and exit.</returns>
    Task<bool> ConfirmStopAndExitAsync();
}
