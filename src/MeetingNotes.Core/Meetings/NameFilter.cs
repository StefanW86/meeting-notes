namespace MeetingNotes.Core.Meetings;

/// <summary>Which names a typed input suggests.</summary>
public static class NameFilter
{
    /// <summary>Whether a word of the name starts with the trimmed input, ignoring case.</summary>
    public static bool Matches(string name, string input)
    {
        var prefix = input.Trim();
        return name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Any(word => word.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }
}
