using MeetingNotes.Core.Model;

namespace MeetingNotes.Core.Data;

public interface IPersonRepository
{
    /// <summary>All persons ordered by name.</summary>
    IReadOnlyList<Person> GetAll();

    /// <summary>Finds a person by trimmed name, ignoring case.</summary>
    Person? FindByName(string name);

    /// <exception cref="ArgumentException">The name is blank.</exception>
    /// <exception cref="Microsoft.Data.Sqlite.SqliteException">The name is taken.</exception>
    long Create(string name);

    /// <summary>False, and nothing changes, when the name is blank or taken by another person.</summary>
    bool Rename(long id, string name);

    /// <summary>Moves the speakers and voiceprints of the source to the target and removes the source.</summary>
    void Merge(long sourceId, long targetId);

    /// <summary>Removes the person and the voiceprints; their speakers stay, unassigned.</summary>
    void Delete(long id);

    /// <summary>The number of distinct meetings with a speaker of this person.</summary>
    int MeetingCount(long id);

    IReadOnlyList<Voiceprint> GetVoiceprints();
}
