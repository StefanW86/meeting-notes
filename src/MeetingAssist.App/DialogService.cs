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
            RecordingStartResult.Failed => ("StartFailed", "StartFailedDialog"),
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

    public async Task ShowStopFailedAsync()
    {
        var resources = new ResourceLoader();
        var dialog = new ContentDialog
        {
            XamlRoot = xamlRoot(),
            Title = resources.GetString("StopFailedDialog_Title"),
            Content = resources.GetString("StopFailedDialog_Content"),
            CloseButtonText = resources.GetString("DialogClose"),
        };
        AutomationProperties.SetAutomationId(dialog, "StopFailedDialog");
        await dialog.ShowAsync();
    }

    public async Task<bool> ConfirmDeleteMeetingAsync(string title)
    {
        var resources = new ResourceLoader();
        var dialog = new ContentDialog
        {
            XamlRoot = xamlRoot(),
            Title = resources.GetString("DeleteMeetingDialog_Title"),
            Content = string.Format(resources.GetString("DeleteMeetingDialog_Content"), title),
            PrimaryButtonText = resources.GetString("DialogDelete"),
            CloseButtonText = resources.GetString("DialogCancel"),
            DefaultButton = ContentDialogButton.Close,
        };
        AutomationProperties.SetAutomationId(dialog, "ConfirmDeleteDialog");
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    public async Task<bool> ConfirmRegenerateSummaryAsync()
    {
        var resources = new ResourceLoader();
        var dialog = new ContentDialog
        {
            XamlRoot = xamlRoot(),
            Title = resources.GetString("RegenerateDialog_Title"),
            Content = resources.GetString("RegenerateDialog_Content"),
            PrimaryButtonText = resources.GetString("DialogRegenerate"),
            CloseButtonText = resources.GetString("DialogCancel"),
            DefaultButton = ContentDialogButton.Close,
        };
        AutomationProperties.SetAutomationId(dialog, "ConfirmRegenerateDialog");
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    public async Task<bool> ConfirmStopAndExitAsync()
    {
        var resources = new ResourceLoader();
        var dialog = new ContentDialog
        {
            XamlRoot = xamlRoot(),
            Title = resources.GetString("ConfirmExitDialog_Title"),
            PrimaryButtonText = resources.GetString("DialogStopAndExit"),
            CloseButtonText = resources.GetString("DialogCancel"),
            DefaultButton = ContentDialogButton.Close,
        };
        AutomationProperties.SetAutomationId(dialog, "ConfirmExitDialog");
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    public async Task<bool> ConfirmDiscardChangesAsync()
    {
        var resources = new ResourceLoader();
        var dialog = new ContentDialog
        {
            XamlRoot = xamlRoot(),
            Title = resources.GetString("DiscardDialog_Title"),
            Content = resources.GetString("DiscardDialog_Content"),
            PrimaryButtonText = resources.GetString("DialogDiscard"),
            CloseButtonText = resources.GetString("DialogKeepEditing"),
            DefaultButton = ContentDialogButton.Close,
        };
        AutomationProperties.SetAutomationId(dialog, "DiscardChangesDialog");
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }
}
