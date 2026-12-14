using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.OpenAi;
using MeetingNotes.Core.Recording;

namespace MeetingNotes.Core.Processing;

/// <summary>Picks the next due meeting from the database (oldest first) and processes one at a time. <paramref name="recordingMeetingId"/> is the meeting still being recorded or live-transcribed; it is left alone.</summary>
public sealed class ProcessingQueue(
    MeetingProcessor processor,
    IMeetingRepository meetings,
    IApiKeyStore apiKeys,
    TimeProvider time,
    string profileFolder,
    Func<long?> recordingMeetingId)
    : IProcessingQueue, IAsyncDisposable
{
    private const long MinRecordingMs = 1000;

    private readonly SemaphoreSlim _wake = new(0);
    private readonly CancellationTokenSource _stopping = new();
    private readonly Lock _lock = new();
    private readonly HashSet<long> _cancelled = [];
    private (long MeetingId, CancellationTokenSource Cancellation, Task Finished)? _running;
    private Task _loop = Task.CompletedTask;
    private int _keyChanges;

    public event EventHandler<long>? MeetingChanged;

    public async Task StartAsync()
    {
        await Task.Run(RecoverInterrupted);
        apiKeys.Changed += OnApiKeyChanged;
        _loop = Task.Run(RunAsync);
    }

    public void Enqueue(long meetingId)
    {
        Revive(meetingId);
        _wake.Release();
    }

    public void RetryNow(long meetingId)
    {
        if (meetings.Get(meetingId)?.Status != MeetingStatus.Failed)
        {
            return;
        }

        Revive(meetingId);
        meetings.SetRetry(meetingId, 0, null);
        Requeue(meetingId);
        _wake.Release();
    }

    public Task CancelAsync(long meetingId)
    {
        lock (_lock)
        {
            // Also when it has not started yet: the loop must not pick it up before the caller has removed it.
            _cancelled.Add(meetingId);
            if (_running is { } running && running.MeetingId == meetingId)
            {
                running.Cancellation.Cancel();
                return running.Finished;
            }
        }

        return Task.CompletedTask;
    }

    private void Revive(long meetingId)
    {
        lock (_lock)
        {
            _cancelled.Remove(meetingId);
        }
    }

    public async ValueTask DisposeAsync()
    {
        apiKeys.Changed -= OnApiKeyChanged;
        await _stopping.CancelAsync();
        await _loop;
        _stopping.Dispose();
        _wake.Dispose();
    }

    private void RecoverInterrupted()
    {
        // The folders first: a recording that starts in between has a folder, but is not in the list read afterwards.
        var folders = ListAudioFolders();
        var all = meetings.List();
        RemoveOrphanedAudio(folders, all);
        // The shortcut works before the recovery has run: a recording started meanwhile is not an interrupted one.
        var recording = recordingMeetingId();
        foreach (var meeting in all.Where(meeting => meeting.Id != recording))
        {
            try
            {
                switch (meeting.Status)
                {
                    case MeetingStatus.Recording:
                        RecoverRecording(meeting.Id);
                        break;
                    case MeetingStatus.Transcribing or MeetingStatus.Summarizing:
                        meetings.SetStatus(meeting.Id, MeetingStatus.Queued);
                        break;
                }
            }
            catch (Exception)
            {
                // One broken meeting must not keep the app from starting.
                Fail(meeting.Id, ProcessingError.Unknown, retryable: false, retryAfter: null);
            }
        }
    }

    private List<string> ListAudioFolders()
    {
        var audioFolder = Path.Combine(profileFolder, "audio");
        return Directory.Exists(audioFolder) ? [.. Directory.EnumerateDirectories(audioFolder)] : [];
    }

    /// <summary>A deleted meeting whose folder could not be removed at the time leaves it behind.</summary>
    private void RemoveOrphanedAudio(List<string> folders, IEnumerable<Meeting> all)
    {
        var known = all.Select(meeting => Path.GetFileName(new MeetingAudio(profileFolder, meeting.Id).Folder)).ToHashSet();
        foreach (var folder in folders.Where(folder => !known.Contains(Path.GetFileName(folder))))
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Tried again at the next start.
            }
        }
    }

    private void RecoverRecording(long meetingId)
    {
        var audio = new MeetingAudio(profileFolder, meetingId);
        var durationMs = audio.RepairWavs();
        if (durationMs < MinRecordingMs)
        {
            meetings.Delete(meetingId);
            if (Directory.Exists(audio.Folder))
            {
                Directory.Delete(audio.Folder, recursive: true);
            }

            return;
        }

        meetings.SetDuration(meetingId, durationMs);
        meetings.SetStatus(meetingId, MeetingStatus.Queued);
    }

    private void OnApiKeyChanged(object? sender, EventArgs e)
    {
        if (apiKeys.Get() is null)
        {
            return;
        }

        Interlocked.Increment(ref _keyChanges);
        foreach (var meeting in meetings.List())
        {
            if (meeting is { Status: MeetingStatus.Failed, Error: ProcessingError.MissingKey or ProcessingError.InvalidKey })
            {
                Requeue(meeting.Id);
            }
        }

        _wake.Release();
    }

    private void Requeue(long meetingId)
    {
        meetings.SetStatus(meetingId, MeetingStatus.Queued);
        MeetingChanged?.Invoke(this, meetingId);
    }

    private async Task RunAsync()
    {
        try
        {
            while (true)
            {
                var now = time.GetUtcNow();
                HashSet<long> cancelled;
                lock (_lock)
                {
                    // A deleted meeting needs no mark any more, and its id may be used again.
                    _cancelled.RemoveWhere(id => meetings.Get(id) is null);
                    cancelled = [.. _cancelled];
                }

                var all = meetings.List();

                var busy = recordingMeetingId();
                var active = all.Where(meeting => !cancelled.Contains(meeting.Id)).ToList();
                var next = active
                    .Where(meeting => meeting.Id != busy)
                    .Where(meeting => meeting.Status == MeetingStatus.Queued || (meeting.Status == MeetingStatus.Failed && meeting.NextAttemptAt <= now))
                    .OrderBy(meeting => meeting.StartedAt)
                    .ThenBy(meeting => meeting.Id)
                    .FirstOrDefault();
                if (next is not null)
                {
                    await ProcessAsync(next);
                    continue;
                }

                await WaitAsync(active.Where(meeting => meeting.Status == MeetingStatus.Failed).Min(meeting => meeting.NextAttemptAt));
            }
        }
        catch (OperationCanceledException) when (_stopping.IsCancellationRequested)
        {
        }
    }

    /// <summary>Waits for <see cref="_wake"/> or until <paramref name="dueAt"/>.</summary>
    private async Task WaitAsync(DateTimeOffset? dueAt)
    {
        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(_stopping.Token);
        var woken = _wake.WaitAsync(waiting.Token);
        var due = dueAt is { } at ? Task.Delay(at - time.GetUtcNow() is { Ticks: > 0 } wait ? wait : TimeSpan.Zero, time, waiting.Token) : Task.Delay(Timeout.Infinite, waiting.Token);
        // The delay counts from its creation; time that passed since dueAt was read would otherwise be waited twice.
        if (dueAt is null || time.GetUtcNow() < dueAt)
        {
            await Task.WhenAny(woken, due);
        }

        await waiting.CancelAsync();
        _stopping.Token.ThrowIfCancellationRequested();
    }

    private async Task ProcessAsync(Meeting meeting)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(_stopping.Token);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_lock)
        {
            if (_cancelled.Contains(meeting.Id))
            {
                return;
            }

            _running = (meeting.Id, cancellation, finished.Task);
        }

        var keyChanges = Volatile.Read(ref _keyChanges);
        try
        {
            await processor.ProcessAsync(meeting.Id, () => MeetingChanged?.Invoke(this, meeting.Id), cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // Cancelled for deletion or app exit: the status stays, a restart continues.
        }
        catch (OpenAiException ex)
        {
            Fail(meeting.Id, ex.Error, ex.IsRetryable, ex.RetryAfter);
            if (ex.Error is ProcessingError.MissingKey or ProcessingError.InvalidKey
                && (Volatile.Read(ref _keyChanges) != keyChanges || (ex.Error == ProcessingError.MissingKey && apiKeys.Get() is not null)))
            {
                // The key was saved while this run was still using the old state: OnApiKeyChanged did not see the meeting as failed.
                Requeue(meeting.Id);
            }
        }
        catch (Exception)
        {
            Fail(meeting.Id, ProcessingError.Unknown, retryable: false, retryAfter: null);
        }
        finally
        {
            lock (_lock)
            {
                _running = null;
            }

            finished.SetResult();
        }

        _stopping.Token.ThrowIfCancellationRequested();
    }

    private void Fail(long meetingId, ProcessingError error, bool retryable, TimeSpan? retryAfter)
    {
        if (meetings.Get(meetingId) is not { } meeting)
        {
            return;
        }

        var attempt = retryable ? meeting.Attempt + 1 : meeting.Attempt;
        var wait = retryable ? RetryPolicy.Delay(attempt, retryAfter) : null;
        meetings.SetRetry(meetingId, attempt, time.GetUtcNow() + wait);
        meetings.SetStatus(meetingId, MeetingStatus.Failed, error);
        MeetingChanged?.Invoke(this, meetingId);
    }
}
