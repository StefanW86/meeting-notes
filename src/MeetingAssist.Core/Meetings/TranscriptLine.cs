namespace MeetingAssist.Core.Meetings;

public sealed record TranscriptLine(long Id, string Time, string Speaker, bool IsMe, string Text)
{
    public string SegmentAutomationId => $"Segment_{Id}";

    public string SpeakerAutomationId => $"SegmentSpeaker_{Id}";
}
