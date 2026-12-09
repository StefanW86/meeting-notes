using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingAssist.Core.Search;

namespace MeetingAssist.Core.Meetings;

/// <summary>A title that the user changes with the pencil: Enter confirms, Esc discards, blank is rejected.</summary>
public abstract partial class EditableTitleViewModel : ObservableObject
{
    [ObservableProperty]
    public partial string Title { get; protected set; } = string.Empty;

    /// <summary>Where the search query occurs in <see cref="Title"/>.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<TextRange> TitleHighlights { get; protected set; } = [];

    [ObservableProperty]
    public partial bool IsEditingTitle { get; protected set; }

    [ObservableProperty]
    public partial string TitleEdit { get; set; } = string.Empty;

    /// <returns>False, and the old title stays, when the new one is not accepted.</returns>
    protected abstract bool SaveTitle(string title);

    protected virtual void TitleSaved()
    {
    }

    [RelayCommand]
    private void BeginEditTitle()
    {
        TitleEdit = Title;
        IsEditingTitle = true;
    }

    [RelayCommand]
    private void CommitTitle()
    {
        if (!SaveTitle(TitleEdit))
        {
            return;
        }

        Title = TitleEdit.Trim();
        IsEditingTitle = false;
        TitleSaved();
    }

    [RelayCommand]
    private void CancelEditTitle() => IsEditingTitle = false;
}
