using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.Teams;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;

namespace MeetingNotes.App;

/// <summary>Registers the app for Windows notifications; must be created once at start, before any notification is shown.</summary>
public sealed class MeetingNotifications : IMeetingNotifications
{
    private const string Tag = "meeting";
    private const string Action = "action";
    private const string StartAction = "startRecording";
    private const string ContinueAction = "continueRecording";

    private readonly IStrings _strings;

    public MeetingNotifications(IStrings strings)
    {
        _strings = strings;
        try
        {
            // Unpackaged, buttons only report back when this is subscribed before registering.
            AppNotificationManager.Default.NotificationInvoked += (_, args) =>
            {
                switch (args.Arguments.TryGetValue(Action, out var action) ? action : null)
                {
                    case StartAction:
                        StartRequested?.Invoke(this, EventArgs.Empty);
                        break;
                    case ContinueAction:
                        ContinueRequested?.Invoke(this, EventArgs.Empty);
                        break;
                }
            };
            AppNotificationManager.Default.Register();
        }
        catch (Exception)
        {
            // Without notifications the app still works; a failure here must not keep it from starting.
        }
    }

    public event EventHandler? StartRequested;

    public event EventHandler? ContinueRequested;

    public void ShowMeetingStarted() =>
        Show(_strings.Get("MeetingStartedNotice_Title"), _strings.Get("MeetingStartedNotice_Text"), _strings.Get("MeetingStartedNotice_Button"), StartAction);

    public void ShowStopCountdown(int seconds) =>
        Show(_strings.Get("StopCountdownNotice_Title"), _strings.Format("StopCountdownNotice_Text", seconds), _strings.Get("StopCountdownNotice_Button"), ContinueAction);

    // Waits briefly: on exit the process may end before an asynchronous removal has run.
    public void Clear()
    {
        try
        {
            AppNotificationManager.Default.RemoveByTagAsync(Tag).AsTask().Wait(TimeSpan.FromSeconds(1));
        }
        catch (Exception)
        {
            // Nothing to remove, or Windows does not answer: neither may keep the caller from going on.
        }
    }

    private static void Show(string title, string text, string button, string action)
    {
        var notification = new AppNotificationBuilder()
            .AddText(title)
            .AddText(text)
            .AddButton(new AppNotificationButton(button).AddArgument(Action, action))
            .SetTag(Tag)
            .BuildNotification();
        Show(notification);
    }

    /// <summary>Shows a notification; does nothing when Windows refuses it, e.g. after a failed registration.</summary>
    public static void Show(AppNotification notification)
    {
        try
        {
            AppNotificationManager.Default.Show(notification);
        }
        catch (Exception)
        {
            // A missing notification is no reason to end the app.
        }
    }
}
