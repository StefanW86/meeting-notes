using MeetingAssist.Core.Data;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.OpenAi;
using MeetingAssist.Core.Recording;
using MeetingAssist.Core.Segmentation;

namespace MeetingAssist.Core.Processing;

/// <summary>Runs the processing steps of one meeting; each step first checks whether it is already done, so a repeated run continues.</summary>
public sealed class MeetingProcessor(
    IMeetingRepository meetings,
    ISegmentRepository segments,
    ISegmenter segmenter,
    IOpenAiClient openAi,
    ISettingsStore settings,
    IAudioCompressor compressor,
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
        List<Segment> list = [.. segments.GetByMeeting(meetingId)];
        if (list.Count == 0 && !compressed)
        {
            segments.Replace(
                meetingId,
                segmenter.Segment(audio.Wav(Track.Me), audio.Wav(Track.Others))
                    .Select(range => new Segment(0, meetingId, range.Track, (int)range.StartMs, (int)range.EndMs, null)));
            list = [.. segments.GetByMeeting(meetingId)];
        }

        for (var i = 0; i < list.Count; i++)
        {
            if (list[i].Text is not null)
            {
                continue;
            }

            var segment = list[i];
            var previous = list.Take(i).LastOrDefault(earlier => earlier.Track == segment.Track)?.Text;
            string text;
            using (var wav = WavSlicer.Slice(audio.Wav(segment.Track), segment.StartMs, segment.EndMs))
            {
                text = await openAi.TranscribeAsync(wav, previous, cancellationToken);
            }

            segments.SetText(segment.Id, text);
            list[i] = segment with { Text = text };
            changed();
        }

        var transcript = TranscriptFormatter.Format(list);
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
