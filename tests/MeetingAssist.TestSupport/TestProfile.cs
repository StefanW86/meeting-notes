namespace MeetingAssist.TestSupport;

/// <summary>A temporary profile folder per test (%TEMP%\MeetingAssist.Test.&lt;guid&gt;), deleted on dispose.</summary>
public sealed class TestProfile : IDisposable
{
    private TestProfile(string folder) => Folder = folder;

    public string Folder { get; }

    public static TestProfile Create() => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}
