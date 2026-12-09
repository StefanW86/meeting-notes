using MeetingNotes.Core;
using MeetingNotes.Core.Data;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingNotes.App.Composition;

public static class DataServices
{
    public static IServiceCollection AddDataServices(this IServiceCollection services) => services
        .AddSingleton(sp => new Database(sp.GetRequiredService<AppEnvironment>().ProfileFolder))
        .AddSingleton<IMeetingRepository, MeetingRepository>()
        .AddSingleton<ISegmentRepository, SegmentRepository>()
        .AddSingleton<ISearchService, SearchService>()
        .AddSingleton<ISettingsStore, SettingsStore>();
}
