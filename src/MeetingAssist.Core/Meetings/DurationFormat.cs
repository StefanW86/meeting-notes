using MeetingAssist.Core.Abstractions;

namespace MeetingAssist.Core.Meetings;

public static class DurationFormat
{
    /// <summary>"hh:mm:ss".</summary>
    public static string Clock(TimeSpan time) => time.ToString(@"hh\:mm\:ss", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>"52 Min", from 60 minutes "1 Std 12 Min"; at least one minute.</summary>
    public static string Format(IStrings strings, long durationMs)
    {
        var minutes = Math.Max(1, (int)Math.Round(durationMs / 60_000.0, MidpointRounding.AwayFromZero));
        return minutes < 60
            ? strings.Format("Duration_Minutes", minutes)
            : strings.Format("Duration_HoursMinutes", minutes / 60, minutes % 60);
    }
}
