namespace MeetingAssist.Core.Recording;

/// <param name="MicrophoneDeviceId">Empty for the default communication device.</param>
public sealed record RecordingTarget(int ProcessId, string MicrophoneDeviceId)
{
    /// <exception cref="TargetProcessNotFoundException">The target process is not running.</exception>
    public static RecordingTarget Find(ITargetProcessLocator locator, string microphoneDeviceId) =>
        throw new NotImplementedException();
}
