using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Recording;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Windows.ApplicationModel.Resources;

namespace MeetingAssist.App;

public sealed class DialogService(Func<XamlRoot> xamlRoot) : IDialogService
{
    private readonly SemaphoreSlim _open = new(1);

    /// <summary>WinUI allows one ContentDialog per XamlRoot and throws on a second; a later dialog waits for the open one.</summary>
    private async Task<ContentDialogResult> ShowOneAtATimeAsync(ContentDialog dialog)
    {
        await _open.WaitAsync();
        try
        {
            return await dialog.ShowAsync();
        }
        finally
        {
            _open.Release();
        }
    }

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
        return await ShowOneAtATimeAsync(dialog) == ContentDialogResult.Primary;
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
        await ShowOneAtATimeAsync(dialog);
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
        return await ShowOneAtATimeAsync(dialog) == ContentDialogResult.Primary;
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
        return await ShowOneAtATimeAsync(dialog) == ContentDialogResult.Primary;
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
        return await ShowOneAtATimeAsync(dialog) == ContentDialogResult.Primary;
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
        return await ShowOneAtATimeAsync(dialog) == ContentDialogResult.Primary;
    }
}
