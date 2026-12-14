using System.Runtime.InteropServices;
using System.Text;
using MeetingNotes.Core.Abstractions;

namespace MeetingNotes.Platform;

public sealed class TeamsWindowTitle : ITeamsWindowTitle
{
    public IReadOnlyList<string> FindTitles(int rootProcessId)
    {
        var tree = ProcessTree.Of(rootProcessId);
        var titles = new List<string>();
        // EnumWindows walks the top-level windows in Z order, topmost first.
        EnumWindows(
            (window, _) =>
            {
                if (IsWindowVisible(window) && GetWindowThreadProcessId(window, out var processId) != 0 && tree.Contains((int)processId))
                {
                    var builder = new StringBuilder(512);
                    GetWindowText(window, builder, builder.Capacity);
                    if (builder.Length > 0)
                    {
                        titles.Add(builder.ToString());
                    }
                }

                return true;
            },
            IntPtr.Zero);
        return titles;
    }

    private delegate bool EnumWindowsProc(IntPtr window, IntPtr parameter);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr parameter);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr window, StringBuilder text, int maxCount);
}
