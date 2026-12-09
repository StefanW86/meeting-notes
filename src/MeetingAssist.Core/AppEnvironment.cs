namespace MeetingAssist.Core;

/// <summary>Settings the app reads from MEETINGASSIST_* environment variables (test switches).</summary>
/// <param name="AudioFiles">Folder with me.wav and others.wav played instead of real devices, or null.</param>
/// <param name="OpenAiBaseUrl">Where all OpenAI requests go (the stub in tests).</param>
public sealed record AppEnvironment(string ProfileFolder, ThemeOverride? Theme, string TargetProcess, string? AudioFiles, string OpenAiBaseUrl)
{
    public const string ProfileVariable = "MEETINGASSIST_PROFILE";
    public const string ThemeVariable = "MEETINGASSIST_THEME";
    public const string TargetProcessVariable = "MEETINGASSIST_TARGET_PROCESS";
    public const string AudioFilesVariable = "MEETINGASSIST_AUDIO_FILES";
    public const string OpenAiBaseUrlVariable = "MEETINGASSIST_OPENAI_BASEURL";
    public const string DefaultTargetProcess = "ms-teams";
    public const string DefaultOpenAiBaseUrl = "https://api.openai.com";

    /// <summary>Only one instance runs per key.</summary>
    public static string InstanceKey(Func<string, string?> getVariable) =>
        getVariable(ProfileVariable) is { Length: > 0 } profile ? $"MeetingAssist {profile}" : "MeetingAssist";

    /// <param name="packagedLocalFolder">The package's local data folder, or null when running unpackaged.</param>
    public static AppEnvironment Read(Func<string, string?> getVariable, string? packagedLocalFolder)
    {
        var profile = getVariable(ProfileVariable);
        if (string.IsNullOrEmpty(profile))
        {
            profile = packagedLocalFolder ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MeetingAssist");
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
        return new AppEnvironment(
            profile,
            theme,
            string.IsNullOrEmpty(targetProcess) ? DefaultTargetProcess : targetProcess,
            string.IsNullOrEmpty(audioFiles) ? null : audioFiles,
            string.IsNullOrEmpty(openAiBaseUrl) ? DefaultOpenAiBaseUrl : openAiBaseUrl);
    }
}
