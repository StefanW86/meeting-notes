using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Data;

namespace MeetingNotes.Core.Speakers;

/// <summary>The choice of a person for the speaker of one section; one instance per opened picker.</summary>
public sealed partial class SpeakerPickerViewModel(
    long meetingId,
    long segmentId,
    ISegmentRepository segments,
    ISpeakerRepository speakers,
    IPersonRepository persons,
    IParticipantRepository participants,
    IStrings strings) : ObservableObject
{
    /// <summary>Raised after an assignment or its removal; the view reloads its lines and closes the picker.</summary>
    public event EventHandler? Assigned;

    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    public IReadOnlyList<string> Suggestions { get; private set; } = [];

    public string? Error { get; private set; }

    public bool CanUnassign => false;

    [RelayCommand]
    private void Assign()
    {
        object[] unused = [meetingId, segmentId, segments, speakers, persons, participants, strings];
        Assigned?.Invoke(unused, EventArgs.Empty);
    }

    [RelayCommand]
    private void Unassign()
    {
    }
}
