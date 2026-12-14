# 0001 – Spec: Teams-Meetings lokal aufnehmen, transkribieren und zusammenfassen

- **Status:** Done · **Datum:** 2026-12-08
- **Quelle:** [Plan 0001](../plans/0001-teams-meeting-transkription.md) · **Fortschritt:** [tasks.json](0001-teams-meeting-transkription.tasks.json)
- **Größe:** groß (14 Aufgaben, 3 Schichten, neues Projekt, > 800 Zeilen, externe Integration) → Orchestrator + Subagenten
- **Umsetzung:** Skill `stefan:implement` (TDD, Reviews, Abschluss), Branch `feature/0001-teams-meeting-transkription`
- **Vorab vom Nutzer:**
  - .NET SDK 10 installieren (installiert ist nur 8.0): `winget install Microsoft.DotNet.SDK.10`. Nötig vor T01.
  - Umgebungsvariable `OPENAI_API_KEY` (Benutzer-Variable) für die `Live`-Tests in T06. Ohne sie bleiben die OpenAI-Annahmen aus Abschnitt 7 unbelegt.
  - Für die Abnahme: ein Teams-Meeting mit Ton (belegt Titelvorschlag und Teams-Spur am echten Meeting).
  - Für die Veröffentlichung (T14 baut alles vor, der Upload wartet darauf): Entwicklerkonto im Partner Center, App-Name reservieren, Identity-Werte als Repository-Variablen `STORE_IDENTITY_NAME`, `STORE_PUBLISHER`, `STORE_PUBLISHER_DISPLAY_NAME`, `STORE_PRODUCT_ID`; Entra-App mit Partner-Center-Zugriff als Secrets `STORE_TENANT_ID`, `STORE_CLIENT_ID`, `STORE_CLIENT_SECRET`, `STORE_SELLER_ID`; Kontaktangabe und öffentliche URL für die Datenschutzerklärung; erste Einreichung von Hand.

## 1. Umfang
Windows-Desktop-App, die auf Knopfdruck das eigene Mikrofon und ausschließlich den Ton von Microsoft Teams in zwei Spuren aufnimmt, nach dem Stopp ein Transkript mit Zeitstempeln („Ich“/„Andere“) und eine Zusammenfassung über OpenAI erzeugt und Meetings lokal durchsuchbar hält.

**Nicht im Umfang:** Live-Transkript · automatische Meeting-Erkennung oder Aufnahme, Erinnerungen · Trennung oder Benennung einzelner Sprecher der Gegenseite, Namen aus Teams/Outlook · andere Meeting-Tools, Aufnahme des ganzen Ausgabegeräts · lokale Transkription · virtuelle Audiogeräte · Word/PDF-Export, mehrere Zusammenfassungs-Vorlagen, Fachbegriffslisten · englische Oberfläche, ARM64, Windows 10 · Teilen von Meetings, Cloud-Synchronisation, Benutzerkonten · Telemetrie.

**Bewusst akzeptierte Risiken:**
- Meeting-Audio und Transkript gehen an OpenAI (Schlüssel des Nutzers).
- Die Einwilligung der Teilnehmer holt der Nutzer selbst ein; die App bietet nur den Hinweistext an.
- Der Schlüssel in der Windows-Anmeldeinformationsverwaltung ist für andere Programme desselben Windows-Benutzers lesbar; Meeting-Daten liegen unverschlüsselt im Benutzerprofil.
- Ohne Headset nimmt das Mikrofon auch die Lautsprecher auf: Beiträge der anderen erscheinen dann zusätzlich unter „Ich“.
- Abschnitte entstehen an Sprechpausen; sprechen mehrere der Gegenseite ohne Pause, bilden sie einen Abschnitt.
- Der Titelvorschlag aus dem Teams-Fenster ist unbelegt (Rückfall: Datum und Uhrzeit).
- Test-Schalter per Umgebungsvariable (`MEETINGNOTES_*`) sind auch im Store-Build wirksam.

## 2. Stack, Plattformen, Struktur
- C# auf .NET 10 (LTS; .NET 11 wird vom Windows App SDK noch nicht ausdrücklich unterstützt), Windows App SDK 2.7.0 (WinUI 3; in T01 mit SettingsCard und TaskbarIcon belegt, kein Rückfall nötig), CommunityToolkit.Mvvm 8.4.2, CommunityToolkit.WinUI SettingsControls 8.3.261203, CommunityToolkit Labs MarkdownTextBlock, H.NotifyIcon.WinUI 2.4.1, NAudio 3.3.0, Microsoft.ML.OnnxRuntime + Silero VAD, Microsoft.Data.Sqlite 11.0.0 (FTS5), Markdig, `HttpClient` gegen die OpenAI-API (`gpt-transcribe`, `gpt-6.1-terra`).
- Tests: MSTest 4.5.3 auf Microsoft.Testing.Platform, FlaUI.UIA3 5.0.0.
- **Plattformen:** Windows 11 x64, native Desktop-App; Auslieferung als MSIX über den Microsoft Store, Entwicklung und Tests unpackaged.
- **Test-Geräte:** Hauptfenster 1360×860 im hellen und im dunklen Theme (`MEETINGNOTES_THEME`), bedient mit FlaUI (echte Maus und Tastatur). Funktionale E2E-Testfälle laufen in einem Theme, visuelle Testfälle in beiden. E2E läuft nacheinander (ein Desktop), nicht in CI.
- **Projektstruktur** (legt T01 an):
  ```
  src/MeetingNotes.Core/        net10.0 – Domäne, Daten, Verarbeitung, ViewModels, Schnittstellen zu Windows
  src/MeetingNotes.Platform/    net10.0-windows – Audio, Teams-Prozess, Tresor, Tastenkürzel, Autostart
  src/MeetingNotes.App/         WinUI 3 – Views, Komposition (Composition/*.cs), Strings/de-DE/Resources.resw
  tests/MeetingNotes.TestSupport/  TestProfile, OpenAiStub, TestAudio
  tests/MeetingNotes.Tests/     Unit und Integration
  tests/MeetingNotes.UITests/   E2E (FlaUI), Support/AppDriver.cs, Support/Seed.cs
  scripts/                       check.ps1, clean-test.ps1, build-msix.ps1
  ```
  Je Klasse eine Datei, Testklasse `<Klasse>Tests`. Logik nur in Core, Views ohne Logik.

| Zweck | Befehl |
|---|---|
| Install | `dotnet restore` |
| Dev | `dotnet run --project src/MeetingNotes.App` |
| Alle Tests / Einzeltest | `dotnet test --project tests/MeetingNotes.Tests --no-progress` / `… --filter "FullyQualifiedName~<Klasse>"` |
| Lint / Typecheck | `dotnet format --verify-no-changes` / `dotnet build -warnaserror` |
| Build (Store-Paket) | `powershell -File scripts/build-msix.ps1 -Version <x.y.z>` |
| E2E | `powershell -File scripts/check.ps1 -E2EFilter <Klasse>` |
| Testdaten zurücksetzen / Branch-Umgebung abräumen | entfällt (jedes Testprofil ist ein eigener Temp-Ordner) / `powershell -File scripts/clean-test.ps1` |
| Prüfen: Lint, Typecheck, Unit, E2E, nur Fehler und Zusammenfassung | `powershell -File scripts/check.ps1` |

Test-Schalter (nur Umgebungsvariablen): `MEETINGNOTES_PROFILE` (Profilordner, Tresor-Name, Instanz-Schlüssel), `MEETINGNOTES_THEME`, `MEETINGNOTES_OPENAI_BASEURL`, `MEETINGNOTES_AUDIO_FILES` (Dateien statt Geräte), `MEETINGNOTES_TARGET_PROCESS` (Standard `ms-teams`).

## 3. Datenmodell
SQLite `<profil>\meetingnotes.db` (WAL, Fremdschlüssel an, Version über `user_version`).
- `meetings`: `id` PK · `title` NOT NULL · `started_at` UTC NOT NULL (Index) · `duration_ms` · `status` (`Recording`, `Queued`, `Transcribing`, `Summarizing`, `Done`, `Failed`) · `error` NULL (`Network`, `RateLimit`, `Server`, `InvalidKey`, `Quota`, `BadRequest`, `MissingKey`, `Unknown`) · `attempt` · `next_attempt_at` NULL · `summary` NULL (Markdown) · `summary_edited` · `processed_at` NULL · `audio_deleted_at` NULL.
- `segments`: `id` PK · `meeting_id` → meetings ON DELETE CASCADE · `track` (`Me`, `Others`) · `start_ms` · `end_ms` · `text` NULL (NULL = offen, leer = keine Sprache). Index `(meeting_id, start_ms)`.
- `settings`: `key` PK · `value`. Schlüssel und Standardwerte: `MicrophoneDeviceId` leer · `Hotkey` `Ctrl+Alt+R` · `AudioRetentionDays` 30 (7/14/30/90) · `StartWithWindows` false · `KeepRunningInTray` true · `ConsentText` · `SummaryPrompt` (Wortlaut in T02).
- `search_index`: FTS5 über Titel, Abschnittstexte, Zusammenfassungen.
- Dateien: `<profil>\audio\<id>\me.wav`, `others.wav` (16 kHz, mono, 16 bit) bis zur erfolgreichen Verarbeitung, danach `audio.m4a` (Stereo: links Ich, rechts Andere). Löschdatum = `processed_at` + Frist (berechnet, nicht gespeichert).
- OpenAI-Schlüssel: Windows-Anmeldeinformationsverwaltung, Ressource `MeetingNotes`.

## 4. Schnittstellen
Kein eigener Server. OpenAI (Basis `https://api.openai.com`, Bearer-Schlüssel des Nutzers):
- `POST /v1/audio/transcriptions` (multipart: `model=gpt-transcribe`, `file` WAV, optional `prompt`) → `{"text", "languages"}`.
- `POST /v1/responses` (`model=gpt-6.1-terra`, `instructions`, `input`) → Ausgabetext.
- `GET /v1/models` zur Schlüsselprüfung.
- Fehlerzuordnung (wiederholbar: Netz, Zeitlimit, 408, 429 Rate-Limit, 5xx, unlesbare Antwort; nicht wiederholbar: 401/403, 429 Guthaben/Limit, 400/404/413/422, fehlender Schlüssel): Tabelle in T06.

## 5. Anforderungen
**Aufnahme**
- **REQ-01** Eine Aufnahme beginnt ausschließlich durch eine Nutzeraktion (Knopf im Fenster, Menü im Infobereich, Tastenkürzel), dann sofort für beide Spuren.
- **REQ-02** Die Teams-Spur enthält nur den Ton des Teams-Prozesses samt Kindprozessen, die Mikrofonspur das eingestellte Mikrofon; der Ton im Meeting wird nicht verändert.
- **REQ-03** Läuft Teams beim Start nicht oder fehlt ein Mikrofon, erscheint ein Dialog mit „Erneut versuchen“/„Abbrechen“; es entsteht keine Aufnahme und kein Meeting.
- **REQ-04** Während der Aufnahme zeigen Seitenleiste (roter Block mit Laufzeit und Stopp) und Aufnahme-Ansicht (Pegel beider Spuren) den Zustand; es läuft nie mehr als eine Aufnahme.
- **REQ-05** Titelvorschlag aus dem Teams-Fenster, sonst „Meeting vom TT.MM.JJJJ, HH:MM“; änderbar, leerer Titel wird abgelehnt.
- **REQ-06** Die Aufnahme-Ansicht bietet den Einwilligungshinweis zum Kopieren an; die Aufnahme hängt nicht davon ab.
- **REQ-07** Stopp speichert das Meeting mit Dauer und Status „Wartet“ und öffnet es.
- **REQ-08** Beide Spuren haben dieselbe Zeitachse ab Aufnahmestart (Abweichung ≤ 100 ms); Lücken einer Quelle werden mit Stille gefüllt.
- **REQ-09** Fällt eine Tonquelle aus, läuft die Aufnahme mit der anderen weiter und die Aufnahme-Ansicht weist darauf hin.
- **REQ-10** Nach einem Absturz während der Aufnahme ist das bis dahin Aufgenommene beim nächsten Start als Meeting vorhanden und wird verarbeitet.

**Verarbeitung**
- **REQ-11** Zerlegung je Spur in Abschnitte an Sprechpausen (Regeln in T05); Mikrofon = „Ich“, Teams = „Andere“; Reihenfolge nach Startzeit.
- **REQ-12** Jeder Abschnitt wird über OpenAI transkribiert; Abschnitte mit leerem Ergebnis erscheinen nicht.
- **REQ-13** Nach vollständigem Transkript entsteht die Zusammenfassung mit der Anweisung aus den Einstellungen (Standard: Kurzfassung, Themen, Entscheidungen, Aufgaben mit Verantwortlichen, offene Punkte, in der Sprache des Meetings).
- **REQ-14** Ohne erkannte Sprache ist das Meeting fertig, ohne Zusammenfassung und ohne OpenAI-Aufruf.
- **REQ-15** Meetings werden nacheinander in Aufnahme-Reihenfolge verarbeitet; Status und Fortschritt („x von y Abschnitten“) sind ablesbar.
- **REQ-16** Wiederholbare Fehler: höchstens 5 automatische Versuche, Wartezeiten 1, 2, 5, 15 Minuten (`Retry-After` als Minimum); fertige Abschnitte werden nie erneut gesendet.
- **REQ-17** Nicht wiederholbare Fehler beenden die Verarbeitung sofort mit Ursache, ohne automatischen Versuch.
- **REQ-18** „Jetzt erneut versuchen“ ist bei jedem fehlgeschlagenen Meeting möglich und setzt fort.
- **REQ-19** Ohne Schlüssel bleibt ein Meeting unverarbeitet; nach dem Speichern eines Schlüssels startet die Verarbeitung von selbst.
- **REQ-20** Ein Neustart während der Verarbeitung setzt fort, ohne Dubletten.
- **REQ-21** Nach Erfolg liegt das Audio als eine komprimierte Datei vor, die Rohdateien sind gelöscht; bei Fehlschlag bleiben sie erhalten.
- **REQ-22** Audio wird nach der eingestellten Frist ab erfolgreicher Verarbeitung gelöscht (Prüfung beim Start und stündlich); Transkript und Zusammenfassung bleiben; unfertige Meetings behalten ihr Audio.

**Meetings**
- **REQ-23** Meeting-Liste, neueste zuerst, gruppiert Heute / Diese Woche / Älter, mit Zeit, Dauer und Status-Marke; die ganze Zeile öffnet.
- **REQ-24** Leerzustand mit drei Schritten; fehlt der Schlüssel, ein Warnhinweis mit Weg in die Einstellungen.
- **REQ-25** Meeting-Ansicht: Titel, Datum und Zeitraum, Zusammenfassung links, Transkript rechts (unter 1 000 px untereinander) mit Zeitstempel, „Ich“/„Andere“, Text.
- **REQ-26** Unfertige Meetings zeigen Schritte, Fortschritt, bei Fehlschlag Ursache, nächsten Versuch und „Jetzt erneut versuchen“; die Ansicht aktualisiert sich selbst.
- **REQ-27** Titel ändern (leer wird abgelehnt).
- **REQ-28** Meeting löschen nach Rückfrage: entfernt Daten und Audio endgültig und bricht eine laufende Verarbeitung dieses Meetings ab.
- **REQ-29** Transkript bearbeiten (Abschnittstexte), Speichern/Abbrechen; geleerte Abschnitte verschwinden.
- **REQ-30** Zusammenfassung bearbeiten (Markdown-Quelltext).
- **REQ-31** „Neu erzeugen“ nutzt das korrigierte Transkript und die aktuelle Anweisung; fragt vor dem Ersetzen einer bearbeiteten Zusammenfassung; bei Fehler bleibt die alte.
- **REQ-32** Kopieren von Zusammenfassung, Transkript oder beidem als Markdown-Text und HTML.
- **REQ-33** Export als Markdown-Datei über den Speichern-Dialog, Vorschlag `JJJJ-MM-TT <Titel>.md`.
- **REQ-34** Wiedergabe ab dem Beginn eines Abschnitts, Leiste mit Wiedergabe/Pause, Position, Schieberegler und Löschdatum; nach dem Löschen nur der Hinweis.
- **REQ-35** Volltextsuche ab 2 Zeichen über Titel, Transkripte und Zusammenfassungen (Wortanfang, Groß/Klein und Umlaut-Schreibweise egal), Trefferliste mit Anzahl und markiertem Ausschnitt, Sprung zur markierten Fundstelle, „Keine Treffer“, Leeren stellt die Liste wieder her.

**Einstellungen**
- **REQ-36** OpenAI-Schlüssel speichern (Windows-Anmeldeinformationsverwaltung), nie im Klartext anzeigen, prüfen (gültig/ungültig/nicht erreichbar), entfernen.
- **REQ-37** Mikrofon wählen (Standard: Kommunikationsgerät); fehlt das gewählte, wird das Standardgerät genommen und darauf hingewiesen.
- **REQ-38** Tastenkürzel ändern; ungültige oder belegte Kombinationen werden mit Meldung abgelehnt.
- **REQ-39** Löschfrist 7/14/30/90 Tage; Änderungen gelten auch für vorhandene Aufnahmen.
- **REQ-40** Einwilligungshinweis und Anweisung für die Zusammenfassung ändern und auf den Standard zurücksetzen; leer = Standard.
- **REQ-41** Schalter „Mit Windows starten“ (spiegelt den Zustand von Windows) und „Beim Schließen im Infobereich weiterlaufen“.

**Infobereich, Tastenkürzel, Lebensdauer**
- **REQ-42** Symbol im Infobereich mit zwei Zuständen, Tooltip mit Laufzeit, Menü je Zustand, Linksklick öffnet das Fenster.
- **REQ-43** Das globale Tastenkürzel schaltet Start/Stopp um, auch bei verborgenem Fenster; scheitert der Start, kommt das Fenster mit dem Dialog nach vorn.
- **REQ-44** Schließen verbirgt das Fenster (mit „weiterlaufen“) oder beendet die App; endet die App während einer Aufnahme, fragt sie und speichert die Aufnahme vor dem Beenden.
- **REQ-45** Nur eine Instanz je Profil; ein zweiter Start holt das vorhandene Fenster nach vorn.
- **REQ-46** Mit Windows gestartet erscheint die App ohne Fenster im Infobereich.

**Querschnitt**
- **REQ-47** Hell/Dunkel und Akzentfarbe folgen Windows; nur Theme-Ressourcen, keine festen Farbwerte; Rot nur für Aufnahme und Fehler.
- **REQ-48** Alle sichtbaren Texte deutsch aus `Resources.resw`.
- **REQ-49** Meeting-Daten liegen nur lokal im Profil; Netzverbindungen gehen nur an OpenAI; keine Telemetrie.
- **REQ-50** Store-fähiges MSIX (Mikrofon, Internet, Autostart), Datenschutzerklärung, Store-Texte, CI für Prüfung und Veröffentlichung.
- **REQ-51** Jedes bedienbare Steuerelement hat eine `AutomationId` und ist per Tastatur erreichbar.

## 6. UI
- **Design:** https://claude.ai/artifact/AVV6VkA97sZF6hiRffMWTm#page-p0001
- **Stil:** Windows-11-Fluent mit den Standardstilen von WinUI 3. Hintergrund Mica, Inhaltsfläche `LayerFillColorDefaultBrush` mit Radius 8, Karten `CardBackgroundFillColorDefaultBrush` (Radius 4), Text `TextFillColorPrimary`/`Secondary`, Akzent = Systemakzent, Rot aus `SystemFillColorCritical*` nur für Aufnahme und Fehler. Schrift Segoe UI Variable (Standard-Typografie: Titel 24/32 halbfett, Abschnittstitel 16/22 halbfett, Text 14/20, Nebentext 12/16). Seitenleiste 320 px, Abstände 4/8/12/16/24. Hell und Dunkel nach System.
- **Komponenten** (nur WinUI 3 und Windows Community Toolkit): Knopf `Button` (Akzent: `AccentButtonStyle`) · Menüknopf `DropDownButton`/`Button` + `MenuFlyout` · Suchfeld `AutoSuggestBox` · Listen `ListView` (gruppiert über `CollectionViewSource`), Transkript `ItemsRepeater` · Hinweis `InfoBar` · Dialog `ContentDialog` · Fortschritt `ProgressBar`/`ProgressRing` · Einstellungen `SettingsCard` mit `PasswordBox`, `ComboBox`, `ToggleSwitch`, `TextBox` · Schieberegler `Slider` · Markdown `MarkdownTextBlock` · Markierung `TextHighlighter` · Infobereich `TaskbarIcon` (H.NotifyIcon) mit `MenuFlyout` · Speichern-Dialog `FileSavePicker` · Benachrichtigung `AppNotification`. Ohne Fertig-Element, daher `Border` + `TextBlock`: Status-Marke, roter Aufnahme-Block, Karten.
- **Ansichten:**
  - Meeting (`project/Main.dc.html`): Seitenleiste (Aufnahme-Knopf, Suche, Liste, Einstellungen), rechts Kopf mit Titel und Aktionen, Zusammenfassung und Transkript, Wiedergabeleiste. Klick auf Listenzeile öffnet, Klick auf Abschnitt wählt ihn. T08–T10.
  - Aufnahme läuft (`project/Recording.dc.html`): roter Block, Titel, Hinweis-Karte, Pegel. T04.
  - Leerzustand (`project/Empty.dc.html`). T08.
  - Verarbeitung/Fehler (`project/Failed.dc.html`): Status-Marken in der Liste, Schritte, Fehlerhinweis. T08.
  - Suche (`project/Search.dc.html`): Trefferliste, Markierungen. T11.
  - Einstellungen (`project/Settings.dc.html`). T12.
  - Dialog „Teams wurde nicht gefunden“ (`project/DialogLight.dc.html`, `project/DialogDark.dc.html`). T04.
  - Menü im Infobereich (`project/Tray.dc.html`, bereit/Aufnahme, hell/dunkel). T13.
  - Ohne eigenes Artboard (Aufbau in der Aufgabendatei): Bearbeiten-Zustände (T09), Rückfragen Löschen/Beenden/Verwerfen (T08, T13, T09), Dialog „Kein Mikrofon gefunden“ (wie Teams-Dialog, T04).

## 7. Builder-Entscheidungen
| Thema | Entscheidung | Grund |
|---|---|---|
| .NET-Version | .NET 10 (LTS) | Für .NET 11 fehlt eine Zusage des Windows App SDK; gleiche Supportdauer. |
| Tonaufnahme | NAudio 3.3.0 mit eingebautem Prozess-Loopback; Rückfall eigenes Interop | Gepflegt, ein Paket für Mikrofon und Loopback. Verglichen mit CsWin32-Eigenbau (mehr Code) und AudioGraph (kein Prozess-Loopback). Loopback selbst ist per Spike belegt (`referenz/ProcessLoopbackSpike.cs.txt`). |
| Andere-Spur (Nachtrag 2026-12-14) | Loopback des Ausgabegeräts, auf dem Teams spielt, statt Prozess-Loopback | Prozess-Loopback liefert für Streams der Kategorie „Communications“ Stille (belegt per Test `OthersSourceTests`; so spielt Teams Gespräche ab, siehe microsoft/Windows-classic-samples#414). Folge: Auch andere Programme auf diesem Gerät landen in der Spur. |
| Aufnahmeformat | WAV 16 kHz mono je Spur, Zeitachse über die Uhr | Loopback liefert 16 kHz direkt (belegt); absturzfest durch Kopf-Reparatur; Abschnitte lassen sich ohne Dekodieren schneiden. Etwa 115 MB je Stunde und Spur bis zur Verarbeitung. |
| Aufbewahrungsformat | AAC `.m4a` Stereo, 96 kbit/s (≈ 43 MB je Stunde) | `MediaPlayer` spielt es mit Sprungziel ab. Verglichen mit Ogg/Opus (≈ 14 MB je Stunde, aber Windows spielt es nicht ab; eigener Player nötig). Größer als die im Plan geschätzten 15–30 MB. |
| Sprechpausen | Silero VAD (ONNX) | Robust gegen Raumgeräusche auf der Mikrofonspur; verglichen mit Pegelschwelle (schickt Geräusche zur Transkription) und WebRTC-VAD-Wrappern (ungepflegt). Annahme, Prüfpunkt T05. |
| Abschnittsregeln | Pause ≥ 1 s trennt, ≥ 250 ms Sprache, ±200 ms Rand, höchstens 120 s | Redebeiträge bleiben zusammen; kurze Geräusche entfallen. |
| OpenAI-Modelle | `gpt-transcribe`, `gpt-6.1-terra` | Empfohlenes Transkriptionsmodell; ältere werden am 26.02.2027 abgeschaltet. Zusammenfassung kostet je Meeting Cent-Beträge, Qualität geht vor. |
| OpenAI-Zugriff | `HttpClient` statt SDK | Drei Aufrufe; umstellbare Basis-URL für den Stub. |
| Wiederholung | 5 Versuche, 1/2/5/15 min | Deckt kurze Ausfälle ab, ohne endlos zu laufen. |
| Datenhaltung | Microsoft.Data.Sqlite direkt mit FTS5 | Volltext bräuchte auch mit EF Core Roh-SQL. |
| Schlüssel | `PasswordVault` | Vom Nutzer bestätigt; funktioniert gepackt und unpackaged. |
| Tests der Oberfläche | unpackaged Build + FlaUI | Einfachster Start der exe; Paket-APIs liegen hinter Schnittstellen. |
| Standard-Tastenkürzel | Strg+Alt+R | Im Design gezeigt, selten belegt. |

**Unbelegte Annahmen (Prüfpunkt in der genannten Aufgabe):** Verträglichkeit von Community Toolkit und H.NotifyIcon mit Windows App SDK 2.7 (T01) · NAudio-API für Prozess-Loopback (T03) · Titel des Teams-Meetingfensters (T04, Abnahme) · Silero VAD unter .NET 10 (T05) · Feldnamen der Responses-API, Verhalten bei Stille, Modellzugriff (T06, `Live`) · AAC-Encoder und Wiedergabe (T07, T10) · MarkdownTextBlock (T08) · MSIX-Umschaltung, Capabilities (T14).

## 8. Tests
**Seams:** ViewModels und Dienste in Core (`RecordingService`, `IProcessingQueue`, `ISegmenter`, `IOpenAiClient`, Repositories, `ISearchService`); Windows-Zugriffe hinter Schnittstellen.
Ebenen: Unit (Logik, ViewModels, gefälschte Zeit) · Integration (echte SQLite im Testprofil, `OpenAiStub`, Datei-Audio; Kategorien `Audio` und `Live` nur lokal) · E2E (FlaUI gegen die unpackaged gebaute App, Kernabläufe je Aufgabe).
Testdaten: jedes Testprofil ist ein eigener Temp-Ordner mit eigener Datenbank, eigenem Tresor-Eintrag und eigener Instanz; `scripts/clean-test.ps1` räumt Reste ab. Start und Stopp der App gehören `AppDriver`, nie einem Agenten von Hand.

## 9. Aufgaben
| ID | Titel | Abhängig | Datei |
|---|---|---|---|
| T01 | Fundament: Projektstruktur, App-Gerüst, Test-Infrastruktur | – | [T01](0001-teams-meeting-transkription/T01.md) |
| T02 | Datenhaltung: Meetings, Abschnitte, Einstellungen, Suchindex | T01 | [T02](0001-teams-meeting-transkription/T02.md) |
| T03 | Tonaufnahme in zwei zeitgleiche Spuren | T02 | [T03](0001-teams-meeting-transkription/T03.md) |
| T04 | Aufnahme-Ablauf und Aufnahme-Ansicht | T03 | [T04](0001-teams-meeting-transkription/T04.md) |
| T05 | Zerlegung in Abschnitte an Sprechpausen | T02 | [T05](0001-teams-meeting-transkription/T05.md) |
| T06 | OpenAI-Anbindung und Schlüssel-Tresor | T02 | [T06](0001-teams-meeting-transkription/T06.md) |
| T07 | Verarbeitung: Warteschlange, Wiederholung, Kompression | T04, T05, T06 | [T07](0001-teams-meeting-transkription/T07.md) |
| T08 | Meeting-Liste, Meeting-Ansicht, Leer- und Fehlerzustand | T07 | [T08](0001-teams-meeting-transkription/T08.md) |
| T09 | Bearbeiten, Neu erzeugen, Kopieren, Export | T08 | [T09](0001-teams-meeting-transkription/T09.md) |
| T10 | Audio-Wiedergabe und Löschfrist | T09 | [T10](0001-teams-meeting-transkription/T10.md) |
| T11 | Volltextsuche mit Fundstellen | T10 | [T11](0001-teams-meeting-transkription/T11.md) |
| T12 | Einstellungen | T11 | [T12](0001-teams-meeting-transkription/T12.md) |
| T13 | Infobereich, Tastenkürzel, Schließen, Einzelinstanz, Autostart | T12 | [T13](0001-teams-meeting-transkription/T13.md) |
| T14 | Store-Paket, Datenschutzerklärung, CI | T13 | [T14](0001-teams-meeting-transkription/T14.md) |
| T15 | Build-Ausgabe neben src/ (bin/, obj/ je Projekt) | T14 | [T15](0001-teams-meeting-transkription/T15.md) |

T08–T13 hängen aneinander, weil sie dieselben Dateien ändern (`MainWindow.xaml`, `MeetingPage.xaml`, `Resources.resw`). T03, T05 und T06 sind voneinander unabhängig.

## 10. Offene Punkte
keine
