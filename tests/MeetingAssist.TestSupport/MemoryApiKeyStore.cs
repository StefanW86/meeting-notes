using MeetingAssist.Core.Abstractions;

namespace MeetingAssist.TestSupport;

/// <summary>The key in memory: for tests that do not test the Windows vault, whose synchronous access stalls for seconds under load.</summary>
public sealed class MemoryApiKeyStore(string? key = null) : IApiKeyStore
{
    private volatile string? _key = key;

    public event EventHandler? Changed;

    public string? Get() => _key;

    public void Set(string key)
    {
        _key = key;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        _key = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
