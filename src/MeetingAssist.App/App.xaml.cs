using MeetingAssist.App.Composition;
using MeetingAssist.Core;
using MeetingAssist.Core.Navigation;
using MeetingAssist.Platform;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;

namespace MeetingAssist.App;

public partial class App : Application
{
    private readonly ServiceProvider _services;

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
            .AddSingleton<INavigationService>(sp => new FrameNavigationService(sp.GetRequiredService<MainWindow>().ContentFrame))
            .AddDataServices()
            .AddRecordingServices()
            .AddSegmentationServices()
            .AddOpenAiServices()
            .AddProcessingServices()
            .AddUiServices()
            .BuildServiceProvider();
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _services.GetRequiredService<MainWindow>().Activate();
    }
}
