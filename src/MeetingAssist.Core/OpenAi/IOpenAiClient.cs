namespace MeetingAssist.Core.OpenAi;

public interface IOpenAiClient
{
    /// <param name="wav">WAV, 16 kHz mono 16 bit.</param>
    /// <param name="previousText">Transcript of the preceding segment; its tail steers the model, or null.</param>
    /// <returns>The text; empty when nothing was spoken.</returns>
    Task<string> TranscribeAsync(Stream wav, string? previousText, CancellationToken cancellationToken = default);

    /// <returns>The summary as Markdown.</returns>
    Task<string> SummarizeAsync(string transcript, string instructions, CancellationToken cancellationToken = default);

    /// <summary>Checks <paramref name="key"/> without storing it.</summary>
    Task<KeyValidationResult> ValidateKeyAsync(string key, CancellationToken cancellationToken = default);
}
