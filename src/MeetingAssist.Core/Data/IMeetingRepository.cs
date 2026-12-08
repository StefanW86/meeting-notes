using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.Data;

public interface IMeetingRepository
{
    long Create(string title, DateTimeOffset startedAt);

    Meeting? Get(long id);

    /// <summary>All meetings, newest first.</summary>
    IReadOnlyList<Meeting> List();

    /// <returns>False, and the old title stays, when the new one is blank.</returns>
    bool SetTitle(long id, string title);

    void SetDuration(long id, long durationMs);

    /// <param name="error">Replaces the stored error; null clears it.</param>
    void SetStatus(long id, MeetingStatus status, ProcessingError? error = null);

    /// <param name="edited">True when the user wrote the summary by hand.</param>
    void SetSummary(long id, string? summary, bool edited = false);

    void SetRetry(long id, int attempt, DateTimeOffset? nextAttemptAt);

    /// <summary>Status Done with the processing time; clears error, attempt and next attempt.</summary>
    void MarkDone(long id, DateTimeOffset processedAt);

    /// <summary>Records that the audio files are gone; transcript and summary stay.</summary>
    void MarkAudioDeleted(long id, DateTimeOffset deletedAt);

    /// <summary>Removes the meeting with its segments and search entries in one transaction.</summary>
    void Delete(long id);
}
