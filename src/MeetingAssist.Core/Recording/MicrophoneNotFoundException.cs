namespace MeetingAssist.Core.Recording;

public sealed class MicrophoneNotFoundException : Exception
{
    public MicrophoneNotFoundException()
        : base("There is no microphone.")
    {
    }
}
