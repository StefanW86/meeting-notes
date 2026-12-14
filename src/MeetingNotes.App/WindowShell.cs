using MeetingNotes.App.Tray;
using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Teams;
using MeetingNotes.Platform;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;

namespace MeetingNotes.App;

public sealed class WindowShell(Func<MainWindow> window, Func<TrayIcon> trayIcon, IStrings strings, IMeetingNotifications notifications) : IAppShell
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
        AppNotificationManager.Default.Show(new AppNotificationBuilder().AddText(strings.Get("TrayNotice")).BuildNotification());
    }

    public void Exit()
    {
        // Without this the icon stays in the notification area until the pointer passes over it.
        trayIcon().Dispose();
        // A notification left behind would start a recording without meeting when clicked later.
        notifications.Clear();
        Application.Current.Exit();
    }
}
