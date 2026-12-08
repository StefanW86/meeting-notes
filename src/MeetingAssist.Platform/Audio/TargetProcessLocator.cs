using System.ComponentModel;
using System.Diagnostics;
using MeetingAssist.Core.Recording;

namespace MeetingAssist.Platform.Audio;

public sealed class TargetProcessLocator(string processName) : ITargetProcessLocator
{
    /// <summary>Of several processes with the name the oldest, the root of the process tree.</summary>
    public int? Find()
    {
        var processes = Process.GetProcessesByName(processName);
        try
        {
            return processes
                .Select(process => (process.Id, Started: StartTime(process)))
                .Where(process => process.Started is not null)
                .OrderBy(process => process.Started)
                .Select(process => (int?)process.Id)
                .FirstOrDefault();
        }
        finally
        {
            foreach (var process in processes)
            {
                process.Dispose();
            }
        }
    }

    /// <returns>Null when the process has exited or is not accessible.</returns>
    private static DateTime? StartTime(Process process)
    {
        try
        {
            return process.HasExited ? null : process.StartTime;
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception)
        {
            return null;
        }
    }
}
