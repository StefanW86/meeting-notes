using MeetingAssist.App.Tray;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Meetings;
using MeetingAssist.Core.Search;
using MeetingAssist.Core.Settings;
using MeetingAssist.Core.Shell;
using MeetingAssist.Platform;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;

namespace MeetingAssist.App.Composition;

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
        .AddSingleton<IAppShell>(sp => new WindowShell(sp.GetRequiredService<MainWindow>, sp.GetRequiredService<TrayIcon>, sp.GetRequiredService<IStrings>()))
        .AddSingleton<AppLifetime>()
        .AddSingleton<TrayViewModel>()
        .AddSingleton<TrayIcon>()
        .AddTransient<SettingsViewModel>()
        .AddSingleton<IFileSaveDialog>(sp => new FileSaveDialog(() => sp.GetRequiredService<MainWindow>()))
        .AddSingleton<IDialogService>(sp => new DialogService(() => sp.GetRequiredService<MainWindow>().Content.XamlRoot));
}
