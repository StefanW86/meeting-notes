using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Model;

namespace MeetingNotes.Core.Meetings;

public static class ErrorTexts
{
    /// <summary>The cause of a failed OpenAI call as the app shows it.</summary>
    public static string Get(IStrings strings, ProcessingError error) => strings.Get($"Error_{error}");
}
