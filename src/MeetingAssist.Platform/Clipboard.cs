using MeetingAssist.Core.Abstractions;
using Windows.ApplicationModel.DataTransfer;

namespace MeetingAssist.Platform;

/// <summary>The Windows clipboard; call on the UI thread.</summary>
public sealed class Clipboard : IClipboard
{
    public void SetText(string text)
    {
        var package = new DataPackage();
        package.SetText(text);
        Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);
        Windows.ApplicationModel.DataTransfer.Clipboard.Flush();
    }
}
