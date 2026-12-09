namespace MeetingAssist.Core.Processing;

/// <summary>Processes stopped meetings one after another: transcription, summary, audio compression, retries.</summary>
public interface IProcessingQueue
{
    /// <summary>Raised on a background thread after every status change and every finished segment.</summary>
    event EventHandler<long>? MeetingChanged;

    /// <summary>Recovers meetings left over by a crash or exit, then starts processing; call once at app start.</summary>
    Task StartAsync();

    /// <summary>Processes the meeting once its turn comes; the meeting must have the status Queued.</summary>
    void Enqueue(long meetingId);

    /// <summary>Queues a failed meeting again at once and resets its attempts.</summary>
    void RetryNow(long meetingId);

    /// <summary>Stops the running processing of this meeting without changing its status; completes once it has ended and writes no more files.</summary>
    Task CancelAsync(long meetingId);
}
