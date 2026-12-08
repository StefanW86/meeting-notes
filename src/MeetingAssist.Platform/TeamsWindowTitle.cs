using System.Runtime.InteropServices;
using System.Text;
using MeetingAssist.Core.Abstractions;

namespace MeetingAssist.Platform;

public sealed class TeamsWindowTitle : ITeamsWindowTitle
{
    private const uint SnapshotProcess = 2;

    public IReadOnlyList<string> FindTitles(int rootProcessId)
    {
        var tree = ProcessTree(rootProcessId);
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

    private static HashSet<int> ProcessTree(int rootProcessId)
    {
        var parents = new List<(int Id, int Parent)>();
        var snapshot = CreateToolhelp32Snapshot(SnapshotProcess, 0);
        try
        {
            var entry = new ProcessEntry { Size = (uint)Marshal.SizeOf<ProcessEntry>() };
            for (var found = Process32First(snapshot, ref entry); found; found = Process32Next(snapshot, ref entry))
            {
                parents.Add(((int)entry.ProcessId, (int)entry.ParentProcessId));
            }
        }
        finally
        {
            CloseHandle(snapshot);
        }

        var tree = new HashSet<int> { rootProcessId };
        for (var grew = true; grew;)
        {
            grew = false;
            foreach (var (id, parent) in parents)
            {
                grew |= tree.Contains(parent) && tree.Add(id);
            }
        }

        return tree;
    }

    private delegate bool EnumWindowsProc(IntPtr window, IntPtr parameter);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry
    {
        public uint Size;
        public uint Usage;
        public uint ProcessId;
        public UIntPtr DefaultHeapId;
        public uint ModuleId;
        public uint Threads;
        public uint ParentProcessId;
        public int PriorityClassBase;
        public uint Flags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string ExeFile;
    }

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr parameter);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr window, StringBuilder text, int maxCount);

    [DllImport("kernel32.dll")]
    private static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint processId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Process32First(IntPtr snapshot, ref ProcessEntry entry);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Process32Next(IntPtr snapshot, ref ProcessEntry entry);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);
}
