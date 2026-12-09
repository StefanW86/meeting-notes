using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.Recording;

public interface IRecordingSession
{
    TimeSpan Elapsed { get; }

    /// <summary>The configured microphone was missing, the default communication device is recorded instead.</summary>
    bool UsedFallbackMicrophone { get; }

    /// <summary>Peak level per track since the last report, about ten times per second.</summary>
    event EventHandler<TrackLevels>? Levels;

    /// <summary>A source stopped delivering; its track is filled with silence until the recording stops. Raised once per track.</summary>
    event EventHandler<Track>? TrackFailed;

    /// <returns>The duration of the recording.</returns>
    Task<TimeSpan> StopAsync();
}
