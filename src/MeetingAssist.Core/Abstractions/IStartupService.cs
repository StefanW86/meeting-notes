namespace MeetingAssist.Core.Abstractions;

/// <summary>Starting the app with Windows.</summary>
public interface IStartupService
{
    StartupState GetState();

    void SetEnabled(bool enabled);
}
