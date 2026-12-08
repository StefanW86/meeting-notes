namespace MeetingAssist.Core.Abstractions;

/// <summary>The OpenAI key in the Windows credential store.</summary>
public interface IApiKeyStore
{
    event EventHandler? Changed;

    string? Get();

    void Set(string key);

    void Clear();
}
