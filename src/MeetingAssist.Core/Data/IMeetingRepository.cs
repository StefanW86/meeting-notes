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

    void SetSummary(long id, string? summary);

    /// <summary>Removes the meeting with its segments and search entries in one transaction.</summary>
    void Delete(long id);
}
