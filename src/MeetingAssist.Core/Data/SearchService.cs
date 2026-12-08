using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.Data;

public sealed class SearchService(Database database) : ISearchService
{
    private const char MarkStart = '\u0001';
    private const char MarkEnd = '\u0002';
    private const int SnippetLength = 80;

    public IReadOnlyList<SearchHit> Search(string query)
    {
        var match = BuildMatch(query);
        if (match is null)
        {
            return [];
        }

        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT i.meeting_id, i.kind, i.segment_id, highlight(search_index, 0, char({(int)MarkStart}), char({(int)MarkEnd}))
            FROM search_index i
            JOIN meetings m ON m.id = i.meeting_id
            LEFT JOIN segments s ON s.id = i.segment_id
            WHERE search_index MATCH $match
            ORDER BY m.started_at DESC, m.id DESC,
                CASE i.kind WHEN 'Title' THEN 0 WHEN 'Segment' THEN 1 ELSE 2 END, s.start_ms, s.id
            """;
        command.Parameters.AddWithValue("$match", match);
        using var reader = command.ExecuteReader();
        var hits = new List<SearchHit>();
        while (reader.Read())
        {
            hits.Add(ToHit(
                reader.GetInt64(0),
                Enum.Parse<SearchHitKind>(reader.GetString(1)),
                reader.IsDBNull(2) ? null : reader.GetInt64(2),
                reader.GetString(3)));
        }

        return hits;
    }

    /// <summary>Quotes every word so that user input is never parsed as FTS5 syntax; null when no word is searchable.</summary>
    private static string? BuildMatch(string query)
    {
        var words = query
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Where(word => word.Any(char.IsLetterOrDigit))
            .Select(word => $"\"{word.Replace("\"", "\"\"")}\"*")
            .ToList();
        return words.Count == 0 ? null : string.Join(' ', words);
    }

    private static SearchHit ToHit(long meetingId, SearchHitKind kind, long? segmentId, string marked)
    {
        var start = Math.Max(marked.IndexOf(MarkStart), 0);
        var end = marked.IndexOf(MarkEnd, start);
        var matchLength = end < 0 ? 0 : end - start - 1;

        // Positions in the plain text: drop every marker char in front of the first match.
        var plain = marked.Replace(MarkStart.ToString(), "").Replace(MarkEnd.ToString(), "");
        var plainMatch = marked[..start].Count(c => c is not MarkStart and not MarkEnd);
        var from = Math.Clamp(plainMatch - (SnippetLength - matchLength) / 2, 0, Math.Max(plain.Length - SnippetLength, 0));
        // A snippet that starts inside a word would show the word's rest as a word start.
        while (from > 0 && from < plainMatch && char.IsLetterOrDigit(plain[from - 1]))
        {
            from++;
        }

        var snippet = plain.Substring(from, Math.Min(SnippetLength, plain.Length - from));
        return new SearchHit(meetingId, kind, segmentId, snippet, plainMatch - from, matchLength);
    }
}
