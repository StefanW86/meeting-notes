using MeetingAssist.Core.Processing;

namespace MeetingAssist.Tests.Meetings;

internal sealed class FakeQueue : IProcessingQueue
{
    public event EventHandler<long>? MeetingChanged;

    public List<long> Cancelled { get; } = [];

    public List<long> Retried { get; } = [];

    public void Raise(long meetingId) => MeetingChanged?.Invoke(this, meetingId);

    public Task StartAsync() => Task.CompletedTask;

    public void Enqueue(long meetingId)
    {
    }

    public void RetryNow(long meetingId) => Retried.Add(meetingId);

    /// <summary>The processing that is still running when the meeting is cancelled; completes the cancel.</summary>
    public Task Running { get; set; } = Task.CompletedTask;

    public Task CancelAsync(long meetingId)
    {
        Cancelled.Add(meetingId);
        return Running;
    }
}
