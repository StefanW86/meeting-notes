using MeetingAssist.Core.Model;

namespace MeetingAssist.Core.Meetings;

public sealed record MeetingGroup(MeetingAge Age, IReadOnlyList<Meeting> Meetings);
