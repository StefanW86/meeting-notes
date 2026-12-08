using System.Globalization;
using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.Processing;

/// <summary>The transcript sent for the summary: one line per segment with speech.</summary>
internal static class TranscriptFormatter
{
    public static string Format(IEnumerable<Segment> segments) => string.Join(
        "\n",
        segments
            .Where(segment => !string.IsNullOrWhiteSpace(segment.Text))
            .OrderBy(segment => segment.StartMs)
            .Select(segment => string.Create(
                CultureInfo.InvariantCulture,
                $"[{TimeSpan.FromMilliseconds(segment.StartMs):hh\\:mm\\:ss}] {(segment.Track == Track.Me ? "Ich" : "Andere")}: {segment.Text}")));
}
