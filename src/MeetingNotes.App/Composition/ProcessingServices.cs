using MeetingNotes.Core;
using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Data;
using MeetingNotes.Core.Live;
using MeetingNotes.Core.OpenAi;
using MeetingNotes.Core.Processing;
using MeetingNotes.Core.Recording;
using MeetingNotes.Core.Segmentation;
using MeetingNotes.Core.Speakers;
using MeetingNotes.Platform.Audio;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingNotes.App.Composition;

public static class ProcessingServices
{
    public static IServiceCollection AddProcessingServices(this IServiceCollection services) => services
        .AddSingleton<IAudioCompressor, AacAudioCompressor>()
        .AddSingleton(sp => new MeetingTranscriber(
            sp.GetRequiredService<ISegmentRepository>(),
            sp.GetRequiredService<ISegmenter>(),
            sp.GetRequiredService<IOpenAiClient>(),
            sp.GetRequiredService<SpeakerAssigner>(),
            sp.GetRequiredService<SpeakerSuggester>(),
            sp.GetRequiredService<AppEnvironment>().ProfileFolder))
        .AddSingleton(sp => new LiveTranscription(
            sp.GetRequiredService<RecordingService>(),
            sp.GetRequiredService<MeetingTranscriber>(),
            sp.GetRequiredService<TimeProvider>()))
        .AddSingleton(sp => new MeetingProcessor(
            sp.GetRequiredService<IMeetingRepository>(),
            sp.GetRequiredService<ISegmentRepository>(),
            sp.GetRequiredService<MeetingTranscriber>(),
            sp.GetRequiredService<IOpenAiClient>(),
            sp.GetRequiredService<ISettingsStore>(),
            sp.GetRequiredService<IAudioCompressor>(),
            sp.GetRequiredService<ISpeakerRepository>(),
            sp.GetRequiredService<IPersonRepository>(),
            sp.GetRequiredService<IStrings>(),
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
                id => sp.GetRequiredService<RecordingService>().ActiveMeetingId == id || sp.GetRequiredService<LiveTranscription>().IsRunning(id));
            // Only after the live run has ended, or a segment it is still sending would be sent again.
            sp.GetRequiredService<LiveTranscription>().Stopped += (_, meetingId) => queue.Enqueue(meetingId);
            return queue;
        });
}
