using System.Text.RegularExpressions;
using Markdig;

namespace MeetingAssist.Core.Meetings;

/// <summary>The one place that knows the Markdown form of a meeting.</summary>
public static partial class MeetingExport
{
    /// <param name="dateText">The line below the title, for example "Dienstag, 8. Dezember 2026 · 10:00–10:52".</param>
    /// <returns>For one part just its content; for both the whole document, without a summary section when there is none.</returns>
    public static string ToMarkdown(ExportParts parts, string title, string dateText, string? summary, IEnumerable<TranscriptLine> lines)
    {
        var transcript = string.Join("\n\n", lines.Where(line => !string.IsNullOrWhiteSpace(line.Text)).Select(line => $"**[{line.Time}] {line.Speaker}:** {line.Text}"));
        return parts switch
        {
            ExportParts.Summary => summary ?? string.Empty,
            ExportParts.Transcript => transcript,
            _ => string.Join("\n\n", new[]
            {
                $"# {title}",
                dateText,
                string.IsNullOrEmpty(summary) ? null : $"## Zusammenfassung\n\n{SummaryHeading().Replace(summary, "### ")}",
                transcript.Length == 0 ? null : $"## Transkript\n\n{transcript}",
            }.OfType<string>()),
        };
    }

    private static readonly MarkdownPipeline HtmlPipeline = new MarkdownPipelineBuilder().DisableHtml().Build();

    /// <summary>Raw HTML in the texts is shown as text, not passed on.</summary>
    public static string ToHtml(string markdown) => Markdown.ToHtml(markdown, HtmlPipeline);

    [GeneratedRegex("^## ", RegexOptions.Multiline)]
    private static partial Regex SummaryHeading();
}
