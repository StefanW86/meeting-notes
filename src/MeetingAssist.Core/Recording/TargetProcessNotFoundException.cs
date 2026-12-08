namespace MeetingAssist.Core.Recording;

public sealed class TargetProcessNotFoundException : Exception
{
    public TargetProcessNotFoundException()
        : base("The target process is not running.")
    {
    }
}
