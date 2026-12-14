using MeetingNotes.Core.Data;
using MeetingNotes.Core.OpenAi;
using MeetingNotes.Core.Segmentation;

namespace MeetingNotes.Core.Live;

public sealed class MeetingTranscriber(ISegmentRepository segments, ISegmenter segmenter, IOpenAiClient openAi, string profileFolder)
{
    public Task AdvanceAsync(long meetingId, bool final, Action changed, CancellationToken cancellationToken) =>
        throw new NotImplementedException($"{segments}{segmenter}{openAi}{profileFolder}");
}
