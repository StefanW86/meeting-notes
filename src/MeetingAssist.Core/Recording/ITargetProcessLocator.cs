namespace MeetingAssist.Core.Recording;

public interface ITargetProcessLocator
{
    /// <returns>The id of the oldest running target process, or null.</returns>
    int? Find();
}
