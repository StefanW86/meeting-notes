using MeetingAssist.Core;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Data;
using MeetingAssist.Core.Recording;
using MeetingAssist.Platform;
using MeetingAssist.Platform.Audio;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingAssist.App.Composition;

public static class RecordingServices
{
    public static IServiceCollection AddRecordingServices(this IServiceCollection services) => services
        .AddSingleton<ITargetProcessLocator>(sp => new TargetProcessLocator(sp.GetRequiredService<AppEnvironment>().TargetProcess))
        .AddSingleton<AudioDevices>()
        .AddSingleton<IAudioDevices>(sp => sp.GetRequiredService<AudioDevices>())
        .AddSingleton<IAudioRecorder>(sp => sp.GetRequiredService<AppEnvironment>().AudioFiles is { } audioFiles
            ? new FileAudioRecorder(audioFiles)
            : new WasapiAudioRecorder(sp.GetRequiredService<AudioDevices>()))
        .AddSingleton<ITeamsWindowTitle, TeamsWindowTitle>()
        .AddSingleton<IClipboard, Clipboard>()
        .AddSingleton(sp => new RecordingService(
            sp.GetRequiredService<IMeetingRepository>(),
            sp.GetRequiredService<ISettingsStore>(),
            sp.GetRequiredService<IAudioRecorder>(),
            sp.GetRequiredService<ITargetProcessLocator>(),
            sp.GetRequiredService<ITeamsWindowTitle>(),
            sp.GetRequiredService<IAudioDevices>(),
            sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<AppEnvironment>().ProfileFolder))
        .AddSingleton<RecordingViewModel>()
        .AddSingleton<SidebarRecordingViewModel>();
}
