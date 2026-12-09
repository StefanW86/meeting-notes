using MeetingAssist.Core.Segmentation;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingAssist.App.Composition;

public static class SegmentationServices
{
    public static IServiceCollection AddSegmentationServices(this IServiceCollection services) => services
        .AddSingleton<ISpeechDetector, SileroSpeechDetector>()
        .AddSingleton<ISegmenter, Segmenter>();
}
