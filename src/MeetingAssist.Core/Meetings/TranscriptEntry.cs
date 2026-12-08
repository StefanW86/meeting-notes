namespace MeetingAssist.Core.Meetings;

/// <summary>The text of one section while it is edited; the time and the speaker stay as they are.</summary>
public sealed class TranscriptEntry(TranscriptLine line)
{
    public TranscriptLine Line { get; } = line;

    public string Text { get; set; } = line.Text;

    public bool IsChanged => Text != Line.Text;

    public string EditorAutomationId => $"SegmentEditor_{Line.Id}";
}
