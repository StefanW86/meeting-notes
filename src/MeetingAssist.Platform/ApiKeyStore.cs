using MeetingAssist.Core.Abstractions;
using Windows.Security.Credentials;

namespace MeetingAssist.Platform;

/// <summary>The OpenAI key in the Windows credential store (PasswordVault).</summary>
public sealed class ApiKeyStore : IApiKeyStore
{
    private const string Resource = "MeetingAssist";
    private const string UserName = "OpenAI";
    private const int ElementNotFound = unchecked((int)0x80070490);

    private readonly PasswordVault vault = new();
    private readonly string resource;

    /// <param name="profileFolder">The test profile folder, or null for the real entry; a profile gets its own entry so tests never touch the user's key.</param>
    public ApiKeyStore(string? profileFolder = null) =>
        resource = profileFolder is null ? Resource : $"{Resource}:{Path.GetFileName(profileFolder)}";

    public event EventHandler? Changed;

    public string? Get()
    {
        var credential = Find();
        if (credential is null)
        {
            return null;
        }

        credential.RetrievePassword();
        return credential.Password;
    }

    public void Set(string key)
    {
        vault.Add(new PasswordCredential(resource, UserName, key));
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        if (Find() is { } credential)
        {
            vault.Remove(credential);
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private PasswordCredential? Find()
    {
        try
        {
            return vault.Retrieve(resource, UserName);
        }
        catch (Exception ex) when (ex.HResult == ElementNotFound)
        {
            return null;
        }
    }
}
