namespace MeetingNotes.Core.Recording;

/// <param name="MicrophoneDeviceId">Empty for the default communication device.</param>
/// <param name="RecordMicrophone">False leaves the "me" track silent.</param>
public sealed record RecordingTarget(int ProcessId, string MicrophoneDeviceId, bool RecordMicrophone = true)
{
    /// <exception cref="TargetProcessNotFoundException">The target process is not running.</exception>
    public static RecordingTarget Find(ITargetProcessLocator locator, string microphoneDeviceId, bool recordMicrophone = true) =>
        new(locator.Find() ?? throw new TargetProcessNotFoundException(), microphoneDeviceId, recordMicrophone);
}
