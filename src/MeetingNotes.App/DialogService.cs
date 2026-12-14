using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.Recording;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.Windows.ApplicationModel.Resources;

namespace MeetingNotes.App;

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

    public async Task<string?> AskPersonNameAsync(string currentName, Func<string, string?> validate)
    {
        var resources = new ResourceLoader();
        var box = new TextBox { Text = currentName };
        AutomationProperties.SetAutomationId(box, "PersonNameBox");
        box.SelectAll();
        var error = new TextBlock { Foreground = (Brush)Application.Current.Resources["SystemFillColorCriticalBrush"], Visibility = Visibility.Collapsed };
        AutomationProperties.SetAutomationId(error, "PersonNameError");
        var dialog = new ContentDialog
        {
            XamlRoot = xamlRoot(),
            Title = resources.GetString("RenamePersonDialog_Title"),
            Content = new StackPanel { Spacing = 8, Children = { box, error } },
            PrimaryButtonText = resources.GetString("DialogSave"),
            CloseButtonText = resources.GetString("DialogCancel"),
            DefaultButton = ContentDialogButton.Primary,
        };
        dialog.PrimaryButtonClick += (_, e) =>
        {
            error.Text = validate(box.Text) ?? string.Empty;
            error.Visibility = error.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            e.Cancel = error.Text.Length > 0;
        };
        AutomationProperties.SetAutomationId(dialog, "RenamePersonDialog");
        return await ShowOneAtATimeAsync(dialog) == ContentDialogResult.Primary ? box.Text.Trim() : null;
    }

    public async Task<long?> ChooseMergeTargetAsync(string name, IReadOnlyList<Person> candidates)
    {
        var resources = new ResourceLoader();
        var box = new ComboBox { ItemsSource = candidates, DisplayMemberPath = nameof(Person.Name), HorizontalAlignment = HorizontalAlignment.Stretch };
        AutomationProperties.SetAutomationId(box, "MergeTargetBox");
        var dialog = new ContentDialog
        {
            XamlRoot = xamlRoot(),
            Title = resources.GetString("MergePersonDialog_Title"),
            Content = new StackPanel { Spacing = 8, Children = { new TextBlock { Text = string.Format(resources.GetString("MergePersonDialog_Content"), name) }, box } },
            PrimaryButtonText = resources.GetString("DialogMerge"),
            CloseButtonText = resources.GetString("DialogCancel"),
            IsPrimaryButtonEnabled = false,
            DefaultButton = ContentDialogButton.Close,
        };
        box.SelectionChanged += (_, _) => dialog.IsPrimaryButtonEnabled = box.SelectedItem is not null;
        AutomationProperties.SetAutomationId(dialog, "MergePersonDialog");
        return await ShowOneAtATimeAsync(dialog) == ContentDialogResult.Primary ? ((Person)box.SelectedItem).Id : null;
    }

    public async Task<bool> ConfirmDeletePersonAsync(string name)
    {
        var resources = new ResourceLoader();
        var dialog = new ContentDialog
        {
            XamlRoot = xamlRoot(),
            Title = resources.GetString("DeletePersonDialog_Title"),
            Content = string.Format(resources.GetString("DeletePersonDialog_Content"), name),
            PrimaryButtonText = resources.GetString("DialogDelete"),
            CloseButtonText = resources.GetString("DialogCancel"),
            DefaultButton = ContentDialogButton.Close,
        };
        AutomationProperties.SetAutomationId(dialog, "ConfirmDeletePersonDialog");
        return await ShowOneAtATimeAsync(dialog) == ContentDialogResult.Primary;
    }
}
