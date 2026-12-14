using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Data;

namespace MeetingNotes.Core.Meetings;

/// <summary>The participants of one meeting, which the user adds to and removes from by hand; shared by the recording and the meeting view.</summary>
public sealed partial class ParticipantsViewModel(long meetingId, IParticipantRepository participants, IPersonRepository persons, IStrings strings) : ObservableObject
{
    [ObservableProperty]
    public partial IReadOnlyList<string> Items { get; private set; } = participants.GetByMeeting(meetingId);

    [ObservableProperty]
    public partial string NewName { get; set; } = string.Empty;

    /// <summary>Persons who are no participants yet, whose name has a word that starts with <see cref="NewName"/>.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> Suggestions { get; private set; } = SuggestionsFor(participants.GetByMeeting(meetingId), persons, string.Empty);

    /// <summary>Null while there is nothing to complain about.</summary>
    [ObservableProperty]
    public partial string? Error { get; private set; }

    /// <summary>Raised after the user added or removed a name.</summary>
    public event EventHandler? Changed;

    /// <summary>Reads the list again, for names that were stored elsewhere.</summary>
    public void Refresh()
    {
        Items = participants.GetByMeeting(meetingId);
        Suggestions = SuggestionsFor(Items, persons, NewName);
    }

    partial void OnNewNameChanged(string value) => Suggestions = SuggestionsFor(Items, persons, value);

    [RelayCommand]
    private void Add()
    {
        var name = NewName.Trim();
        if (name.Length == 0)
        {
            Error = strings.Get("SpeakerName_Required");
            return;
        }

        if (!participants.Add(meetingId, name))
        {
            Error = strings.Get("Participant_Duplicate");
            return;
        }

        Error = null;
        NewName = string.Empty;
        Refresh();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Remove(string name)
    {
        participants.Remove(meetingId, name);
        Refresh();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static IReadOnlyList<string> SuggestionsFor(IReadOnlyList<string> items, IPersonRepository persons, string input) =>
        [.. persons.GetAll().Select(person => person.Name).Where(name => !items.Contains(name, StringComparer.OrdinalIgnoreCase) && NameFilter.Matches(name, input))];
}
