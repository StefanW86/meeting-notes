using MeetingAssist.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;

namespace MeetingAssist.App.Composition;

public static class UiServices
{
    public static IServiceCollection AddUiServices(this IServiceCollection services) => services
        .AddSingleton(TimeProvider.System)
        .AddSingleton<IDispatcher>(_ => new DispatcherQueueDispatcher(DispatcherQueue.GetForCurrentThread()))
        .AddSingleton<IDialogService>(sp => new DialogService(() => sp.GetRequiredService<MainWindow>().Content.XamlRoot));
}
