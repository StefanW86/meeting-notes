using MeetingNotes.Core.Model;
using MeetingNotes.Core.Recording;

namespace MeetingNotes.Platform.Audio;

/// <summary>Test switch MEETINGNOTES_AUDIO_FILES: plays me.wav and others.wav from a folder instead of real devices.</summary>
public sealed class FileAudioRecorder(string audioFolder) : IAudioRecorder
{
    public Task<IRecordingSession> StartAsync(RecordingTarget target, string folder)
    {
        var process = RecordingSession.OpenTarget(target.ProcessId);
        IRecordingSession session = RecordingSession.Start(process, folder, target.RecordMicrophone ? Source(Track.Me) : new SilentAudioSource(), Source(Track.Others), usedFallbackMicrophone: false);
        return Task.FromResult(session);
    }

    private FileAudioSource Source(Track track) => new(Path.Combine(audioFolder, RecordingFiles.For(track)));
}
