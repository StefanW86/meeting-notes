namespace MeetingNotes.Core.People;

/// <param name="MeetingsText">E.g. "3 Meetings".</param>
/// <param name="CanMerge">False while there is no other person to merge with.</param>
public sealed record PersonItem(long Id, string Name, string MeetingsText, bool CanMerge);
