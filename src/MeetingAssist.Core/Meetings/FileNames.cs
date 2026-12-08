using System.Globalization;

namespace MeetingAssist.Core.Meetings;

public static class FileNames
{
    private const int MaxLength = 100;
    private const string Extension = ".md";

    /// <summary>"JJJJ-MM-TT Titel.md" with the characters that Windows does not allow in file names replaced by "-".</summary>
    public static string MarkdownExport(string title, DateTimeOffset date)
    {
        var stem = $"{date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} {title}";
        var name = string.Concat(stem.Select(c => @"\/:*?""<>|".Contains(c) ? '-' : c));
        return name[..Math.Min(name.Length, MaxLength - Extension.Length)].TrimEnd(' ', '.') + Extension;
    }
}
