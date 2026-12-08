#pragma warning disable CS9113, CS0067 // skeleton until implemented
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Data;

namespace MeetingAssist.Core.Processing;

public sealed class ProcessingQueue(
    MeetingProcessor processor, IMeetingRepository meetings, IApiKeyStore apiKeys, TimeProvider time, string profileFolder)
    : IProcessingQueue, IAsyncDisposable
{
    public event EventHandler<long>? MeetingChanged;

    public Task StartAsync() => throw new NotImplementedException();

    public void Enqueue(long meetingId) => throw new NotImplementedException();

    public void RetryNow(long meetingId) => throw new NotImplementedException();

    public void Cancel(long meetingId) => throw new NotImplementedException();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
