using MeetingNotes.App.Tray;
using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Meetings;
using MeetingNotes.Core.People;
using MeetingNotes.Core.Search;
using MeetingNotes.Core.Settings;
using MeetingNotes.Core.Shell;
using MeetingNotes.Core.Teams;
using MeetingNotes.Platform;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;

namespace MeetingNotes.App.Composition;

public static class UiServices
{
    public static IServiceCollection AddUiServices(this IServiceCollection services) => services
        .AddSingleton(TimeProvider.System)
        .AddSingleton<IDispatcher>(_ => new DispatcherQueueDispatcher(DispatcherQueue.GetForCurrentThread()))
        .AddSingleton<IStrings, ResourceStrings>()
        .AddSingleton<MeetingListViewModel>()
        .AddSingleton<SearchViewModel>()
        .AddSingleton<MissingKeyViewModel>()
        .AddSingleton<IHotkeyService, HotkeyService>()
        .AddSingleton<IStartupService, StartupService>()
        .AddSingleton<IAppShell>(sp => new WindowShell(sp.GetRequiredService<MainWindow>, sp.GetRequiredService<TrayIcon>, sp.GetRequiredService<IStrings>(), sp.GetRequiredService<IMeetingNotifications>()))
        .AddSingleton<AppLifetime>()
        .AddSingleton<TrayViewModel>()
        .AddSingleton<TrayIcon>()
        .AddTransient<SettingsViewModel>()
        .AddTransient<PeopleViewModel>()
        .AddSingleton<SettingsNavigation>()
        .AddSingleton<IFileSaveDialog>(sp => new FileSaveDialog(() => sp.GetRequiredService<MainWindow>()))
        .AddSingleton<IDialogService>(sp => new DialogService(() => sp.GetRequiredService<MainWindow>().Content.XamlRoot));
}
