using MeetingAssist.Core;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Data;
using MeetingAssist.Core.OpenAi;
using MeetingAssist.Core.Processing;
using MeetingAssist.Core.Recording;
using MeetingAssist.Core.Segmentation;
using MeetingAssist.Platform.Audio;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingAssist.App.Composition;

public static class ProcessingServices
{
    public static IServiceCollection AddProcessingServices(this IServiceCollection services) => services
        .AddSingleton<IAudioCompressor, AacAudioCompressor>()
        .AddSingleton(sp => new MeetingProcessor(
            sp.GetRequiredService<IMeetingRepository>(),
            sp.GetRequiredService<ISegmentRepository>(),
            sp.GetRequiredService<ISegmenter>(),
            sp.GetRequiredService<IOpenAiClient>(),
            sp.GetRequiredService<ISettingsStore>(),
            sp.GetRequiredService<IAudioCompressor>(),
            sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<AppEnvironment>().ProfileFolder))
        .AddSingleton<IProcessingQueue>(sp =>
        {
            var queue = new ProcessingQueue(
                sp.GetRequiredService<MeetingProcessor>(),
                sp.GetRequiredService<IMeetingRepository>(),
                sp.GetRequiredService<IApiKeyStore>(),
                sp.GetRequiredService<TimeProvider>(),
                sp.GetRequiredService<AppEnvironment>().ProfileFolder,
                () => sp.GetRequiredService<RecordingService>().Current?.MeetingId);
            sp.GetRequiredService<RecordingService>().RecordingStopped += (_, meetingId) => queue.Enqueue(meetingId);
            return queue;
        });
}
