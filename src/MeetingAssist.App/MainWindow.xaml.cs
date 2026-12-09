using System.Runtime.InteropServices;
using MeetingAssist.App.Views;
using MeetingAssist.Core.Meetings;
using MeetingAssist.Core.Model;
using MeetingAssist.Core.Navigation;
using MeetingAssist.Core.Search;
using MeetingAssist.Core.Shell;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.Windows.ApplicationModel.Resources;
using Windows.Graphics;
using Windows.System;

namespace MeetingAssist.App;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        Search = App.Services.GetRequiredService<SearchViewModel>();
        InitializeComponent();
        Title = new ResourceLoader().GetString("AppTitle");
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        // The caption buttons follow the Windows theme unless told otherwise; keep them in step with the app theme.
        var root = (FrameworkElement)Content;
        root.Loaded += (_, _) => ApplyCaptionButtonTheme(root);
        root.ActualThemeChanged += (_, _) => ApplyCaptionButtonTheme(root);

        // The list marks the meeting the content area shows.
        var meetings = App.Services.GetRequiredService<MeetingListViewModel>();
        ContentFrame.Navigated += (_, e) => meetings.Select(e.Content is MeetingPage ? ((Meeting)e.Parameter).Id : null);

        // AppWindow sizes are physical pixels; the design sizes are effective pixels.
        var scale = GetDpiForWindow(Microsoft.UI.Win32Interop.GetWindowFromWindowId(AppWindow.Id)) / 96.0;
        AppWindow.Resize(new SizeInt32((int)(1360 * scale), (int)(860 * scale)));
        var presenter = (OverlappedPresenter)AppWindow.Presenter;
        presenter.PreferredMinimumWidth = (int)(900 * scale);
        presenter.PreferredMinimumHeight = (int)(600 * scale);

        // X and Alt+F4 hide the window or exit, as the settings say.
        var lifetime = App.Services.GetRequiredService<AppLifetime>();
        AppWindow.Closing += async (_, e) =>
        {
            e.Cancel = true;
            await lifetime.CloseWindowAsync();
        };
    }

    public SearchViewModel Search { get; }

    private void OnSettingsClick(object sender, RoutedEventArgs e) =>
        App.Services.GetRequiredService<INavigationService>().NavigateTo(NavigationTarget.Settings);

    // The box handles Esc itself (closing its suggestions) and marks it as handled.
    private void OnSearchBoxLoaded(object sender, RoutedEventArgs e) =>
        ((UIElement)sender).AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(OnSearchKeyDown), handledEventsToo: true);

    private void OnSearchKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Escape)
        {
            Search.ClearCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void ApplyCaptionButtonTheme(FrameworkElement root) =>
        AppWindow.TitleBar.PreferredTheme = root.ActualTheme == ElementTheme.Dark ? TitleBarTheme.Dark : TitleBarTheme.Light;

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);
}
