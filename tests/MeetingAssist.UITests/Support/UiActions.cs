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

    /// <summary>The raw WAVs of at least 2 s, or, once processing replaced them, the compressed file.</summary>
    public static bool HasAudio(string folder)
    {
        try
        {
            return new[] { "me.wav", "others.wav" }.All(file => TestAudio.Duration(Path.Combine(folder, file)).TotalSeconds >= 2.0);
        }
        catch (IOException)
        {
            // The compressed file exists before the WAVs are deleted.
            return File.Exists(Path.Combine(folder, "audio.m4a"));
        }
    }

    public static IReadOnlyList<MeetingAssist.Core.Model.Meeting> Meetings(TestProfile profile)
    {
        try
        {
            return new MeetingAssist.Core.Data.MeetingRepository(new MeetingAssist.Core.Data.Database(profile.Folder)).List();
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        }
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
