using MeetingAssist.Core.Abstractions;
using Microsoft.UI.Xaml;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace MeetingAssist.App;

public sealed class FileSaveDialog(Func<Window> window) : IFileSaveDialog
{
    public async Task<string?> PickMarkdownFileAsync(string suggestedName)
    {
        var picker = new FileSavePicker
        {
            SuggestedFileName = Path.GetFileNameWithoutExtension(suggestedName),
            DefaultFileExtension = ".md",
        };
        picker.FileTypeChoices.Add("Markdown", [".md"]);
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(window()));
        return (await picker.PickSaveFileAsync())?.Path;
    }
}
