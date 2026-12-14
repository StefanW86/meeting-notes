using System.Globalization;

namespace MeetingNotes.Core.Data;

public sealed class SettingsStore(Database database) : ISettingsStore
{
    public string MicrophoneDeviceId
    {
        get => Read(nameof(MicrophoneDeviceId)) ?? SettingsDefaults.MicrophoneDeviceId;
        set => Write(nameof(MicrophoneDeviceId), value);
    }

    public string MicrophoneDeviceName
    {
        get => Read(nameof(MicrophoneDeviceName)) ?? string.Empty;
        set => Write(nameof(MicrophoneDeviceName), value);
    }

    public bool RecordMicrophone
    {
        get => Read(nameof(RecordMicrophone)) is { } text ? bool.Parse(text) : SettingsDefaults.RecordMicrophone;
        set => Write(nameof(RecordMicrophone), value.ToString());
    }

    public bool VoiceRecognition
    {
        get => Read(nameof(VoiceRecognition)) is { } text ? bool.Parse(text) : SettingsDefaults.VoiceRecognition;
        set => Write(nameof(VoiceRecognition), value.ToString());
    }

    public bool MeetingDetection
    {
        get => Read(nameof(MeetingDetection)) is { } text ? bool.Parse(text) : SettingsDefaults.MeetingDetection;
        set => Write(nameof(MeetingDetection), value.ToString());
    }

    public string Hotkey
    {
        get => Read(nameof(Hotkey)) ?? SettingsDefaults.Hotkey;
        set => Write(nameof(Hotkey), value);
    }

    public int AudioRetentionDays
    {
        get => Read(nameof(AudioRetentionDays)) is { } text
            ? int.Parse(text, CultureInfo.InvariantCulture)
            : SettingsDefaults.AudioRetentionDays;
        set
        {
            if (!SettingsDefaults.AllowedRetentionDays.Contains(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "Retention must be 7, 14, 30 or 90 days.");
            }

            Write(nameof(AudioRetentionDays), value.ToString(CultureInfo.InvariantCulture));
        }
    }

    public bool StartWithWindows
    {
        get => Read(nameof(StartWithWindows)) is { } text ? bool.Parse(text) : SettingsDefaults.StartWithWindows;
        set => Write(nameof(StartWithWindows), value.ToString());
    }

    public bool KeepRunningInTray
    {
        get => Read(nameof(KeepRunningInTray)) is { } text ? bool.Parse(text) : SettingsDefaults.KeepRunningInTray;
        set => Write(nameof(KeepRunningInTray), value.ToString());
    }

    public bool TrayNoticeShown
    {
        get => Read(nameof(TrayNoticeShown)) is { } text && bool.Parse(text);
        set => Write(nameof(TrayNoticeShown), value.ToString());
    }

    public string ConsentText
    {
        get => NotBlankOr(Read(nameof(ConsentText)), SettingsDefaults.ConsentText);
        set => Write(nameof(ConsentText), value);
    }

    public string SummaryPrompt
    {
        get => NotBlankOr(Read(nameof(SummaryPrompt)), SettingsDefaults.SummaryPrompt);
        set => Write(nameof(SummaryPrompt), value);
    }

    private static string NotBlankOr(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value;

    private string? Read(string key)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM settings WHERE key = $key";
        command.Parameters.AddWithValue("$key", key);
        return command.ExecuteScalar() as string;
    }

    private void Write(string key, string value)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO settings (key, value) VALUES ($key, $value) ON CONFLICT (key) DO UPDATE SET value = $value";
        command.Parameters.AddWithValue("$key", key);
        command.Parameters.AddWithValue("$value", value);
        command.ExecuteNonQuery();
    }
}
