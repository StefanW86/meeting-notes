using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Recording;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Windows.ApplicationModel.Resources;

namespace MeetingAssist.App;

public sealed class DialogService(Func<XamlRoot> xamlRoot) : IDialogService
{
    public async Task<bool> ShowStartFailedAsync(RecordingStartResult failure)
    {
        var (name, automationId) = failure switch
        {
            RecordingStartResult.TargetProcessNotFound => ("TeamsNotFound", "TeamsNotFoundDialog"),
            RecordingStartResult.MicrophoneNotFound => ("MicNotFound", "MicNotFoundDialog"),
            _ => throw new ArgumentOutOfRangeException(nameof(failure), failure, null),
        };
        var resources = new ResourceLoader();
        var dialog = new ContentDialog
        {
            XamlRoot = xamlRoot(),
            Title = resources.GetString($"{name}Dialog_Title"),
            Content = resources.GetString($"{name}Dialog_Content"),
            PrimaryButtonText = resources.GetString("DialogRetry"),
            CloseButtonText = resources.GetString("DialogCancel"),
            DefaultButton = ContentDialogButton.Primary,
        };
        AutomationProperties.SetAutomationId(dialog, automationId);
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }
}
