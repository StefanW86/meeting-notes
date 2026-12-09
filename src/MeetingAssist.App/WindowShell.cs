using MeetingAssist.App.Tray;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Platform;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;

namespace MeetingAssist.App;

public sealed class WindowShell(Func<MainWindow> window, Func<TrayIcon> trayIcon, IStrings strings) : IAppShell
{
    public void ShowWindow()
    {
        var main = window();
        main.AppWindow.Show();
        if (main.AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter)
        {
            presenter.Restore();
        }

        main.Activate();
        Foreground.Bring(Microsoft.UI.Win32Interop.GetWindowFromWindowId(main.AppWindow.Id));
    }

    public void HideWindow() => window().AppWindow.Hide();

    public void ShowTrayNotice()
    {
        AppNotificationManager.Default.Register();
        AppNotificationManager.Default.Show(new AppNotificationBuilder().AddText(strings.Get("TrayNotice")).BuildNotification());
    }

    public void Exit()
    {
        // Without this the icon stays in the notification area until the pointer passes over it.
        trayIcon().Dispose();
        Application.Current.Exit();
    }
}
