namespace MeetingAssist.Core.Model;

public sealed record Meeting(
    long Id,
    string Title,
    DateTimeOffset StartedAt,
    long DurationMs,
    MeetingStatus Status,
    ProcessingError? Error,
    int Attempt,
    DateTimeOffset? NextAttemptAt,
    string? Summary,
    bool SummaryEdited,
    DateTimeOffset? ProcessedAt,
    DateTimeOffset? AudioDeletedAt);
