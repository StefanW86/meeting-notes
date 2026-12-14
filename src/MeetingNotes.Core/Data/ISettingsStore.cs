namespace MeetingNotes.Core.Data;

public interface ISettingsStore
{
    string MicrophoneDeviceId { get; set; }

    /// <summary>The name of the chosen microphone as it was shown, for when the device is not connected; empty for the default.</summary>
    string MicrophoneDeviceName { get; set; }

    /// <summary>Off: only the output device is recorded, what the user says is missing.</summary>
    bool RecordMicrophone { get; set; }

    /// <summary>Whether voices are told apart and matched to known persons.</summary>
    bool VoiceRecognition { get; set; }

    /// <summary>Whether the app notices a running Teams meeting.</summary>
    bool MeetingDetection { get; set; }

    string Hotkey { get; set; }

    /// <exception cref="ArgumentOutOfRangeException">The value is not one of <see cref="SettingsDefaults.AllowedRetentionDays"/>.</exception>
    int AudioRetentionDays { get; set; }

    bool StartWithWindows { get; set; }

    bool KeepRunningInTray { get; set; }

    /// <summary>Whether the notice about running on in the notification area was shown in this profile.</summary>
    bool TrayNoticeShown { get; set; }

    /// <summary>Reads as the default when blank.</summary>
    string ConsentText { get; set; }

    /// <summary>Reads as the default when blank.</summary>
    string SummaryPrompt { get; set; }
}
