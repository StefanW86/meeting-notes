using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.Windows.ApplicationModel.Resources;
using Windows.Graphics;

namespace MeetingAssist.App;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Title = new ResourceLoader().GetString("AppTitle");
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        // The caption buttons follow the Windows theme unless told otherwise; keep them in step with the app theme.
        var root = (FrameworkElement)Content;
        root.Loaded += (_, _) => ApplyCaptionButtonTheme(root);
        root.ActualThemeChanged += (_, _) => ApplyCaptionButtonTheme(root);

        // AppWindow sizes are physical pixels; the design sizes are effective pixels.
        var scale = GetDpiForWindow(Microsoft.UI.Win32Interop.GetWindowFromWindowId(AppWindow.Id)) / 96.0;
        AppWindow.Resize(new SizeInt32((int)(1360 * scale), (int)(860 * scale)));
        var presenter = (OverlappedPresenter)AppWindow.Presenter;
        presenter.PreferredMinimumWidth = (int)(900 * scale);
        presenter.PreferredMinimumHeight = (int)(600 * scale);
    }

    private void ApplyCaptionButtonTheme(FrameworkElement root) =>
        AppWindow.TitleBar.PreferredTheme = root.ActualTheme == ElementTheme.Dark ? TitleBarTheme.Dark : TitleBarTheme.Light;

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);
}
