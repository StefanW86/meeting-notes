namespace MeetingAssist.Core.Recording;

public interface IAudioRecorder
{
    /// <summary>Records the microphone to me.wav and the target process to others.wav in <paramref name="folder"/>.</summary>
    /// <exception cref="TargetProcessNotFoundException">The target process is not running; nothing is recorded.</exception>
    /// <exception cref="MicrophoneNotFoundException">There is no microphone; nothing is recorded.</exception>
    Task<IRecordingSession> StartAsync(RecordingTarget target, string folder);
}
