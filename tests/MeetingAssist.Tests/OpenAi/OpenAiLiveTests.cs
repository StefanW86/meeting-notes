using MeetingAssist.Core.OpenAi;
using MeetingAssist.Platform;
using MeetingAssist.TestSupport;

namespace MeetingAssist.Tests.OpenAi;

/// <summary>Against the real OpenAI API; needs OPENAI_API_KEY and costs a few cents.</summary>
[TestClass]
[TestCategory("Live")]
[ExplicitCategory("Live")]
public sealed class OpenAiLiveTests
{
    private const string BaseUrl = "https://api.openai.com";

    private static string Key => Environment.GetEnvironmentVariable("OPENAI_API_KEY")
        ?? throw new AssertInconclusiveException("OPENAI_API_KEY is not set.");

    private static OpenAiClient CreateClient(TestProfile profile)
    {
        profile.ApiKeys.Set(Key);
        return new OpenAiClient(BaseUrl, profile.ApiKeys, timeout: null);
    }

    [TestMethod]
    public async Task KeyIsValid()
    {
        using var profile = TestProfile.Create();

        Assert.AreEqual(KeyValidationResult.Valid, await CreateClient(profile).ValidateKeyAsync(Key));
    }

    [TestMethod]
    public async Task SpokenGermanSentenceIsTranscribed()
    {
        using var profile = TestProfile.Create();
        // sprache-de.wav: 1 s silence, "Wir besprechen heute den Projektplan.", 2 s silence, "Bitte sende mir die Unterlagen bis Freitag."
        await using var wav = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Assets", "sprache-de.wav"));

        var text = await CreateClient(profile).TranscribeAsync(wav, previousText: null);

        Console.WriteLine($"Transcript: {text}");
        Assert.Contains("Projektplan", text, StringComparison.OrdinalIgnoreCase);
    }

    [TestMethod]
    public async Task SilenceYieldsEmptyOrShortText()
    {
        using var profile = TestProfile.Create();
        var path = Path.Combine(profile.Folder, "silence.wav");
        TestAudio.WriteWav(path, (0, 3));
        await using var wav = File.OpenRead(path);

        var text = await CreateClient(profile).TranscribeAsync(wav, previousText: null);

        Console.WriteLine($"Silence transcript: '{text}'");
        Assert.IsLessThan(10, text.Length);
    }

    [TestMethod]
    public async Task ThreeLinesAreSummarized()
    {
        using var profile = TestProfile.Create();

        var markdown = await CreateClient(profile).SummarizeAsync(
            "Anna: Der Release ist am Freitag.\nBen: Ich teste bis Donnerstag.\nAnna: Dann entscheiden wir am Freitag.",
            "Fasse das Gespräch in Stichpunkten zusammen.");

        Console.WriteLine($"Summary: {markdown}");
        Assert.IsFalse(string.IsNullOrWhiteSpace(markdown));
    }
}
