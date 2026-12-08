namespace MeetingAssist.Core;

/// <summary>Settings the app reads from MEETINGASSIST_* environment variables (test switches).</summary>
/// <param name="AudioFiles">Folder with me.wav and others.wav played instead of real devices, or null.</param>
public sealed record AppEnvironment(string ProfileFolder, ThemeOverride? Theme, string TargetProcess, string? AudioFiles)
{
    public const string ProfileVariable = "MEETINGASSIST_PROFILE";
    public const string ThemeVariable = "MEETINGASSIST_THEME";
    public const string TargetProcessVariable = "MEETINGASSIST_TARGET_PROCESS";
    public const string AudioFilesVariable = "MEETINGASSIST_AUDIO_FILES";
    public const string DefaultTargetProcess = "ms-teams";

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
        var targetProcess = getVariable(TargetProcessVariable);
        var audioFiles = getVariable(AudioFilesVariable);
        return new AppEnvironment(
            profile,
            theme,
            string.IsNullOrEmpty(targetProcess) ? DefaultTargetProcess : targetProcess,
            string.IsNullOrEmpty(audioFiles) ? null : audioFiles);
    }
}
