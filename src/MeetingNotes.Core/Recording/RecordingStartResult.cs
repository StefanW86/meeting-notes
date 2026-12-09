namespace MeetingNotes.Core.Recording;

public enum RecordingStartResult
{
    Started,
    AlreadyRecording,
    TargetProcessNotFound,
    MicrophoneNotFound,
    Failed,
}
