using MeetingNotes.Core;
using MeetingNotes.Core.Audio;
using MeetingNotes.Core.Data;
using MeetingNotes.Platform.Audio;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingNotes.App.Composition;

public static class AudioServices
{
    public static IServiceCollection AddAudioServices(this IServiceCollection services) => services
        .AddSingleton<IAudioPlayer, MediaAudioPlayer>()
        .AddSingleton(sp => new AudioRetentionService(
            sp.GetRequiredService<IMeetingRepository>(),
            sp.GetRequiredService<ISettingsStore>(),
            sp.GetRequiredService<IAudioPlayer>(),
            sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<AppEnvironment>().ProfileFolder));
}
