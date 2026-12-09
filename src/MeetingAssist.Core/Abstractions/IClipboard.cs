namespace MeetingAssist.Core.Abstractions;

public interface IClipboard
{
    void SetText(string text);

    /// <summary>Puts the text and, for programs that paste formatted content, the same as HTML on the clipboard.</summary>
    void SetTextAndHtml(string text, string html);
}
