using MeetingNotes.Core.Speakers;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingNotes.App.Composition;

public static class SpeakerServices
{
    public static IServiceCollection AddSpeakerServices(this IServiceCollection services) => services
        .AddSingleton<ISpeakerEmbedder, OnnxSpeakerEmbedder>()
        .AddSingleton<SpeakerAssigner>()
        .AddSingleton<SpeakerSuggester>();
}
