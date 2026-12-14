using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Model;

namespace MeetingNotes.Core.Meetings;

public static class SpeakerNames
{
    public static string Get(IStrings strings, Track track) => strings.Get(track == Track.Me ? "Speaker_Me" : "Speaker_Others");

    public static string Get(IStrings strings, Segment segment, IReadOnlyList<MeetingSpeaker> speakers, IReadOnlyList<Person> persons) =>
        speakers.FirstOrDefault(speaker => speaker.Id == segment.SpeakerId) is not { } found
            ? Get(strings, segment.Track)
            : persons.FirstOrDefault(person => person.Id == found.PersonId)?.Name ?? strings.Format("Speaker_Numbered", found.Number);
}
