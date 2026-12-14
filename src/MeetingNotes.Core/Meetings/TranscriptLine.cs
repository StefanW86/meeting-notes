using CommunityToolkit.Mvvm.ComponentModel;
using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.Search;

namespace MeetingNotes.Core.Meetings;

/// <summary>One section of the transcript; the audio bar marks it as selected and as the one being played.</summary>
public sealed partial class TranscriptLine(long id, string time, string speaker, bool isMe, string text, int startMs, int endMs) : ObservableObject
{
    public long Id { get; } = id;

    public string Time { get; } = time;

    public string Speaker { get; } = speaker;

    public bool IsMe { get; } = isMe;

    public string Text { get; } = text;

    /// <summary>The name Teams suggested for the speaker, not yet confirmed; null when there is none.</summary>
    public string? SuggestedName { get; init; }

    public bool HasSuggestion => SuggestedName is not null;

    /// <summary>The speaker as the views show it: a suggestion with a question mark, else <see cref="Speaker"/>; export and summary use <see cref="Speaker"/>.</summary>
    public string SpeakerLabel => SuggestedName is { } name ? $"{name}?" : Speaker;

    /// <summary>The segment still waits for its text.</summary>
    public bool IsOpen { get; init; }

    public int StartMs { get; } = startMs;

    public int EndMs { get; } = endMs;

    /// <summary>Time from the start of the recording and speaker as the transcript shows them.</summary>
    public static TranscriptLine Of(Segment segment, IStrings strings, IReadOnlyList<MeetingSpeaker> speakers, IReadOnlyList<Person> persons) => new(
        segment.Id,
        DurationFormat.Clock(TimeSpan.FromMilliseconds(segment.StartMs)),
        SpeakerNames.Get(strings, segment, speakers, persons),
        segment.Track == Track.Me,
        segment.Text ?? string.Empty,
        segment.StartMs,
        segment.EndMs)
    {
        IsOpen = segment.Text is null,
        SuggestedName = speakers.FirstOrDefault(speaker => speaker.Id == segment.SpeakerId) is { PersonId: null, SuggestedName: { } suggested } ? suggested : null,
    };

    public string SegmentAutomationId => $"Segment_{Id}";

    public string SpeakerAutomationId => $"SegmentSpeaker_{Id}";

    public string ConfirmSpeakerAutomationId => $"ConfirmSpeaker_{Id}";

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
