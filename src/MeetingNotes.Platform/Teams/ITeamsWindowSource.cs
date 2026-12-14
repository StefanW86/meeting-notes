namespace MeetingNotes.Platform.Teams;

public interface ITeamsWindowSource
{
    /// <returns>The UI Automation trees of the visible top-level windows of the given processes.</returns>
    IReadOnlyList<UiNode> ReadWindows(HashSet<int> processes);
}
