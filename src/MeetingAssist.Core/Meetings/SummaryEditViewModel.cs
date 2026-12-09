using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace MeetingAssist.Core.Meetings;

/// <summary>Edits the Markdown source of the summary.</summary>
/// <param name="summary">The summary as shown now.</param>
/// <param name="save">Stores the new text.</param>
public sealed partial class SummaryEditViewModel(Func<string> summary, Action<string> save) : ObservableObject
{
    [ObservableProperty]
    public partial bool IsEditing { get; private set; }

    [ObservableProperty]
    public partial string Text { get; set; } = string.Empty;

    public bool HasChanges => IsEditing && Text != summary();

    [RelayCommand]
    private void Begin()
    {
        Text = summary();
        IsEditing = true;
    }

    [RelayCommand]
    private void Save()
    {
        save(Text);
        IsEditing = false;
    }

    [RelayCommand]
    private void Cancel() => IsEditing = false;
}
