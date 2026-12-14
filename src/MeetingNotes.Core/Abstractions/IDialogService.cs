using MeetingNotes.Core.Model;
using MeetingNotes.Core.Recording;

namespace MeetingNotes.Core.Abstractions;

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

    /// <summary>Asks for the new name of a person; the dialog stays open and shows the error while <paramref name="validate"/> returns one.</summary>
    /// <returns>The accepted name, or null when the user cancels.</returns>
    Task<string?> AskPersonNameAsync(string currentName, Func<string, string?> validate);

    /// <returns>The id of the person to merge into, or null when the user cancels.</returns>
    Task<long?> ChooseMergeTargetAsync(string name, IReadOnlyList<Person> candidates);

    /// <returns>True when the user confirms deleting the person.</returns>
    Task<bool> ConfirmDeletePersonAsync(string name);
}
