using MeetingNotes.App.Composition;
using MeetingNotes.App.Tray;
using MeetingNotes.Core;
using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Audio;
using MeetingNotes.Core.Meetings;
using MeetingNotes.Core.Navigation;
using MeetingNotes.Core.Processing;
using MeetingNotes.Core.Teams;
using MeetingNotes.Platform;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;

namespace MeetingNotes.App;

public partial class App : Application
{
    private readonly ServiceProvider _services;

    public static IServiceProvider Services { get; private set; } = null!;

    public App()
    {
        var environment = AppEnvironment.Read(Environment.GetEnvironmentVariable, PackageFolders.LocalFolderOrNull());
        if (environment.Theme is { } theme)
        {
            RequestedTheme = theme == ThemeOverride.Dark ? ApplicationTheme.Dark : ApplicationTheme.Light;
        }

        _services = new ServiceCollection()
            .AddSingleton(environment)
            .AddSingleton<MainWindow>()
            .AddSingleton<INavigationService>(sp => new FrameNavigationService(() => sp.GetRequiredService<MainWindow>().ContentFrame))
            .AddDataServices()
            .AddRecordingServices()
            .AddSegmentationServices()
            .AddSpeakerServices()
            .AddTeamsServices()
            .AddOpenAiServices()
            .AddProcessingServices()
            .AddAudioServices()
            .AddUiServices()
            .BuildServiceProvider();
        Services = _services;
        InitializeComponent();
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        var window = _services.GetRequiredService<MainWindow>();
        var instance = AppInstance.GetCurrent();
        // A second start hands its activation over to this instance.
        instance.Activated += (_, _) => window.DispatcherQueue.TryEnqueue(_services.GetRequiredService<IAppShell>().ShowWindow);
        // Started with Windows, the app waits in the notification area.
        if (instance.GetActivatedEventArgs().Kind != ExtendedActivationKind.StartupTask)
        {
            window.Activate();
        }

        // Registers for Windows notifications before the first one can be shown.
        _services.GetRequiredService<IMeetingNotifications>();
        // Recovery first: the tray icon registers the shortcut that starts recordings.
        await _services.GetRequiredService<IProcessingQueue>().StartAsync();
        _services.GetRequiredService<TrayIcon>();
        _services.GetRequiredService<AudioRetentionService>().Start();
        // Listens to the watcher before its first read.
        _services.GetRequiredService<ParticipantCollector>();
        _services.GetRequiredService<MeetingWatcher>().Start();
        _services.GetRequiredService<MeetingListViewModel>().ShowFirst();
    }
}
