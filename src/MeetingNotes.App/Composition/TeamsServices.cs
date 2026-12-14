using MeetingNotes.Core;
using MeetingNotes.Core.Recording;
using MeetingNotes.Core.Teams;
using MeetingNotes.Platform.Teams;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingNotes.App.Composition;

public static class TeamsServices
{
    public static IServiceCollection AddTeamsServices(this IServiceCollection services) => services
        .AddSingleton<ITeamsMeeting>(sp => sp.GetRequiredService<AppEnvironment>().TeamsFile is { } teamsFile
            ? new FileTeamsMeeting(teamsFile)
            : new TeamsMeeting(sp.GetRequiredService<ITargetProcessLocator>(), sp.GetRequiredService<TeamsWindowSource>()))
        .AddSingleton<TeamsWindowSource>()
        .AddSingleton<IMeetingNotifications, MeetingNotifications>()
        .AddSingleton<MeetingWatcher>()
        .AddSingleton<ActiveSpeakerLog>()
        .AddSingleton<ParticipantCollector>();
}
