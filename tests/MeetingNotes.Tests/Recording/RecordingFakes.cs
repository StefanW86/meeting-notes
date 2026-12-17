using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.Navigation;
using MeetingNotes.Core.Recording;

namespace MeetingNotes.Tests.Recording;

internal sealed class FakeSession : IRecordingSession
{
    public TimeSpan Elapsed { get; set; }

    public bool UsedFallbackMicrophone { get; set; }

    public bool MicrophoneMuted { get; private set; }

    public void SetMicrophoneMuted(bool muted) => MicrophoneMuted = muted;

    public event EventHandler<TrackLevels>? Levels;

    public event EventHandler<Track>? TrackFailed;

    public void RaiseLevels(double me, double others) => Levels?.Invoke(this, new TrackLevels(me, others));

    public void RaiseTrackFailed(Track track) => TrackFailed?.Invoke(this, track);

    public Exception? StopFailWith { get; set; }

    public int StopCalls { get; private set; }

    /// <summary>When set, the stop stays open until this is completed.</summary>
    public TaskCompletionSource? StopGate { get; set; }

    public async Task<TimeSpan> StopAsync()
    {
        StopCalls++;
        if (StopGate is { } gate)
        {
            await gate.Task;
        }

        return StopFailWith is null ? Elapsed : throw StopFailWith;
    }
}

internal sealed class FakeRecorder : IAudioRecorder
{
    public FakeSession Session { get; } = new();

    public Exception? FailWith { get; set; }

    public TaskCompletionSource? StartGate { get; set; }

    public RecordingTarget? Target { get; private set; }

    public string? Folder { get; private set; }

    public bool FolderExisted { get; private set; }

    public async Task<IRecordingSession> StartAsync(RecordingTarget target, string folder)
    {
        Target = target;
        Folder = folder;
        FolderExisted = Directory.Exists(folder);
        if (StartGate is { } gate)
        {
            await gate.Task;
        }

        return FailWith is null ? Session : throw FailWith;
    }
}

internal sealed class FakeLocator : ITargetProcessLocator
{
    public int? ProcessId { get; set; } = 4711;

    public int? Find() => ProcessId;
}

internal sealed class FakeWindowTitle : ITeamsWindowTitle
{
    public List<string> Titles { get; } = [];

    public IReadOnlyList<string> FindTitles(int processId) => Titles;
}

internal sealed class FakeDevices : IAudioDevices
{
    public IReadOnlyList<AudioDevice> GetMicrophones() => [new("mic-1", "Headset")];

    public AudioDevice? GetDefaultCommunicationMicrophone() => new("mic-default", "Standardmikrofon");
}

internal sealed class InlineDispatcher : IDispatcher
{
    public void Post(Action action) => action();
}

internal sealed class FakeClipboard : IClipboard
{
    public string? Text { get; private set; }

    public string? Html { get; private set; }

    public void SetText(string text) => Text = text;

    public void SetTextAndHtml(string text, string html)
    {
        Text = text;
        Html = html;
    }
}

internal sealed class FakeFileSaveDialog : IFileSaveDialog
{
    public string? Path { get; set; }

    public string? SuggestedName { get; private set; }

    public Task<string?> PickMarkdownFileAsync(string suggestedName)
    {
        SuggestedName = suggestedName;
        return Task.FromResult(Path);
    }
}

internal sealed class FakeDialogs : IDialogService
{
    public List<RecordingStartResult> Shown { get; } = [];

    public int StopFailedShown { get; private set; }

    public bool Retry { get; set; }

    public Action? OnShown { get; set; }

    public Task<bool> ShowStartFailedAsync(RecordingStartResult failure)
    {
        Shown.Add(failure);
        OnShown?.Invoke();
        return Task.FromResult(Retry);
    }

    public bool ConfirmDelete { get; set; }

    public string? DeletePrompted { get; private set; }

    public Task<bool> ConfirmDeleteMeetingAsync(string title)
    {
        DeletePrompted = title;
        return Task.FromResult(ConfirmDelete);
    }

    public bool ConfirmRegenerate { get; set; }

    public int RegeneratePrompts { get; private set; }

    public Task<bool> ConfirmRegenerateSummaryAsync()
    {
        RegeneratePrompts++;
        return Task.FromResult(ConfirmRegenerate);
    }

    public bool ConfirmDiscard { get; set; }

    public int DiscardPrompts { get; private set; }

    public Task<bool> ConfirmDiscardChangesAsync()
    {
        DiscardPrompts++;
        return Task.FromResult(ConfirmDiscard);
    }

    public bool ConfirmExit { get; set; }

    public int ExitPrompts { get; private set; }

    /// <summary>When set, the exit prompt stays open until this is completed.</summary>
    public TaskCompletionSource<bool>? ExitAnswer { get; set; }

    public Task<bool> ConfirmStopAndExitAsync()
    {
        ExitPrompts++;
        OnShown?.Invoke();
        return ExitAnswer?.Task ?? Task.FromResult(ConfirmExit);
    }

    /// <summary>The name the user types into the rename dialog; null cancels.</summary>
    public string? PersonNameAnswer { get; set; }

    /// <summary>What the rename dialog showed for <see cref="PersonNameAnswer"/>; the dialog stays open then, and the fake cancels.</summary>
    public string? PersonNameError { get; private set; }

    public Task<string?> AskPersonNameAsync(string currentName, Func<string, string?> validate)
    {
        PersonNameError = PersonNameAnswer is null ? null : validate(PersonNameAnswer);
        return Task.FromResult(PersonNameError is null ? PersonNameAnswer : null);
    }

    public long? MergeTargetId { get; set; }

    public IReadOnlyList<Person>? MergeCandidates { get; private set; }

    public Task<long?> ChooseMergeTargetAsync(string name, IReadOnlyList<Person> candidates)
    {
        MergeCandidates = candidates;
        return Task.FromResult(MergeTargetId);
    }

    public bool ConfirmDeletePerson { get; set; }

    public Task<bool> ConfirmDeletePersonAsync(string name) => Task.FromResult(ConfirmDeletePerson);

    public Task ShowStopFailedAsync()
    {
        StopFailedShown++;
        return Task.CompletedTask;
    }
}

internal sealed class FakeNavigation : INavigationService
{
    public List<(NavigationTarget Target, object? Parameter)> Visited { get; } = [];

    public event EventHandler<NavigatedEventArgs>? Navigated;

    public void NavigateTo(NavigationTarget target, object? parameter = null)
    {
        Visited.Add((target, parameter));
        Navigated?.Invoke(this, new NavigatedEventArgs(target, parameter));
    }
}
