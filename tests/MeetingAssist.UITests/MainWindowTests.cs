using System.Diagnostics;
using System.Drawing;
using FlaUI.Core.Capturing;
using MeetingAssist.TestSupport;
using MeetingAssist.UITests.Support;

namespace MeetingAssist.UITests;

[TestClass]
public sealed class MainWindowTests
{
    [TestMethod]
    public void AppStartsWithShellAndStopsOnDispose()
    {
        using var profile = TestProfile.Create();
        int processId;
        using (var app = AppDriver.Launch(profile))
        {
            processId = app.ProcessId;
            Assert.AreEqual("MeetingAssist", app.Window.Title);
            app.Element("Sidebar");
            app.Element("ContentFrame");
            app.Element("SettingsButton");
        }

        Assert.IsFalse(Process.GetProcesses().Any(p => p.Id == processId), "App process still running after Dispose.");
    }

    [TestMethod]
    [DataRow("Dark")]
    [DataRow("Light")]
    public void ThemeVariableSetsContentBackground(string theme)
    {
        using var profile = TestProfile.Create();
        using var app = AppDriver.Launch(profile, new Dictionary<string, string> { ["MEETINGASSIST_THEME"] = theme });

        using var image = Capture.Element(app.Element("ContentFrame"));
        var brightness = AverageBrightness(image.Bitmap);

        if (theme == "Dark")
        {
            Assert.IsLessThan(0.3, brightness);
        }
        else
        {
            Assert.IsGreaterThan(0.7, brightness);
        }
    }

    private static double AverageBrightness(Bitmap bitmap)
    {
        // Sample the inner area, away from the rounded border.
        double sum = 0;
        var count = 0;
        for (var x = bitmap.Width / 4; x < bitmap.Width * 3 / 4; x += 8)
        {
            for (var y = bitmap.Height / 4; y < bitmap.Height * 3 / 4; y += 8)
            {
                var pixel = bitmap.GetPixel(x, y);
                sum += (pixel.R + pixel.G + pixel.B) / (3 * 255.0);
                count++;
            }
        }

        return sum / count;
    }
}
