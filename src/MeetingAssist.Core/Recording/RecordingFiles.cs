using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.Recording;

public static class RecordingFiles
{
    public static string For(Track track) => track == Track.Me ? "me.wav" : "others.wav";
}
