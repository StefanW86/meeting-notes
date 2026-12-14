using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Model;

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
    private readonly MeetingSpeaker? _speaker = FindSpeaker(speakers, segments, meetingId, segmentId);

    /// <summary>Raised after an assignment or its removal; the view reloads its lines and closes the picker.</summary>
    public event EventHandler? Assigned;

    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    /// <summary>Participants of the meeting, then the other persons, whose name has a word that starts with <see cref="Name"/>.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> Suggestions { get; private set; } = [];

    /// <summary>Null while there is nothing to complain about.</summary>
    [ObservableProperty]
    public partial string? Error { get; private set; }

    public bool CanUnassign => _speaker?.PersonId is not null;

    partial void OnNameChanged(string value)
    {
        var participantNames = participants.GetByMeeting(meetingId);
        var others = persons.GetAll().Select(person => person.Name).Where(name => !participantNames.Contains(name, StringComparer.OrdinalIgnoreCase));
        var prefix = value.Trim();
        Suggestions = [.. participantNames.Concat(others).Where(name => name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Any(word => word.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))];
    }

    [RelayCommand]
    private void Assign()
    {
        var name = Name.Trim();
        if (name.Length == 0)
        {
            Error = strings.Get("SpeakerName_Required");
            return;
        }

        Error = null;
        var personId = persons.FindByName(name)?.Id ?? persons.Create(name);
        if (_speaker is not null)
        {
            speakers.Assign(_speaker.Id, personId);
        }
        else
        {
            var speaker = speakers.GetByMeeting(meetingId).FirstOrDefault(candidate => candidate.PersonId == personId) ?? speakers.Create(meetingId, personId, null);
            segments.SetSpeaker(segmentId, speaker.Id);
        }

        Assigned?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Unassign()
    {
        if (_speaker is null)
        {
            return;
        }

        speakers.Unassign(_speaker.Id);
        Assigned?.Invoke(this, EventArgs.Empty);
    }

    private static MeetingSpeaker? FindSpeaker(ISpeakerRepository speakers, ISegmentRepository segments, long meetingId, long segmentId)
    {
        var speakerId = segments.GetByMeeting(meetingId).Single(segment => segment.Id == segmentId).SpeakerId;
        return speakers.GetByMeeting(meetingId).FirstOrDefault(speaker => speaker.Id == speakerId);
    }
}
