namespace MeetingNotes.Core;

/// <summary>Settings the app reads from MEETINGNOTES_* environment variables (test switches).</summary>
/// <param name="AudioFiles">Folder with me.wav and others.wav played instead of real devices, or null.</param>
/// <param name="OpenAiBaseUrl">Where all OpenAI requests go (the stub in tests).</param>
/// <param name="TeamsFile">JSON file read instead of the real Teams meeting state, or null.</param>
public sealed record AppEnvironment(string ProfileFolder, ThemeOverride? Theme, string TargetProcess, string? AudioFiles, string OpenAiBaseUrl, string? TeamsFile)
{
    public const string ProfileVariable = "MEETINGNOTES_PROFILE";
    public const string ThemeVariable = "MEETINGNOTES_THEME";
    public const string TargetProcessVariable = "MEETINGNOTES_TARGET_PROCESS";
    public const string AudioFilesVariable = "MEETINGNOTES_AUDIO_FILES";
    public const string OpenAiBaseUrlVariable = "MEETINGNOTES_OPENAI_BASEURL";
    public const string TeamsFileVariable = "MEETINGNOTES_TEAMS_FILE";
    public const string DefaultTargetProcess = "ms-teams";
    public const string DefaultOpenAiBaseUrl = "https://api.openai.com";

    /// <summary>Only one instance runs per key.</summary>
    public static string InstanceKey(Func<string, string?> getVariable) =>
        getVariable(ProfileVariable) is { Length: > 0 } profile ? $"MeetingNotes {profile}" : "MeetingNotes";

    /// <param name="packagedLocalFolder">The package's local data folder, or null when running unpackaged.</param>
    public static AppEnvironment Read(Func<string, string?> getVariable, string? packagedLocalFolder)
    {
        var profile = getVariable(ProfileVariable);
        if (string.IsNullOrEmpty(profile))
        {
            profile = packagedLocalFolder ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MeetingNotes");
        }

        ThemeOverride? theme = getVariable(ThemeVariable)?.Trim().ToUpperInvariant() switch
        {
            "LIGHT" => ThemeOverride.Light,
            "DARK" => ThemeOverride.Dark,
            _ => null,
        };
        var targetProcess = getVariable(TargetProcessVariable);
        var audioFiles = getVariable(AudioFilesVariable);
        var openAiBaseUrl = getVariable(OpenAiBaseUrlVariable);
        var teamsFile = getVariable(TeamsFileVariable);
        return new AppEnvironment(
            profile,
            theme,
            string.IsNullOrEmpty(targetProcess) ? DefaultTargetProcess : targetProcess,
            string.IsNullOrEmpty(audioFiles) ? null : audioFiles,
            string.IsNullOrEmpty(openAiBaseUrl) ? DefaultOpenAiBaseUrl : openAiBaseUrl,
            string.IsNullOrEmpty(teamsFile) ? null : teamsFile);
    }
}
