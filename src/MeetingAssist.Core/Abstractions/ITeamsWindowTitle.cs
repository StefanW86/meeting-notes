namespace MeetingAssist.Core.Abstractions;

public interface ITeamsWindowTitle
{
    /// <returns>The titles of the visible top-level windows of the process tree, topmost window first.</returns>
    IReadOnlyList<string> FindTitles(int rootProcessId);
}
