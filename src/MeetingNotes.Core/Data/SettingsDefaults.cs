namespace MeetingNotes.Core.Data;

public static class SettingsDefaults
{
    public const string MicrophoneDeviceId = "";
    public const bool RecordMicrophone = true;
    public const bool VoiceRecognition = true;
    public const bool MeetingDetection = true;
    public const string Hotkey = "Ctrl+Alt+R";
    public const int AudioRetentionDays = 30;
    public const bool StartWithWindows = false;
    public const bool KeepRunningInTray = true;

    public const string ConsentText =
        "Hinweis: Ich lasse dieses Meeting für ein Protokoll aufnehmen und automatisch transkribieren; dabei werden Stimmen den Sprechern zugeordnet. "
        + "Die Aufnahme wird nach der Auswertung gelöscht. Wer nicht einverstanden ist, sagt bitte kurz Bescheid.";

    public const string SummaryPrompt =
        "Fasse das Meeting in der Sprache des Transkripts zusammen. "
        + "Gliedere in: Kurzfassung (2–3 Sätze), Besprochene Themen, Entscheidungen, "
        + "Aufgaben mit Verantwortlichen und Termin, Offene Punkte. "
        + "Erfinde nichts; lasse Abschnitte ohne Inhalt weg. "
        + "Antworte in Markdown mit Überschriften der Ebene 2 und Listen.";

    public static readonly IReadOnlyList<int> AllowedRetentionDays = [7, 14, 30, 90];
}
