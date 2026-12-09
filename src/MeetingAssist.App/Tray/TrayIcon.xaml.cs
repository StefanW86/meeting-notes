using H.NotifyIcon;
using MeetingAssist.Core.Shell;
using MeetingAssist.Platform;

namespace MeetingAssist.App.Tray;

public sealed partial class TrayIcon : TaskbarIcon
{
    public TrayIcon(TrayViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        // x:Bind starts on Loading, which never comes: the icon is not part of a visual tree.
        Bindings.Update();
        ShowState();
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TrayViewModel.IsRecording))
            {
                ShowState();
            }
        };
        // Efficiency mode would slow the process down while the window is hidden, recording included.
        ForceCreate(enablesEfficiencyMode: false);
    }

    public TrayViewModel ViewModel { get; }

    private void ShowState()
    {
        var state = ViewModel.IsRecording ? "recording" : "ready";
        var color = TaskbarTheme.IsLight() ? "dark" : "white";
        Icon = new System.Drawing.Icon(Path.Combine(AppContext.BaseDirectory, "Assets", $"tray-{state}-{color}.ico"));
    }
}
