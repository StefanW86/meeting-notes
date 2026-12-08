using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.Data;

public interface ISearchService
{
    /// <summary>Hits for titles, segments and summaries where every word of the query starts a word; newest meeting first.</summary>
    IReadOnlyList<SearchHit> Search(string query);
}
