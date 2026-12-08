using MeetingAssist.Core.Abstractions;
using Windows.ApplicationModel.DataTransfer;

namespace MeetingAssist.Platform;

/// <summary>The Windows clipboard; call on the UI thread.</summary>
public sealed class Clipboard : IClipboard
{
    public void SetText(string text) => Set(text, html: null);

    public void SetTextAndHtml(string text, string html) => Set(text, html);

    private static void Set(string text, string? html)
    {
        var package = new DataPackage();
        package.SetText(text);
        if (html is not null)
        {
            package.SetHtmlFormat(HtmlFormatHelper.CreateHtmlFormat(html));
        }

        Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);
        Windows.ApplicationModel.DataTransfer.Clipboard.Flush();
    }
}
