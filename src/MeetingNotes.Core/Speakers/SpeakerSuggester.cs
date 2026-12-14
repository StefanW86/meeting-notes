using MeetingNotes.Core.Data;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.Teams;

namespace MeetingNotes.Core.Speakers;

/// <summary>Suggests the name Teams showed while a speaker without person was talking; the user confirms it.</summary>
public sealed class SpeakerSuggester(ISpeakerRepository speakers, ActiveSpeakerLog log)
{
    /// <param name="speaker">The speaker of the section, null when it has none.</param>
    public void Suggest(Segment segment, MeetingSpeaker? speaker)
    {
        if (speaker is { PersonId: null, SuggestedName: null }
            && log.Majority(segment.MeetingId, segment.StartMs, segment.EndMs) is { } name)
        {
            speakers.SetSuggestion(speaker.Id, name);
        }
    }
}
