namespace MeetingNotes.Core.Teams;

/// <summary>Who Teams showed as speaking during the running recording, sampled on the timeline of the recording.</summary>
public sealed class ActiveSpeakerLog
{
    private const int MajorityPercent = 60;

    private readonly Lock _lock = new();
    private readonly List<(long Ms, string? Name)> _probes = [];
    private long? _meetingId;

    /// <summary>Begins an empty log for the recording of the meeting.</summary>
    public void Start(long meetingId)
    {
        lock (_lock)
        {
            _probes.Clear();
            _meetingId = meetingId;
        }
    }

    /// <summary>Ends the log; later sections of the meeting have no majority.</summary>
    public void Stop()
    {
        lock (_lock)
        {
            _probes.Clear();
            _meetingId = null;
        }
    }

    /// <summary>Ignored without a running recording.</summary>
    public void Add(TimeSpan elapsed, string? name)
    {
        lock (_lock)
        {
            if (_meetingId is not null)
            {
                _probes.Add(((long)elapsed.TotalMilliseconds, name));
            }
        }
    }

    /// <returns>The name shown in at least 60 % of the probes from <paramref name="startMs"/> to <paramref name="endMs"/> of the running recording of the meeting, else null.</returns>
    public string? Majority(long meetingId, int startMs, int endMs)
    {
        lock (_lock)
        {
            if (_meetingId != meetingId)
            {
                return null;
            }

            var inRange = _probes.Where(probe => probe.Ms >= startMs && probe.Ms < endMs).ToList();
            return inRange
                .Where(probe => probe.Name is not null)
                .GroupBy(probe => probe.Name)
                .Where(group => group.Count() * 100 >= inRange.Count * MajorityPercent)
                .Select(group => group.Key)
                .FirstOrDefault();
        }
    }
}
