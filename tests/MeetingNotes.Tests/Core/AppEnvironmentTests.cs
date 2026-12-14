using MeetingNotes.Core;

namespace MeetingNotes.Tests.Core;

[TestClass]
public sealed class AppEnvironmentTests
{
    [TestMethod]
    public void ProfileVariableSetsProfileFolder()
    {
        var environment = AppEnvironment.Read(
            name => name == "MEETINGNOTES_PROFILE" ? @"D:\Profiles\X" : null,
            packagedLocalFolder: null);

        Assert.AreEqual(@"D:\Profiles\X", environment.ProfileFolder);
    }

    [TestMethod]
    public void InstanceKeyWithoutProfileVariableIsTheAppName() =>
        Assert.AreEqual("MeetingNotes", AppEnvironment.InstanceKey(_ => null));

    [TestMethod]
    public void InstanceKeyWithProfileVariableContainsTheProfileFolder() =>
        Assert.AreEqual(
            @"MeetingNotes D:\Profiles\X",
            AppEnvironment.InstanceKey(name => name == "MEETINGNOTES_PROFILE" ? @"D:\Profiles\X" : null));

    [TestMethod]
    public void UnpackagedWithoutVariableUsesLocalAppDataFolder()
    {
        var environment = AppEnvironment.Read(_ => null, packagedLocalFolder: null);

        var expected = Environment.ExpandEnvironmentVariables(@"%LOCALAPPDATA%\MeetingNotes");
        Assert.AreEqual(expected, environment.ProfileFolder);
    }

    [TestMethod]
    public void PackagedWithoutVariableUsesPackageLocalFolder()
    {
        var environment = AppEnvironment.Read(_ => null, packagedLocalFolder: @"C:\Packages\MeetingNotes\LocalState");

        Assert.AreEqual(@"C:\Packages\MeetingNotes\LocalState", environment.ProfileFolder);
    }

    [TestMethod]
    [DataRow("Dark", ThemeOverride.Dark)]
    [DataRow("Light", ThemeOverride.Light)]
    public void ThemeVariableForcesTheme(string value, ThemeOverride expected)
    {
        var environment = AppEnvironment.Read(name => name == "MEETINGNOTES_THEME" ? value : null, null);

        Assert.AreEqual(expected, environment.Theme);
    }

    [TestMethod]
    [DataRow("99")]
    [DataRow("1")]
    [DataRow("Sepia")]
    public void ThemeVariableWithAnythingElseFollowsSystem(string value)
    {
        var environment = AppEnvironment.Read(name => name == "MEETINGNOTES_THEME" ? value : null, null);

        Assert.IsNull(environment.Theme);
    }

    [TestMethod]
    public void WithoutThemeVariableFollowsSystem()
    {
        var environment = AppEnvironment.Read(_ => null, null);

        Assert.IsNull(environment.Theme);
    }

    [TestMethod]
    public void TargetProcessDefaultsToTeams()
    {
        var environment = AppEnvironment.Read(_ => null, null);

        Assert.AreEqual("ms-teams", environment.TargetProcess);
        Assert.IsNull(environment.AudioFiles);
    }

    [TestMethod]
    public void AudioVariablesSetTargetProcessAndAudioFiles()
    {
        var variables = new Dictionary<string, string>
        {
            ["MEETINGNOTES_TARGET_PROCESS"] = "powershell",
            ["MEETINGNOTES_AUDIO_FILES"] = @"D:\Audio",
        };

        var environment = AppEnvironment.Read(variables.GetValueOrDefault, null);

        Assert.AreEqual("powershell", environment.TargetProcess);
        Assert.AreEqual(@"D:\Audio", environment.AudioFiles);
    }

    [TestMethod]
    public void OpenAiBaseUrlDefaultsToOpenAi()
    {
        Assert.AreEqual("https://api.openai.com", AppEnvironment.Read(_ => null, null).OpenAiBaseUrl);
    }

    [TestMethod]
    public void OpenAiBaseUrlVariableOverridesTheDefault()
    {
        var environment = AppEnvironment.Read(name => name == "MEETINGNOTES_OPENAI_BASEURL" ? "http://127.0.0.1:5000" : null, null);

        Assert.AreEqual("http://127.0.0.1:5000", environment.OpenAiBaseUrl);
    }

    [TestMethod]
    public void TeamsFileVariableSetsTheTeamsFile()
    {
        var environment = AppEnvironment.Read(name => name == "MEETINGNOTES_TEAMS_FILE" ? @"D:\Profiles\X\teams.json" : null, null);

        Assert.AreEqual(@"D:\Profiles\X\teams.json", environment.TeamsFile);
    }

    [TestMethod]
    public void WithoutTeamsFileVariableTheRealTeamsIsWatched() =>
        Assert.IsNull(AppEnvironment.Read(_ => null, null).TeamsFile);
}
