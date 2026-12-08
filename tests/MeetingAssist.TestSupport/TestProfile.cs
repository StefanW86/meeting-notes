namespace MeetingAssist.TestSupport;

/// <summary>A temporary profile folder per test (%TEMP%\MeetingAssist.Test.&lt;guid&gt;), deleted on dispose.</summary>
public sealed class TestProfile : IDisposable
{
    private TestProfile(string folder) => Folder = folder;

    public string Folder { get; }

    public static TestProfile Create()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"MeetingAssist.Test.{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        return new TestProfile(folder);
    }

    public void Dispose()
    {
        if (Directory.Exists(Folder))
        {
            Directory.Delete(Folder, recursive: true);
        }
    }
}
