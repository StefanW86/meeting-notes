namespace MeetingAssist.Core.Search;

/// <summary>A stretch of a text, as <c>TextHighlighter</c> expects it.</summary>
public readonly record struct TextRange(int Start, int Length);
