using MeetingNotes.Core.Model;
using MeetingNotes.Core.OpenAi;
using MeetingNotes.Core.Recording;

namespace MeetingNotes.Core.Live;

/// <summary>Cuts and transcribes the running recording every 2 seconds; after a failure only the transcription rests.</summary>
public sealed class LiveTranscription
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan RetryWait = TimeSpan.FromSeconds(30);

    private readonly MeetingTranscriber _transcriber;
    private readonly TimeProvider _time;
    private (CancellationTokenSource Stop, Task Loop)? _run;
    private readonly HashSet<long> _running = [];
    private DateTimeOffset _resumeAt;

    public LiveTranscription(RecordingService recording, MeetingTranscriber transcriber, TimeProvider time)
    {
        _transcriber = transcriber;
        _time = time;
        recording.RecordingStarted += (_, _) => Start(recording.Current!.MeetingId);
        recording.RecordingStopped += OnRecordingStopped;
    }

    /// <summary>Raised on a background thread after every new segment, every text and every change of <see cref="Paused"/>.</summary>
    public event EventHandler? Changed;

    /// <summary>Raised once the live run of a stopped recording has ended, so the meeting can go to the processing.</summary>
    public event EventHandler<long>? Stopped;

    /// <summary>Why the transcription rests; null while it runs.</summary>
    public ProcessingError? Paused { get; private set; }

    /// <summary>Whether the live run of the meeting has not ended yet, also after its stop; the processing must leave the meeting alone.</summary>
    public bool IsRunning(long meetingId)
    {
        lock (_running)
        {
            return _running.Contains(meetingId);
        }
    }

    private void Start(long meetingId)
    {
        lock (_running)
        {
            _running.Add(meetingId);
        }

        Paused = null;
        var stop = new CancellationTokenSource();
        _run = (stop, RunAsync(meetingId, stop.Token));
    }

    private async void OnRecordingStopped(object? sender, long meetingId)
    {
        if (_run is { } run)
        {
            _run = null;
            await run.Stop.CancelAsync();
            await run.Loop;
            run.Stop.Dispose();
        }

        lock (_running)
        {
            _running.Remove(meetingId);
        }

        Stopped?.Invoke(this, meetingId);
    }

    private async Task RunAsync(long meetingId, CancellationToken stop)
    {
        try
        {
            // Created before the round, so the next tick counts from the start of this one.
            var tick = Task.Delay(Interval, _time, stop);
            while (true)
            {
                await tick.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
                tick = Task.Delay(Interval, _time, stop);
                // Not cancelled by the stop: a call already sent finishes and stores its text, so the processing does not send it again.
                await RoundAsync(meetingId);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
        }
    }

    private async Task RoundAsync(long meetingId)
    {
        try
        {
            if (_transcriber.Cut(meetingId, final: false))
            {
                OnChanged();
            }
        }
        catch (Exception)
        {
            // Only this round rests; the next one cuts again from the stored segments.
            return;
        }

        try
        {
            if (Paused is not null && _time.GetUtcNow() < _resumeAt)
            {
                return;
            }

            await _transcriber.TranscribeAsync(meetingId, OnChanged, CancellationToken.None);
            Pause(null, DateTimeOffset.MinValue);
        }
        catch (OpenAiException ex)
        {
            Pause(ex.Error, ex.IsRetryable ? _time.GetUtcNow() + RetryWait : DateTimeOffset.MaxValue);
        }
        catch (Exception)
        {
            // The recording must go on; the processing after the stop tries again.
            Pause(ProcessingError.Unknown, DateTimeOffset.MaxValue);
        }
    }

    private void Pause(ProcessingError? error, DateTimeOffset resumeAt)
    {
        _resumeAt = resumeAt;
        if (Paused != error)
        {
            Paused = error;
            OnChanged();
        }
    }

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
