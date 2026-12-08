using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.Data;
using MeetingAssist.Core.Recording;

namespace MeetingAssist.Core.Shell;

/// <summary>What closing the window and exiting the app do.</summary>
public sealed class AppLifetime(ISettingsStore settings, RecordingService recording, IDialogService dialogs, IAppShell shell)
{
    public Task CloseWindowAsync() => throw new NotImplementedException($"{settings}{recording}{dialogs}{shell}");

    public Task ExitAsync() => throw new NotImplementedException();
}
