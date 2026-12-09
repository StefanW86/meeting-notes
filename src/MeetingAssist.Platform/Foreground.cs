using System.Runtime.InteropServices;

namespace MeetingAssist.Platform;

/// <summary>Windows lets only the process the user works with bring a window to the front.</summary>
public static partial class Foreground
{
    /// <summary>Passes the right on to another process.</summary>
    public static void Allow(uint processId) => AllowSetForegroundWindow(processId);

    public static void Bring(IntPtr window) => SetForegroundWindow(window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AllowSetForegroundWindow(uint processId);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(IntPtr window);
}
