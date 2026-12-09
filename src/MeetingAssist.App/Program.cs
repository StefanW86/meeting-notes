using MeetingAssist.Core;
using MeetingAssist.Platform;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;

namespace MeetingAssist.App;

/// <summary>Replaces the generated entry point: only one instance runs per profile.</summary>
public static class Program
{
    [STAThread]
    private static void Main()
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();
        var instance = AppInstance.FindOrRegisterForKey(AppEnvironment.InstanceKey(Environment.GetEnvironmentVariable));
        if (!instance.IsCurrent)
        {
            // This process was started by the user and may pass on the right to come to the front.
            Foreground.Allow(instance.ProcessId);
            var activation = AppInstance.GetCurrent().GetActivatedEventArgs();
            // Off the STA thread, which would otherwise have to pump messages while waiting.
            Task.Run(() => instance.RedirectActivationToAsync(activation).AsTask()).Wait();
            return;
        }

        Application.Start(_ =>
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            new App();
        });
    }
}
