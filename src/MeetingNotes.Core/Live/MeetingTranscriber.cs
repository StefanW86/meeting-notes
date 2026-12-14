using MeetingNotes.Core.Data;
using MeetingNotes.Core.Model;
using MeetingNotes.Core.OpenAi;
using MeetingNotes.Core.Processing;
using MeetingNotes.Core.Recording;
using MeetingNotes.Core.Segmentation;
using MeetingNotes.Core.Speakers;

namespace MeetingNotes.Core.Live;

/// <summary>Cuts the tracks of a meeting into segments from the end of the stored ones on and transcribes the segments without text.</summary>
public sealed class MeetingTranscriber(ISegmentRepository segments, ISegmenter segmenter, IOpenAiClient openAi, SpeakerAssigner assigner, SpeakerSuggester suggester, string profileFolder)
{
    /// <param name="final">The recording has stopped, so the end of each track closes its last segment.</param>
    /// <param name="changed">Called after every transcribed segment.</param>
    /// <exception cref="OpenAiException">A transcription failed; finished segments stay stored.</exception>
    public async Task AdvanceAsync(long meetingId, bool final, Action changed, CancellationToken cancellationToken)
    {
        Cut(meetingId, final);
        await TranscribeAsync(meetingId, changed, cancellationToken);
    }

    /// <summary>Stores the segments that ended since the last stored one.</summary>
    /// <param name="final">The recording has stopped, so the end of each track closes its last segment.</param>
    /// <returns>Whether there were new segments.</returns>
    public bool Cut(long meetingId, bool final)
    {
        var audio = new MeetingAudio(profileFolder, meetingId);
        var stored = segments.GetByMeeting(meetingId);
        long End(Track track) => stored.Where(segment => segment.Track == track).Select(segment => (long)segment.EndMs).DefaultIfEmpty(0).Max();
        var ranges = segmenter.Segment(audio.Wav(Track.Me), End(Track.Me), audio.Wav(Track.Others), End(Track.Others), final);
        segments.Add(meetingId, ranges.Select(range => new Segment(0, meetingId, range.Track, (int)range.StartMs, (int)range.EndMs, null)));
        return ranges.Count > 0;
    }

    /// <summary>Transcribes the stored segments without text, in the order of their start.</summary>
    /// <param name="changed">Called after every transcribed segment.</param>
    /// <exception cref="OpenAiException">A transcription failed; finished segments stay stored.</exception>
    public async Task TranscribeAsync(long meetingId, Action changed, CancellationToken cancellationToken)
    {
        var audio = new MeetingAudio(profileFolder, meetingId);
        List<Segment> list = [.. segments.GetByMeeting(meetingId)];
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
                // Before the text, so the name stands there as soon as the text does; once, even if the transcription is repeated.
                if (segment.SpeakerId is null)
                {
                    suggester.Suggest(segment, assigner.Assign(meetingId, segment, WavSlicer.Pcm(wav)));
                }

                text = await openAi.TranscribeAsync(wav, previous, cancellationToken);
            }

            segments.SetText(segment.Id, text);
            list[i] = segment with { Text = text };
            changed();
        }
    }
}
