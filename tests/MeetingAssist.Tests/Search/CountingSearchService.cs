using MeetingAssist.Core.Data;
using MeetingAssist.Core.Model;

namespace MeetingAssist.Tests.Search;

/// <summary>Remembers the queries; answers from <see cref="Override"/> when set, else from the real service.</summary>
internal sealed class CountingSearchService(ISearchService inner) : ISearchService
{
    public List<string> Queries { get; } = [];

    public IReadOnlyList<SearchHit>? Override { get; set; }

    public IReadOnlyList<SearchHit> Search(string query)
    {
        Queries.Add(query);
        return Override ?? inner.Search(query);
    }
}
