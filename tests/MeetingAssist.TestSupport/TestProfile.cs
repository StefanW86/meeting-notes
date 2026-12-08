using MeetingAssist.Platform;

namespace MeetingAssist.TestSupport;

/// <summary>A temporary profile folder per test (%TEMP%\MeetingAssist.Test.&lt;guid&gt;), deleted on dispose.</summary>
public sealed class TestProfile : IDisposable
{
    private ApiKeyStore? apiKeys;

    private TestProfile(string folder) => Folder = folder;

    public string Folder { get; }

    public static TestProfile Create()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"MeetingAssist.Test.{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        return new TestProfile(folder);
    }

    /// <summary>The profile's own vault entry (MeetingAssist:&lt;folder name&gt;), removed on dispose.</summary>
    public ApiKeyStore ApiKeys => apiKeys ??= new ApiKeyStore(Folder);

    /// <summary>Puts the stub key <c>sk-test</c> into the profile's vault entry.</summary>
    public void StoreStubKey() => ApiKeys.Set("sk-test");

    public void Dispose()
    {
        apiKeys?.Clear();
        if (Directory.Exists(Folder))
        {
            Directory.Delete(Folder, recursive: true);
        }
    }
}
