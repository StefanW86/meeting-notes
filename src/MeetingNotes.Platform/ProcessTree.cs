using System.Runtime.InteropServices;

namespace MeetingNotes.Platform;

internal static class ProcessTree
{
    private const uint SnapshotProcess = 2;

    /// <summary>The process and all processes started by it, directly or not.</summary>
    public static HashSet<int> Of(int rootProcessId)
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

    [DllImport("kernel32.dll")]
    private static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint processId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Process32First(IntPtr snapshot, ref ProcessEntry entry);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Process32Next(IntPtr snapshot, ref ProcessEntry entry);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);
}
