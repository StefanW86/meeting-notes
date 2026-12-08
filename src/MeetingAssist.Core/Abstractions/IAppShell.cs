namespace MeetingAssist.Core.Abstractions;

/// <summary>The main window and the process.</summary>
public interface IAppShell
{
    /// <summary>Shows the window, restores it when minimized and brings it to the front.</summary>
    void ShowWindow();

    void HideWindow();

    /// <summary>The Windows notification that the app keeps running in the notification area.</summary>
    void ShowTrayNotice();

    void Exit();
}
