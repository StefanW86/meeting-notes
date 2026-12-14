using MeetingNotes.Core.Data;

namespace MeetingNotes.Tests.Audio;

/// <summary>Counts how often the retention is read: once per check.</summary>
internal sealed class CountingSettings(ISettingsStore inner) : ISettingsStore
{
    public int Reads { get; private set; }

    public int AudioRetentionDays
    {
        get
        {
            Reads++;
            return inner.AudioRetentionDays;
        }
        set => inner.AudioRetentionDays = value;
    }

    public string MicrophoneDeviceId { get => inner.MicrophoneDeviceId; set => inner.MicrophoneDeviceId = value; }

    public string MicrophoneDeviceName { get => inner.MicrophoneDeviceName; set => inner.MicrophoneDeviceName = value; }

    public bool RecordMicrophone { get => inner.RecordMicrophone; set => inner.RecordMicrophone = value; }

    public bool VoiceRecognition { get => inner.VoiceRecognition; set => inner.VoiceRecognition = value; }

    public bool MeetingDetection { get => inner.MeetingDetection; set => inner.MeetingDetection = value; }

    public string Hotkey { get => inner.Hotkey; set => inner.Hotkey = value; }

    public bool StartWithWindows { get => inner.StartWithWindows; set => inner.StartWithWindows = value; }

    public bool KeepRunningInTray { get => inner.KeepRunningInTray; set => inner.KeepRunningInTray = value; }

    public bool TrayNoticeShown { get => inner.TrayNoticeShown; set => inner.TrayNoticeShown = value; }

    public string ConsentText { get => inner.ConsentText; set => inner.ConsentText = value; }

    public string SummaryPrompt { get => inner.SummaryPrompt; set => inner.SummaryPrompt = value; }
}
