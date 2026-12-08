#pragma warning disable CS9113 // Red-Stub
using MeetingAssist.Core.Recording;

namespace MeetingAssist.Platform.Audio;

public sealed class FileAudioRecorder(string audioFolder) : IAudioRecorder
{
    public Task<IRecordingSession> StartAsync(RecordingTarget target, string folder) => throw new NotImplementedException();
}
