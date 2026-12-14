using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Capturing;
using FlaUI.Core.Tools;
using FlaUI.UIA3;
using MeetingNotes.Core.Data;
using MeetingNotes.TestSupport;
using Microsoft.Data.Sqlite;

namespace MeetingNotes.UITests.Support;

/// <summary>Starts the built app with its own profile and closes exactly that process again.</summary>
public sealed class AppDriver : IDisposable
{
    private const int Width = 1360;
    private const int Height = 860;
    private const string PidFileName = "app.pid";

    private const uint WmClose = 0x0010;

    private readonly Process _process;
    private readonly Application _application;
    private readonly UIA3Automation _automation;
    private readonly TestProfile _profile;
    private readonly IntPtr _handle;

    private AppDriver(Process process, Application application, UIA3Automation automation, Window window, TestProfile profile)
    {
        _process = process;
        _application = application;
        _automation = automation;
        _profile = profile;
        Window = window;
        _handle = window.Properties.NativeWindowHandle.Value;
    }

    /// <summary>Stays valid while the window is hidden in the notification area.</summary>
    public Window Window { get; }

    public int ProcessId => _process.Id;

    public bool HasExited => _process.HasExited;

    public bool IsWindowVisible => IsVisible(_handle);

    public AutomationElement Desktop => _automation.GetDesktop();

    public static AppDriver Launch(TestProfile profile, IReadOnlyDictionary<string, string>? env = null)
    {
        var process = Start(profile, env);
        File.WriteAllText(Path.Combine(profile.Folder, PidFileName), process.Id.ToString());
        var application = Application.Attach(process.Id);
        var automation = new UIA3Automation();
        var window = application.GetMainWindow(automation, TimeSpan.FromSeconds(30))
            ?? throw new InvalidOperationException("Main window did not appear.");
        window.Patterns.Transform.Pattern.Resize(Width, Height);
        window.Focus();
        WaitForStableFrame(window);
        return new AppDriver(process, application, automation, window, profile);
    }

    /// <summary>Starts the app a second time with the same profile.</summary>
    /// <returns>Whether that second process ended on its own within 20 s.</returns>
    public static bool LaunchSecondInstance(TestProfile profile, IReadOnlyDictionary<string, string>? env = null)
    {
        using var process = Start(profile, env);
        if (process.WaitForExit(20_000))
        {
            return true;
        }

        process.Kill();
        process.WaitForExit();
        return false;
    }

    public AutomationElement Element(string automationId) =>
        Retry.WhileNull(() => Window.FindFirstDescendant(cf => cf.ByAutomationId(automationId)), TimeSpan.FromSeconds(10)).Result
        ?? throw new InvalidOperationException($"Element '{automationId}' not found.");

    /// <summary>An element in any window of the app, such as the menu of the notification area icon.</summary>
    public AutomationElement ElementInAnyWindow(string automationId) =>
        Retry.WhileNull(
            () => Desktop.FindAllChildren(cf => cf.ByProcessId(_process.Id))
                .Select(window => window.FindFirstDescendant(cf => cf.ByAutomationId(automationId)))
                .FirstOrDefault(element => element is not null),
            TimeSpan.FromSeconds(10)).Result
        ?? throw new InvalidOperationException($"Element '{automationId}' not found.");

    /// <summary>A button in a Windows notification of the app (shown outside the app's own windows), or null when none appears in time.</summary>
    public AutomationElement? NotificationButton(string name, TimeSpan timeout) =>
        Retry.WhileNull(
            () => Desktop.FindAllChildren(cf => cf.ByProcessId(_process.Id).Not())
                .Select(window => window.FindFirstDescendant(cf => cf.ByName(name).And(cf.ByControlType(FlaUI.Core.Definitions.ControlType.Button))))
                .FirstOrDefault(element => element is not null),
            timeout,
            TimeSpan.FromMilliseconds(500),
            ignoreException: true).Result;

    public bool WaitForExit(TimeSpan timeout) => _process.WaitForExit(timeout);

    /// <summary>Ends the app as closing its window does, also when the window is hidden; the setting makes closing exit.</summary>
    public void Dispose()
    {
        if (!_process.HasExited)
        {
            try
            {
                new SettingsStore(new Database(_profile.Folder)).KeepRunningInTray = false;
            }
            finally
            {
                SqliteConnection.ClearAllPools();
            }

            PostMessage(_handle, WmClose, IntPtr.Zero, IntPtr.Zero);
        }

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

    private static Process Start(TestProfile profile, IReadOnlyDictionary<string, string>? env)
    {
        var startInfo = new ProcessStartInfo(AppExecutable()) { UseShellExecute = false };
        startInfo.Environment["MEETINGNOTES_PROFILE"] = profile.Folder;
        // A real Teams call on this computer must not influence any test.
        startInfo.Environment["MEETINGNOTES_TEAMS_FILE"] = TeamsFile.PathOf(profile);
        foreach (var (name, value) in env ?? new Dictionary<string, string>())
        {
            startInfo.Environment[name] = value;
        }

        return Process.Start(startInfo) ?? throw new InvalidOperationException("App did not start.");
    }

    [DllImport("user32.dll", EntryPoint = "IsWindowVisible")]
    public static extern bool IsVisible(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

    private static string AppExecutable()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "MeetingNotes.slnx")))
        {
            root = root.Parent;
        }

        if (root is null)
        {
            throw new InvalidOperationException("Repository root not found.");
        }

        var exe = Path.Combine(root.FullName, @"bin\MeetingNotes.App\Debug\net10.0-windows10.0.26100.0\win-x64\MeetingNotes.App.exe");
        return File.Exists(exe) ? exe : throw new FileNotFoundException("App not built.", exe);
    }
}
