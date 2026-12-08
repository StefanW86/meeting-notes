#pragma warning disable CS9113, CS0067 // skeleton until implemented
using MeetingAssist.Core.Data;
using MeetingAssist.Core.OpenAi;
using MeetingAssist.Core.Segmentation;

namespace MeetingAssist.Core.Processing;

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
    public Task ProcessAsync(long meetingId, Action changed, CancellationToken cancellationToken) => throw new NotImplementedException();
}
