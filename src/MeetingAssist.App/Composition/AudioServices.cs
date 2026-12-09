using MeetingAssist.Core;
using MeetingAssist.Core.Audio;
using MeetingAssist.Core.Data;
using MeetingAssist.Platform.Audio;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingAssist.App.Composition;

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
