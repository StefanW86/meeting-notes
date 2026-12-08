using System.Diagnostics;
using FlaUI.Core.AutomationElements;
using MeetingAssist.TestSupport;

namespace MeetingAssist.UITests.Support;

/// <summary>Steps that several E2E tests share.</summary>
public static class UiActions
{
    /// <summary>The page slides in for about 300 ms after the element appears; a click during that, or right before it starts, lands beside the button.</summary>
    public static void ClickWhenSettled(AutomationElement element)
    {
        var interval = TimeSpan.FromMilliseconds(500);
        var deadline = DateTime.UtcNow.AddSeconds(10);
        var previous = element.BoundingRectangle;
        while (true)
        {
            Thread.Sleep(interval);
            var current = element.BoundingRectangle;
            if (current == previous)
            {
                break;
            }

            Assert.IsLessThan(deadline, DateTime.UtcNow, "The element keeps moving.");
            previous = current;
        }

        element.Click();
    }

    /// <summary>The ids of the sections in time order.</summary>
    public static IReadOnlyList<long> SectionIds(TestProfile profile, long meetingId)
    {
        try
        {
            return new MeetingAssist.Core.Data.SegmentRepository(new MeetingAssist.Core.Data.Database(profile.Folder)).GetByMeeting(meetingId).Select(segment => segment.Id).ToList();
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        }
    }

    /// <summary>The text on the Windows clipboard.</summary>
    public static string ReadClipboard()
    {
        var info = new ProcessStartInfo("powershell", "-NoProfile -Command Get-Clipboard -Raw")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        using var process = Process.Start(info)!;
        var text = process.StandardOutput.ReadToEnd().TrimEnd();
        process.WaitForExit();
        return text;
    }
}
