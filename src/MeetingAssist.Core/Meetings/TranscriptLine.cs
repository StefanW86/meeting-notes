using CommunityToolkit.Mvvm.ComponentModel;
using MeetingAssist.Core.Search;

namespace MeetingAssist.Core.Meetings;

/// <summary>One section of the transcript; the audio bar marks it as selected and as the one being played.</summary>
public sealed partial class TranscriptLine(long id, string time, string speaker, bool isMe, string text, int startMs, int endMs) : ObservableObject
{
    public long Id { get; } = id;

    public string Time { get; } = time;

    public string Speaker { get; } = speaker;

    public bool IsMe { get; } = isMe;

    public string Text { get; } = text;

    public int StartMs { get; } = startMs;

    public int EndMs { get; } = endMs;

    public string SegmentAutomationId => $"Segment_{Id}";

    public string SpeakerAutomationId => $"SegmentSpeaker_{Id}";

    public string PlaySegmentAutomationId => $"PlaySegment_{Id}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHighlighted))]
    public partial bool IsSelected { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHighlighted))]
    public partial bool IsActive { get; set; }

    public bool IsHighlighted => IsSelected || IsActive;

    /// <summary>Where the search query occurs in <see cref="Text"/>.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<TextRange> Highlights { get; set; } = [];
}
