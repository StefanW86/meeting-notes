using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Capturing;
using FlaUI.Core.Tools;
using FlaUI.UIA3;
using MeetingAssist.TestSupport;

namespace MeetingAssist.UITests.Support;

/// <summary>Starts the built app with its own profile and closes exactly that process again.</summary>
public sealed class AppDriver : IDisposable
{
    private const int Width = 1360;
    private const int Height = 860;
    private const string PidFileName = "app.pid";

    private readonly Process _process;
    private readonly Application _application;
    private readonly UIA3Automation _automation;

    private AppDriver(Process process, Application application, UIA3Automation automation, Window window)
    {
        _process = process;
        _application = application;
        _automation = automation;
        Window = window;
    }

    public Window Window { get; }

    public int ProcessId => _process.Id;

    public static AppDriver Launch(TestProfile profile, IReadOnlyDictionary<string, string>? env = null)
    {
        var startInfo = new ProcessStartInfo(AppExecutable()) { UseShellExecute = false };
        startInfo.Environment["MEETINGASSIST_PROFILE"] = profile.Folder;
        foreach (var (name, value) in env ?? new Dictionary<string, string>())
        {
            startInfo.Environment[name] = value;
        }

        var process = Process.Start(startInfo) ?? throw new InvalidOperationException("App did not start.");
        File.WriteAllText(Path.Combine(profile.Folder, PidFileName), process.Id.ToString());
        var application = Application.Attach(process.Id);
        var automation = new UIA3Automation();
        var window = application.GetMainWindow(automation, TimeSpan.FromSeconds(30))
            ?? throw new InvalidOperationException("Main window did not appear.");
        window.Patterns.Transform.Pattern.Resize(Width, Height);
        window.Focus();
        WaitForStableFrame(window);
        return new AppDriver(process, application, automation, window);
    }

    public AutomationElement Element(string automationId) =>
        Retry.WhileNull(() => Window.FindFirstDescendant(cf => cf.ByAutomationId(automationId)), TimeSpan.FromSeconds(10)).Result
        ?? throw new InvalidOperationException($"Element '{automationId}' not found.");

    public void Dispose()
    {
        _application.Close();
        if (!_process.WaitForExit(10_000))
        {
            _process.Kill();
            _process.WaitForExit();
        }

        _process.Dispose();
        _application.Dispose();
        _automation.Dispose();
    }

    // The window fades in after it appears; screenshots taken before that show the desktop behind it.
    private static void WaitForStableFrame(Window window)
    {
        var previous = Array.Empty<byte>();
        Retry.WhileFalse(
            () =>
            {
                using var image = Capture.Element(window);
                var current = Pixels(image.Bitmap);
                var stable = current.AsSpan().SequenceEqual(previous);
                previous = current;
                return stable;
            },
            TimeSpan.FromSeconds(5),
            TimeSpan.FromMilliseconds(200));
    }

    private static byte[] Pixels(Bitmap bitmap)
    {
        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var bytes = new byte[data.Stride * data.Height];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            return bytes;
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
    }

    private static string AppExecutable()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "MeetingAssist.slnx")))
        {
            root = root.Parent;
        }

        if (root is null)
        {
            throw new InvalidOperationException("Repository root not found.");
        }

        var exe = Path.Combine(root.FullName, @"src\MeetingAssist.App\bin\Debug\net10.0-windows10.0.26100.0\win-x64\MeetingAssist.App.exe");
        return File.Exists(exe) ? exe : throw new FileNotFoundException("App not built.", exe);
    }
}
