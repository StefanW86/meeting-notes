using System.Text;

namespace MeetingAssist.Core.Search;

/// <summary>Finds what the search finds: word starts, ignoring case and umlaut spelling.</summary>
public static class SearchHighlighter
{
    /// <returns>One range per word start that a word of the query matches (the longest match), in text order.</returns>
    public static IReadOnlyList<TextRange> FindRanges(string text, string query)
    {
        var words = Words(Fold(query));
        if (words.Count == 0)
        {
            return [];
        }

        var folded = Fold(text);
        var ranges = new List<TextRange>();
        for (var start = 0; start < folded.Length; start++)
        {
            if (!char.IsLetterOrDigit(folded[start]) || (start > 0 && char.IsLetterOrDigit(folded[start - 1])))
            {
                continue;
            }

            var length = words.Where(word => folded.AsSpan(start).StartsWith(word, StringComparison.Ordinal)).Select(word => word.Length).DefaultIfEmpty(0).Max();
            if (length > 0)
            {
                ranges.Add(new TextRange(start, length));
            }
        }

        return ranges;
    }

    private static List<string> Words(string folded)
    {
        var words = new List<string>();
        var word = new StringBuilder();
        foreach (var c in folded.Append(' '))
        {
            if (char.IsLetterOrDigit(c))
            {
                word.Append(c);
            }
            else if (word.Length > 0)
            {
                words.Add(word.ToString());
                word.Clear();
            }
        }

        return words;
    }

    /// <summary>Lower case without diacritics; one character stays one character, so positions carry over to the original.</summary>
    private static string Fold(string text) => string.Create(text.Length, text, static (buffer, source) =>
    {
        for (var i = 0; i < source.Length; i++)
        {
            var c = source[i];
            if (c >= 0x80)
            {
                c = c.ToString().Normalize(NormalizationForm.FormD)[0];
            }

            buffer[i] = char.ToLowerInvariant(c);
        }
    });
}
