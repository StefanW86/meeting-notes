using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.Audio;

public static class AudioRetention
{
    /// <returns>The processing time plus the retention; null when the meeting was not processed.</returns>
    public static DateTimeOffset? DeleteOn(Meeting meeting, int retentionDays) => meeting.ProcessedAt?.AddDays(retentionDays);
}
