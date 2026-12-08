using MeetingAssist.Core.Model;
using MeetingAssist.Core.Recording;

namespace MeetingAssist.Platform.Audio;

/// <summary>Test switch MEETINGASSIST_AUDIO_FILES: plays me.wav and others.wav from a folder instead of real devices.</summary>
public sealed class FileAudioRecorder(string audioFolder) : IAudioRecorder
{
    public Task<IRecordingSession> StartAsync(RecordingTarget target, string folder)
    {
        var process = RecordingSession.OpenTarget(target.ProcessId);
        IRecordingSession session = RecordingSession.Start(process, folder, Source(Track.Me), Source(Track.Others), usedFallbackMicrophone: false);
        return Task.FromResult(session);
    }

    private FileAudioSource Source(Track track) => new(Path.Combine(audioFolder, RecordingFiles.For(track)));
}
