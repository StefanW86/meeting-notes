using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Data;
using MeetingAssist.Core.Recording;

namespace MeetingAssist.Core.Shell;

/// <summary>What closing the window and exiting the app do.</summary>
public sealed class AppLifetime(ISettingsStore settings, RecordingService recording, IDialogService dialogs, IAppShell shell)
{
    private bool exiting;

    public async Task CloseWindowAsync()
    {
        if (!settings.KeepRunningInTray)
        {
            await ExitAsync();
            return;
        }

        shell.HideWindow();
        if (!settings.TrayNoticeShown)
        {
            shell.ShowTrayNotice();
            settings.TrayNoticeShown = true;
        }
    }

    /// <summary>Asks first while recording; a running processing continues at the next start.</summary>
    public async Task ExitAsync()
    {
        if (exiting)
        {
            return;
        }

        exiting = true;
        try
        {
            await ConfirmStopAndExitAsync();
        }
        finally
        {
            exiting = false;
        }
    }

    private async Task ConfirmStopAndExitAsync()
    {
        if (recording.IsRecording)
        {
            shell.ShowWindow();
            if (!await dialogs.ConfirmStopAndExitAsync())
            {
                return;
            }

            try
            {
                await recording.StopAsync();
            }
            catch (Exception)
            {
                // The service has marked the meeting as failed; the app ends anyway.
            }
        }

        shell.Exit();
    }
}
