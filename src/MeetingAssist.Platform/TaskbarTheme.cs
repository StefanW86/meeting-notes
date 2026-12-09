using Microsoft.Win32;

namespace MeetingAssist.Platform;

public static class TaskbarTheme
{
    /// <summary>Whether the taskbar is light; it follows the Windows mode, not the app mode.</summary>
    public static bool IsLight() =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0) is 1;
}
