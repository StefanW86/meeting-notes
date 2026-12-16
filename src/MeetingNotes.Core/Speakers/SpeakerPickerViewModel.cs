using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Meetings;
using MeetingNotes.Core.Model;

namespace MeetingNotes.Core.Speakers;

/// <summary>The choice of a person for the speaker of one section; one instance per opened picker. A suggested name is entered already, so assigning confirms it.</summary>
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
    public partial string Name { get; set; } = FindSpeaker(speakers, segments, meetingId, segmentId)?.SuggestedName ?? string.Empty;

    /// <summary>Participants of the meeting, then the other persons, whose name has a word that starts with <see cref="Name"/>.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> Suggestions { get; private set; } = SuggestionsFor(participants, persons, meetingId, string.Empty);

    /// <summary>Null while there is nothing to complain about.</summary>
    [ObservableProperty]
    public partial string? Error { get; private set; }

    public bool CanUnassign => _speaker?.PersonId is not null;

    partial void OnNameChanged(string value) => Suggestions = SuggestionsFor(participants, persons, meetingId, value);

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
        // The first name goes to every section of the voice; a different name for a section of a named voice moves only
        // that section, because voice recognition can put several people into one speaker.
        if (_speaker is not null && (_speaker.PersonId is null || _speaker.PersonId == personId))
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

    private static IReadOnlyList<string> SuggestionsFor(IParticipantRepository participants, IPersonRepository persons, long meetingId, string input)
    {
        var participantNames = participants.GetByMeeting(meetingId);
        var others = persons.GetAll().Select(person => person.Name).Where(name => !participantNames.Contains(name, StringComparer.OrdinalIgnoreCase));
        return [.. participantNames.Concat(others).Where(name => NameFilter.Matches(name, input))];
    }
}
