using System.Globalization;

namespace MeetingAssist.Core.Recording;

public static class MeetingTitle
{
    private const string TeamsName = "Microsoft Teams";
    private const string TeamsSuffix = " | " + TeamsName;

    /// <summary>The first window title that names a meeting, else "Meeting vom TT.MM.JJJJ, HH:MM".</summary>
    /// <param name="windowTitles">Topmost window first.</param>
    public static (string Title, bool FromTeams) Suggest(IEnumerable<string> windowTitles, DateTimeOffset localNow)
    {
        foreach (var windowTitle in windowTitles)
        {
            var title = windowTitle.EndsWith(TeamsSuffix, StringComparison.Ordinal) ? windowTitle[..^TeamsSuffix.Length] : windowTitle;
            title = title.Trim();
            if (title.Length > 0 && title != TeamsName)
            {
                return (title, true);
            }
        }

        return (localNow.ToString("'Meeting vom 'dd.MM.yyyy, HH:mm", CultureInfo.InvariantCulture), false);
    }
}
