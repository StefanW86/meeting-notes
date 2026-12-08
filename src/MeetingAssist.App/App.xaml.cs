using MeetingAssist.App.Composition;
using MeetingAssist.Core;
using MeetingAssist.Core.Audio;
using MeetingAssist.Core.Meetings;
using MeetingAssist.Core.Navigation;
using MeetingAssist.Core.Processing;
using MeetingAssist.Platform;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;

namespace MeetingAssist.App;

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
        _services.GetRequiredService<MainWindow>().Activate();
        await _services.GetRequiredService<IProcessingQueue>().StartAsync();
        _services.GetRequiredService<AudioRetentionService>().Start();
        _services.GetRequiredService<MeetingListViewModel>().ShowFirst();
    }
}
