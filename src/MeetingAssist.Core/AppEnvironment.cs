namespace MeetingAssist.Core;

/// <summary>Settings the app reads from MEETINGASSIST_* environment variables (test switches).</summary>
public sealed record AppEnvironment(string ProfileFolder, ThemeOverride? Theme)
{
    public const string ProfileVariable = "MEETINGASSIST_PROFILE";
    public const string ThemeVariable = "MEETINGASSIST_THEME";

    /// <param name="packagedLocalFolder">The package's local data folder, or null when running unpackaged.</param>
    public static AppEnvironment Read(Func<string, string?> getVariable, string? packagedLocalFolder)
    {
        var profile = getVariable(ProfileVariable);
        if (string.IsNullOrEmpty(profile))
        {
            profile = packagedLocalFolder ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MeetingAssist");
        }

        ThemeOverride? theme = Enum.TryParse<ThemeOverride>(getVariable(ThemeVariable), ignoreCase: true, out var parsed)
            ? parsed
            : null;
        return new AppEnvironment(profile, theme);
    }
}
