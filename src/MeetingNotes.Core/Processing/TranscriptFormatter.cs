using System.Globalization;
using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Meetings;
using MeetingNotes.Core.Model;

namespace MeetingNotes.Core.Processing;

/// <summary>The transcript sent for the summary: one line per segment with speech.</summary>
internal static class TranscriptFormatter
{
    public static string Format(IEnumerable<Segment> segments, IStrings strings, IReadOnlyList<MeetingSpeaker> speakers, IReadOnlyList<Person> persons) => string.Join(
        "\n",
        segments
            .Where(segment => !string.IsNullOrWhiteSpace(segment.Text))
            .OrderBy(segment => segment.StartMs)
            .Select(segment => string.Create(
                CultureInfo.InvariantCulture,
                $"[{TimeSpan.FromMilliseconds(segment.StartMs):hh\\:mm\\:ss}] {SpeakerNames.Get(strings, segment, speakers, persons)}: {segment.Text}")));
}
