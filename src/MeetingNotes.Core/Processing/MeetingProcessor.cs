using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Live;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.OpenAi;
using MeetingNotes.Core.Recording;

namespace MeetingNotes.Core.Processing;

/// <summary>Runs the processing steps of one meeting; each step first checks whether it is already done, so a repeated run continues.</summary>
public sealed class MeetingProcessor(
    IMeetingRepository meetings,
    ISegmentRepository segments,
    MeetingTranscriber transcriber,
    IOpenAiClient openAi,
    ISettingsStore settings,
    IAudioCompressor compressor,
    ISpeakerRepository speakers,
    IPersonRepository persons,
    IStrings strings,
    TimeProvider time,
    string profileFolder)
{
    /// <param name="changed">Called after every status change and every transcribed segment.</param>
    /// <exception cref="OpenAiException">An OpenAI call failed; finished segments stay stored.</exception>
    public async Task ProcessAsync(long meetingId, Action changed, CancellationToken cancellationToken)
    {
        if (meetings.Get(meetingId) is not { } meeting)
        {
            return;
        }

        var audio = new MeetingAudio(profileFolder, meetingId);
        // The compressed file only exists once all earlier steps are done (then a meeting without segments had no speech).
        var compressed = File.Exists(audio.Compressed);
        if (meeting.DurationMs == 0 && !compressed)
        {
            // The recording did not stop cleanly.
            meetings.SetDuration(meetingId, audio.RepairWavs());
        }

        meetings.SetStatus(meetingId, MeetingStatus.Transcribing);
        changed();
        if (!compressed)
        {
            await transcriber.AdvanceAsync(meetingId, final: true, changed, cancellationToken);
        }

        var transcript = TranscriptFormatter.Format(segments.GetByMeeting(meetingId), strings, speakers.GetByMeeting(meetingId), persons.GetAll());
        if (meeting.Summary is null && transcript.Length > 0)
        {
            meetings.SetStatus(meetingId, MeetingStatus.Summarizing);
            changed();
            meetings.SetSummary(meetingId, await openAi.SummarizeAsync(transcript, settings.SummaryPrompt, cancellationToken));
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (!compressed)
        {
            compressor.Compress(audio.Wav(Track.Me), audio.Wav(Track.Others), audio.Compressed);
            if (cancellationToken.IsCancellationRequested)
            {
                // Cancelled for deletion: the file must not outlive the meeting.
                File.Delete(audio.Compressed);
                cancellationToken.ThrowIfCancellationRequested();
            }
        }

        audio.DeleteWavs();
        meetings.MarkDone(meetingId, time.GetUtcNow());
        changed();
    }
}
