using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace MeetingAssist.Core.Meetings;

/// <summary>Edits all section texts of a transcript at once: Save keeps every change, Cancel none.</summary>
/// <param name="lines">The sections as shown now.</param>
/// <param name="save">Stores the new texts of the changed sections.</param>
public sealed partial class TranscriptEditViewModel(Func<IReadOnlyList<TranscriptLine>> lines, Action<IReadOnlyList<(long Id, string Text)>> save) : ObservableObject
{
    [ObservableProperty]
    public partial bool IsEditing { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<TranscriptEntry> Entries { get; private set; } = [];

    public bool HasChanges => IsEditing && Entries.Any(entry => entry.IsChanged);

    [RelayCommand]
    private void Begin()
    {
        Entries = [.. lines().Select(line => new TranscriptEntry(line))];
        IsEditing = true;
    }

    [RelayCommand]
    private void Save()
    {
        save([.. Entries.Where(entry => entry.IsChanged).Select(entry => (entry.Line.Id, entry.Text.Trim()))]);
        Cancel();
    }

    [RelayCommand]
    private void Cancel()
    {
        IsEditing = false;
        Entries = [];
    }
}
