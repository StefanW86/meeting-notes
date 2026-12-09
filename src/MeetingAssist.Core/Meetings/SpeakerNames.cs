using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.Meetings;

public static class SpeakerNames
{
    public static string Get(IStrings strings, Track track) => strings.Get(track == Track.Me ? "Speaker_Me" : "Speaker_Others");
}
