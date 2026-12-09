using MeetingNotes.Core.Model;

namespace MeetingNotes.Core.Recording;

public static class RecordingFiles
{
    public static string For(Track track) => track == Track.Me ? "me.wav" : "others.wav";
}
