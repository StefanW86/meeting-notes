namespace MeetingAssist.Core.Abstractions;

public interface IFileSaveDialog
{
    /// <returns>The chosen path, or null when the user cancels.</returns>
    Task<string?> PickMarkdownFileAsync(string suggestedName);
}
