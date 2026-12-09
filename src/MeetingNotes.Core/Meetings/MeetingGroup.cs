using MeetingNotes.Core.Model;

namespace MeetingNotes.Core.Meetings;

public sealed record MeetingGroup(MeetingAge Age, IReadOnlyList<Meeting> Meetings);
