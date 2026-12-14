using MeetingNotes.Core.Data;
using MeetingNotes.Core.Recording;

namespace MeetingNotes.Core.Teams;

/// <summary>Takes what Teams shows during a recording: the participants into the meeting, the active speaker into the log.</summary>
public sealed class ParticipantCollector
{
    private readonly RecordingService _recording;
    private readonly IParticipantRepository _participants;
    private readonly ActiveSpeakerLog _log;
    private readonly Lock _lock = new();

    // Every name seen in this recording, so one removed by hand stays away although Teams still reports it.
    private readonly HashSet<string> _seen = new(StringComparer.OrdinalIgnoreCase);

    public ParticipantCollector(RecordingService recording, MeetingWatcher watcher, IParticipantRepository participants, ActiveSpeakerLog log)
    {
        _recording = recording;
        _participants = participants;
        _log = log;
        recording.RecordingStarted += (_, _) => OnRecordingStarted(recording.Current!.MeetingId);
        recording.RecordingStopped += (_, _) => _log.Stop();
        watcher.SnapshotRead += (_, snapshot) => OnSnapshot(snapshot);
    }

    /// <summary>Raised on a background thread after names were added to the meeting.</summary>
    public event EventHandler? Changed;

    private void OnRecordingStarted(long meetingId)
    {
        lock (_lock)
        {
            _seen.Clear();
        }

        _log.Start(meetingId);
    }

    private void OnSnapshot(TeamsMeetingSnapshot? snapshot)
    {
        if (snapshot is null || _recording.Current is not { } current)
        {
            return;
        }

        _log.Add(_recording.Elapsed, snapshot.ActiveSpeaker);
        var added = false;
        lock (_lock)
        {
            foreach (var name in snapshot.Participants.Select(name => name.Trim()).Where(_seen.Add))
            {
                added |= _participants.Add(current.MeetingId, name);
            }
        }

        if (added)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
