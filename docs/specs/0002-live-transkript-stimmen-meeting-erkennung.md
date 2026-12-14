# 0002 – Spec: Live-Transkript, Stimmzuordnung und Meeting-Erkennung

- **Status:** In Progress · **Datum:** 2026-12-14
- **Quelle:** [Plan 0002](../plans/0002-live-transkript-stimmen-meeting-erkennung.md) · **Fortschritt:** [tasks.json](0002-live-transkript-stimmen-meeting-erkennung.tasks.json)
- **Größe:** groß (12 Aufgaben, 3 Schichten, > 800 Zeilen, externe Integration Teams-Fenster) → Orchestrator + Subagenten
- **Umsetzung:** Skill `stefan:implement` (TDD, Reviews, Abschluss), Branch `feature/0002-live-transkript-stimmen-meeting-erkennung`
- **Vorab vom Nutzer:**
  - Für T11 (Teams-Fenster auslesen): während die Aufgabe läuft ein Teams-Meeting mit mindestens einem weiteren Teilnehmer, Teilnehmerbereich geöffnet, jemand spricht. Ohne das wird T11 `blocked`; alle anderen Aufgaben laufen ohne.
  - Für die Abnahme: ein echtes Teams-Meeting (belegt Meeting-Erkennung über die Audio-Sitzung, Schwellwert der Stimmerkennung mit echten Stimmen).
  - T05 lädt das Stimmabdruck-Modell (≈ 25 MB) aus dem Netz; die Quelle steht in T05.

## 1. Umfang
Die App transkribiert schon während der Aufnahme abschnittsweise und zeigt den Text mit Sprecher an; das Live-Transkript ist nach dem Stopp das gespeicherte Ergebnis. Redeabschnitte der Gegenseite werden lokal über Stimmabdrücke Personen zugeordnet, die der Nutzer einmal benennt und die in späteren Meetings wiedererkannt werden. Die App erkennt Beginn und Ende eines Teams-Meetings (Hinweis mit Start-Knopf, automatischer Stopp mit Karenzzeit), liest Teilnehmer und Sprecheranzeige aus dem Teams-Fenster und zeigt in den Einstellungen die Paketversion.

**Nicht im Umfang:** Wort-für-Wort-Echtzeit (Realtime-Schnittstelle) · Aufnahme ohne Klick · Kalenderanbindung (Microsoft 365 / Graph, Entra-Registrierung) · Stimmerkennung für die eigene Spur · mehrere Sprecher innerhalb eines Abschnitts trennen · erneute Gesamttranskription nach dem Stopp · stilles Lernen von Stimmprofilen · Zurücksetzen aller Stimmprofile auf einmal · andere Meeting-Tools, lokale Transkription, Englisch, ARM64, Windows 10, Telemetrie.

**Bewusst akzeptierte Risiken:**
- Stimmabdrücke (biometrische Daten) liegen unverschlüsselt in der lokalen Datenbank; die Einwilligung holt der Nutzer selbst ein.
- Ein Abschnitt hat genau einen Sprecher; sprechen mehrere ohne Pause, gilt der Abschnitt dem, dessen Stimme überwiegt.
- Das Auslesen des Teams-Fensters (Teilnehmer, Sprecheranzeige) ist keine stabile Schnittstelle und kann nach Teams-Updates leer bleiben.
- Die Spur „Andere“ ist das Ausgabegerät: auch andere Programme auf diesem Gerät werden Sprechern zugeordnet.
- Windows unterdrückt Benachrichtigungen bei „Nicht stören“; dann bleibt der Start-Hinweis aus.
- Bestehende Risiken aus Spec 0001 gelten weiter (Audio und Transkript an OpenAI, `MEETINGNOTES_*`-Schalter im Store-Build).

## 2. Stack, Plattformen, Struktur
- Unverändert: .NET 10, Windows App SDK 2.7.0 (WinUI 3), CommunityToolkit.Mvvm, Windows Community Toolkit, NAudio 3.3.0, Microsoft.Data.Sqlite, Microsoft.ML.OnnxRuntime 1.32.0, MSTest 4.5.3, FlaUI.UIA3 5.0.0. Neu im Produktcode: FlaUI.UIA3 in `MeetingNotes.Platform` (T11), ONNX-Modell für Stimmabdrücke in `MeetingNotes.Core` (T05). Keine weiteren Pakete.
- **Plattformen:** Windows 11 x64. **Test-Geräte:** Hauptfenster 1360×860, hell und dunkel (`MEETINGNOTES_THEME`), FlaUI; funktionale E2E in einem Theme, Sichtprüfung in beiden; E2E nacheinander, nur lokal.
- **Struktur:** wie bisher (`Core` Logik und ViewModels, `Platform` Windows-Zugriffe hinter Core-Schnittstellen, `App` Views ohne Logik). Neue Ordner: `Core/Live/`, `Core/Speakers/`, `Core/People/`, `Core/Teams/`, `Platform/Teams/`.

| Zweck | Befehl |
|---|---|
| Install / Dev | `dotnet restore` / `dotnet run --project src/MeetingNotes.App` |
| Alle Tests / Einzeltest | `dotnet test --project tests/MeetingNotes.Tests --no-progress` / `… --filter "FullyQualifiedName~<Klasse>"` |
| Lint / Typecheck | `dotnet format --verify-no-changes` / `dotnet build -warnaserror` |
| Build (Store-Paket) | `powershell -File scripts/build-msix.ps1 -Version <X.Y.Z>` |
| E2E | `powershell -File scripts/check.ps1 -E2EFilter <Klasse>` |
| Testdaten zurücksetzen / Testreste abräumen | entfällt (eigenes Profil je Test) / `powershell -File scripts/clean-test.ps1` |
| Prüfen (alles) | `powershell -File scripts/check.ps1` |

Neuer Test-Schalter (gelesen nur in `Core/AppEnvironment.cs`): `MEETINGNOTES_TEAMS_FILE` = JSON-Datei statt des echten Teams-Fensters (T09). `AppDriver.Launch` setzt ihn immer auf eine Datei im Testprofil, damit kein echtes Teams-Meeting die E2E-Tests beeinflusst.

## 3. Datenmodell
Migration Schritt 2 (nur hinzufügend, T02):
- `persons`: `id` PK · `name` TEXT NOT NULL UNIQUE COLLATE NOCASE · `created_at` UTC.
- `meeting_speakers`: `id` PK · `meeting_id` → meetings ON DELETE CASCADE · `number` INTEGER NOT NULL (fortlaufend je Meeting ab 1, UNIQUE mit `meeting_id`) · `person_id` NULL → persons ON DELETE SET NULL · `suggested_name` NULL · `embedding` BLOB NULL (Schwerpunkt der Stimmabdrücke dieses Sprechers, float32, auf Länge 1 normiert) · `sample_count` INTEGER NOT NULL DEFAULT 0.
- `voiceprints`: `id` PK · `person_id` NOT NULL → persons ON DELETE CASCADE · `meeting_speaker_id` NULL UNIQUE → meeting_speakers ON DELETE SET NULL · `embedding` BLOB NOT NULL · `created_at`. Entsteht nur durch eine Zuordnung des Nutzers; solange der Meeting-Sprecher existiert, folgt der Abdruck dessen Schwerpunkt.
- `meeting_participants`: `id` PK · `meeting_id` → meetings ON DELETE CASCADE · `name` TEXT NOT NULL COLLATE NOCASE · UNIQUE (`meeting_id`, `name`).
- `segments.speaker_id` INTEGER NULL → meeting_speakers ON DELETE SET NULL.
- `settings`: `VoiceRecognition` true · `MeetingDetection` true. Standard-Einwilligungstext erwähnt die Stimmerkennung (T06).
- Abgeleitet, nicht gespeichert: Anzeigename eines Abschnitts (Spur Ich → „Ich“; Sprecher mit Person → Personenname; Sprecher ohne Person → „Sprecher n“; ohne Sprecher → „Andere“).

## 4. Schnittstellen
- OpenAI unverändert: `POST /v1/audio/transcriptions` je Abschnitt, jetzt auch während der Aufnahme; Fehlerzuordnung wie Spec 0001.
- Teams (`ITeamsMeeting.Read()` → `TeamsMeetingSnapshot?`, `null` = kein Meeting; sonst `Participants`, `ActiveSpeaker`):
  - Meeting läuft = ein Prozess des Teams-Prozessbaums hat eine aktive Audio-Sitzung auf einem Aufnahmegerät (T09, Annahme).
  - Teilnehmer und aktiver Sprecher per UI Automation aus dem Meeting-Fenster (T11, Annahme); nicht lesbar → leere Liste bzw. `null`, nie ein Fehler.
  - Test: `MEETINGNOTES_TEAMS_FILE` → `{"inMeeting":true,"participants":["Anna Beispiel"],"activeSpeaker":"Anna Beispiel"}`; fehlende oder unlesbare Datei = kein Meeting.
- Windows-Benachrichtigungen (`AppNotification`) mit Schaltfläche; Argument `action=startRecording` bzw. `action=continueRecording`.

## 5. Anforderungen
**Live-Transkript**
- **REQ-01** Während der Aufnahme entstehen fortlaufend Abschnitte beider Spuren nach den Abschnittsregeln (Pause ≥ 1 s trennt, ≥ 250 ms Sprache, ±200 ms Rand); ein Abschnitt entsteht, sobald er abgeschlossen ist (Pause gesehen oder Höchstdauer erreicht). Die Höchstdauer eines Abschnitts ist 30 s (bisher 120 s), auch nach dem Stopp.
- **REQ-02** Jeder abgeschlossene Abschnitt wird sofort über OpenAI transkribiert. Die Aufnahme-Ansicht zeigt die Abschnitte nach Startzeit mit Zeit, Sprecher und Text, offene als „wird transkribiert …“; Abschnitte mit leerem Ergebnis verschwinden. Die Liste folgt dem neuesten Abschnitt, außer der Nutzer hat nach oben gescrollt.
- **REQ-03** Schlägt eine Live-Transkription fehl, laufen Aufnahme und Abschnittsbildung weiter: wiederholbarer Fehler → nächster Versuch frühestens nach 30 s; nicht wiederholbarer Fehler oder fehlender Schlüssel → keine weiteren Live-Versuche in dieser Aufnahme. Die Aufnahme-Ansicht nennt die Ursache und dass nach dem Stopp nachgeholt wird. Der Versuchszähler des Meetings bleibt unberührt.
- **REQ-04** Nach dem Stopp werden nur die noch nicht gebildeten Abschnitte gebildet und nur Abschnitte ohne Text transkribiert; kein Abschnitt geht zweimal an OpenAI. Danach Zusammenfassung, Kompression und Wiederholungen wie bisher.
- **REQ-05** Nach Absturz oder Beenden während einer Aufnahme mit Live-Abschnitten wird beim nächsten Start je Spur ab dem Ende des letzten gespeicherten Abschnitts weiter zerlegt: keine Dubletten, keine Lücke.

**Stimmen**
- **REQ-06** Für jeden Abschnitt der Spur Andere mit mindestens 1,5 s Sprache wird lokal ein Stimmabdruck berechnet. Ton und Stimmabdrücke verlassen dafür den Rechner nicht.
- **REQ-07** Zuordnung eines Abschnitts mit Stimmabdruck, in dieser Reihenfolge: ähnlichster Sprecher dieses Meetings über dem Schwellwert → dieser; sonst ähnlichste Person über dem Schwellwert → Sprecher dieses Meetings für diese Person; sonst neuer Sprecher mit der nächsten Nummer. Abschnitte ohne Stimmabdruck haben keinen Sprecher.
- **REQ-08** Der Anzeigename (Abschnitt 3) erscheint in Aufnahme-Ansicht, Meeting-Ansicht, Kopieren, Export und im Transkript für die Zusammenfassung.
- **REQ-09** Klick auf einen Sprecher der Spur Andere öffnet eine Auswahl aus Teilnehmern des Meetings, gespeicherten Personen und freier Eingabe. Die Auswahl ordnet den Sprecher der Person zu: alle seine Abschnitte zeigen den Namen, sein Stimmabdruck wird an der Person gespeichert. Das geht während der Aufnahme und im fertigen Meeting. Bei einem Abschnitt ohne Sprecher gilt die Auswahl nur für diesen Abschnitt, ohne Stimmabdruck.
- **REQ-10** Ein unbekannter Name (Vergleich getrimmt, ohne Groß/Klein) legt eine Person an; ein leerer Name wird abgelehnt.
- **REQ-11** Eine erneute Auswahl ordnet um: der Stimmabdruck dieses Sprechers wandert zur neuen Person. „Zuordnung aufheben“ macht ihn wieder zu „Sprecher n“ und entfernt den Stimmabdruck.
- **REQ-12** Eine zugeordnete Person wird in späteren Meetings ohne Zutun erkannt. Automatische Erkennung speichert keinen Stimmabdruck.
- **REQ-13** Schalter „Stimmen erkennen“ (Standard an). Aus: keine Stimmabdrücke, keine neuen Sprecher; vorhandene Zuordnungen bleiben sichtbar.

**Personen**
- **REQ-14** Seite „Personen“ (Seitenleiste): alphabetische Liste mit Name und Zahl der Meetings; Leerzustand mit Erklärung.
- **REQ-15** Umbenennen; leerer oder vergebener Name wird mit Meldung abgelehnt.
- **REQ-16** Zusammenführen von A in B: Zuordnungen und Stimmabdrücke von A gehören danach B, A ist entfernt.
- **REQ-17** Löschen nach Rückfrage entfernt Person und Stimmabdrücke; ihre Abschnitte zeigen wieder „Sprecher n“.
- **REQ-18** Ein gelöschtes Meeting lässt Personen und ihre Stimmabdrücke bestehen.

**Meeting-Erkennung**
- **REQ-19** Läuft die App, ist die Erkennung an und läuft keine Aufnahme, zeigt sie beim Wechsel „kein Meeting → Meeting“ (auch beim App-Start in ein laufendes Meeting) genau eine Windows-Benachrichtigung „Teams-Meeting erkannt“ mit der Schaltfläche „Aufnahme starten“.
- **REQ-20** Die Schaltfläche startet die Aufnahme und bringt das Fenster mit der Aufnahme-Ansicht nach vorn; scheitert der Start, erscheint der vorhandene Dialog. Ohne Klick entsteht keine Aufnahme.
- **REQ-21** Wurde während einer Aufnahme ein Meeting erkannt (auch wenn es beim Start von Hand schon lief) und endet es, beginnt eine Karenzzeit von 30 s: Benachrichtigung und Hinweis in der Aufnahme-Ansicht mit Restzeit und „Weiter aufnehmen“. Nach Ablauf stoppt die Aufnahme wie von Hand.
- **REQ-22** Kehrt das Meeting in der Karenzzeit zurück, endet sie und die Aufnahme läuft als ein Meeting weiter. „Weiter aufnehmen“ beendet sie ebenfalls; danach stoppt diese Aufnahme nicht mehr automatisch. Ein Stopp von Hand in der Karenzzeit wirkt wie immer.
- **REQ-23** Eine Aufnahme, während der nie ein Meeting erkannt wurde, stoppt nie automatisch.
- **REQ-24** Schalter „Teams-Meetings erkennen“ (Standard an). Aus: kein Hinweis, kein automatischer Stopp.

**Teilnehmer und Vorschläge**
- **REQ-25** Während der Aufnahme werden die aus Teams gelesenen Teilnehmernamen am Meeting gespeichert (Vereinigung über die Dauer, keine Dubletten).
- **REQ-26** Aufnahme- und Meeting-Ansicht zeigen die Teilnehmer; hinzufügen (Vorschläge aus gespeicherten Personen) und entfernen von Hand; leerer oder doppelter Name wird abgelehnt.
- **REQ-27** Liefert Teams keine Teilnehmer oder keinen Sprecher, bleibt die Liste, wie sie ist; kein Fehlerhinweis, die Aufnahme ist unberührt.
- **REQ-28** Hat ein Abschnitt der Spur Andere einen Sprecher ohne Person und ohne Vorschlag und zeigte Teams während mindestens 60 % der Abschnittsdauer denselben Namen, wird dieser als Vorschlag am Sprecher gespeichert; die Abschnitte zeigen „Name?“ mit „Bestätigen“.
- **REQ-29** Bestätigen ordnet zu wie REQ-09; ohne Bestätigung entsteht keine Person und kein Stimmabdruck. Ein unbestätigter Vorschlag bleibt im Meeting sichtbar; in Export, Kopie und Zusammenfassung steht „Sprecher n“.

**Version und Querschnitt**
- **REQ-30** Ein mit `build-msix.ps1 -Version X.Y.Z` gebautes Paket zeigt in den Einstellungen „Version X.Y.Z“; dieselbe Version steht im Paketmanifest.
- **REQ-31** Einwilligungstext (Standard), Datenschutzerklärung, Store-Text, README und `CLAUDE.md` beschreiben Live-Transkript, lokale Stimmerkennung und Meeting-Erkennung.
- **REQ-32** Wie bisher: alle Texte deutsch aus `Resources.resw`, nur Theme-Ressourcen, jedes bedienbare Steuerelement mit `AutomationId` und per Tastatur erreichbar; Netzverbindungen nur an OpenAI.

Geänderte Anforderungen aus Spec 0001: REQ-11 (Höchstdauer 30 s; „Andere“ wird zum Anzeigenamen), REQ-25 (Sprecher statt „Ich“/„Andere“), „Nicht im Umfang“ dort (Live-Transkript, Sprecher der Gegenseite, Meeting-Erkennung entfallen; automatische Aufnahme bleibt ausgeschlossen).

## 6. UI
- **Design:** keins (Entscheidung des Nutzers). Stil, Abstände und Komponenten wie die vorhandenen Ansichten (Spec 0001 Abschnitt 6): Karten `CardBackgroundFillColorDefaultBrush` Radius 4, Text `TextFillColorPrimary`/`Secondary`, Abstände 4/8/12/16/24, Rot nur für Aufnahme und Fehler.
- **Komponenten:** Transkriptliste `ItemsRepeater` (wie `MeetingPage`) · Sprecher `HyperlinkButton` mit `Flyout` · Namenseingabe `AutoSuggestBox` · Hinweise `InfoBar` · Listen `ListView` · Rückfragen `ContentDialog` · Schalter `SettingsCard` + `ToggleSwitch` · Fortschritt `ProgressRing` · Benachrichtigung `AppNotification` mit Schaltfläche.
- **Ansichten:**
  - **Aufnahme läuft** (`RecordingPage`, T04/T07/T09/T10): ab 1 000 px zwei Spalten: links (360 px) die vorhandenen Karten und die Karte „Teilnehmer“, rechts „Live-Transkript“; schmaler untereinander. Zustände des Transkripts: leer („Sobald jemand spricht, erscheint hier der Text.“), Abschnitt offen (`ProgressRing` + „wird transkribiert …“), pausiert (`InfoBar` Warnung mit Ursache), Karenzzeit (`InfoBar` mit Restzeit und „Weiter aufnehmen“).
  - **Meeting** (`MeetingPage`, T06/T07/T10): Sprecher im Transkript klickbar; Zeile „Teilnehmer“ unter Datum und Zeitraum mit „Bearbeiten“ (Flyout mit derselben Teilnehmer-Karte).
  - **Sprecher-Auswahl** (Flyout, T07): `AutoSuggestBox` mit Teilnehmern, dann Personen; „Zuordnen“, „Zuordnung aufheben“ (nur bei zugeordnetem Sprecher); Fehlermeldung bei leerem Namen. Vorschlag: „Name?“ und Schaltfläche „Bestätigen“ direkt in der Zeile (T10).
  - **Personen** (`PeoplePage`, T08): Eintrag „Personen“ in der Seitenleiste über „Einstellungen“; Liste mit Name, „n Meetings“, je Zeile Menü Umbenennen / Zusammenführen / Löschen; Leerzustand.
  - **Einstellungen** (T06, T09): zwei neue Schalter mit Beschreibung.

## 7. Builder-Entscheidungen
| Thema | Entscheidung | Grund |
|---|---|---|
| Live und Nachlauf | Ein gemeinsamer Schritt `MeetingTranscriber.AdvanceAsync(meetingId, final)`: zerlegt je Spur ab dem Ende des letzten Abschnitts, ordnet Sprecher zu, transkribiert offene Abschnitte. Live ruft ihn alle 2 s mit `final: false`, die Warteschlange einmal mit `final: true`. | Eine Regel an einer Stelle; Fortsetzung nach Absturz ergibt sich ohne zusätzlichen Zustand. |
| Lesen während der Aufnahme | Die WAV-Dateien werden beim Schreiben gelesen (`TimelineWavWriter` öffnet mit `FileShare.Read` und schreibt jede Sekunde durch). | Kein zweiter Tonpfad, kein Puffer im Speicher. |
| Höchstdauer | 30 s für alle Abschnitte | Text erscheint spätestens nach etwa 30 s; eine Regel für Live und Nachlauf. Bricht `SegmenterTests` (120 s) bewusst. |
| Stimmabdruck-Modell | WeSpeaker ResNet34-LM (VoxCeleb), ONNX, 256 Werte, über die vorhandene ONNX-Laufzeit; Merkmale (80 Mel-Bänder, 25 ms Fenster, 10 ms Schritt) in eigenem Code | Verglichen mit dem NuGet-Paket sherpa-onnx (fertige Sprecher-API, bringt aber eine eigene `onnxruntime.dll` mit, die mit Microsoft.ML.OnnxRuntime kollidiert) und 3D-Speaker CAM++ (kleiner, weniger verbreitet). Lizenz Apache-2.0 (Code), Modell CC BY 4.0. **Annahme**, Prüfpunkt T05; Rückfall sherpa-onnx statt Microsoft.ML.OnnxRuntime für beide Modelle. |
| Schwellwert | Kosinus-Ähnlichkeit ≥ 0,5; Person = Maximum über ihre Stimmabdrücke | Üblicher Startwert für dieses Modell. **Annahme**, mit Sprachsynthese-Stimmen in T05 belegt, mit echten Stimmen in der Abnahme. |
| Mindestlänge | 1,5 s Sprache je Abschnitt | Kürzere Abschnitte liefern unzuverlässige Abdrücke. |
| Stimmprofil | Stimmabdrücke je bestätigter Zuordnung (`voiceprints`), nicht ein gemittelter Wert je Person | Umzuordnen und Aufheben korrigieren das Profil ohne Rückrechnung; ein gelöschtes Meeting nimmt nichts weg. |
| Person löschen | Abschnitte zeigen wieder „Sprecher n“ | Auch der Name ist ein personenbezogenes Datum; keine Kopie des Namens am Sprecher. |
| Meeting-Signal | Aktive Audio-Sitzung des Teams-Prozessbaums auf einem Aufnahmegerät (NAudio `AudioSessionManager`) | Unabhängig von der Teams-Oberfläche; gilt für Meetings und Anrufe. Verglichen mit dem Meeting-Fenster per UI Automation (bricht bei Teams-Updates). **Annahme**, Prüfpunkt T09/Abnahme. |
| Abfrage | `MeetingWatcher` fragt `ITeamsMeeting` alle 2 s ab | Kein Ereignis für Sitzungswechsel über Prozessgrenzen nötig; 2 s sind für Hinweis und Sprecher-Vorschlag genau genug. |
| UI Automation | FlaUI.UIA3 in `Platform` | Schon im Repo, gepflegt, UIA3 liest Chromium-Fenster. Verglichen mit `System.Windows.Automation` (braucht die WPF-Laufzeit, älteres UIA). Selektoren **Annahme**, T11. |
| Karenzzeit | 30 s, zusätzlich als Hinweis in der Aufnahme-Ansicht | Deckt Wiedereinwahl ab; der Hinweis im Fenster wirkt auch bei „Nicht stören“. |
| Vorschlag | Mehrheit ≥ 60 % der 2-s-Proben eines Abschnitts | Kurze Fehlanzeigen von Teams erzeugen keinen Vorschlag. |
| Version | `build-msix.ps1` übergibt `-p:Version=X.Y.Z` an den Build | Die Einstellungen lesen die Assembly-Version; eine Quelle. |

**Unbelegte Annahmen (Prüfpunkt):** Modell und Merkmalsberechnung trennen Stimmen (T05) · Download-Quelle des Modells (T05) · Audio-Sitzung als Meeting-Signal (T09, Abnahme) · Benachrichtigung per FlaUI bedienbar (T09) · Aufbau des Teams-Fensters in UI Automation (T11) · Schwellwert mit echten Stimmen (Abnahme).

## 8. Tests
**Seams:** `MeetingTranscriber`, `LiveTranscription`, `ISpeakerEmbedder`, `SpeakerAssigner`, Repositories, `MeetingWatcher`, ViewModels; Windows hinter `ITeamsMeeting`, `IMeetingNotifications`.
Ebenen: Unit (Logik, ViewModels, `FakeTimeProvider`) · Integration (echte SQLite im Testprofil, `OpenAiStub`, WAV-Dateien, echtes Stimmabdruck-Modell mit Sprachsynthese-Stimmen) · E2E (FlaUI, Kernablauf je nutzersichtbarer Aufgabe; Teams über `MEETINGNOTES_TEAMS_FILE`, Ton über `MEETINGNOTES_AUDIO_FILES`).
Testdaten: jeder Test eigenes Profil (`TestProfile.Create()`), OpenAI nur über `OpenAiStub`; `Seed` legt Sprecher, Personen und Teilnehmer an (T06). App-Start und -Stopp nur über `AppDriver`. Kategorien `Audio` und `Live` nur auf ausdrücklichen Aufruf.

## 9. Aufgaben
| ID | Titel | Abhängig | Datei |
|---|---|---|---|
| T01 | Paketversion in den Einstellungen | – | [T01](0002-live-transkript-stimmen-meeting-erkennung/T01.md) |
| T02 | Datenmodell: Personen, Sprecher, Stimmabdrücke, Teilnehmer | – | [T02](0002-live-transkript-stimmen-meeting-erkennung/T02.md) |
| T03 | Fortlaufende Zerlegung und gemeinsamer Transkriptionsschritt | T02 | [T03](0002-live-transkript-stimmen-meeting-erkennung/T03.md) |
| T04 | Live-Transkript während der Aufnahme | T03 | [T04](0002-live-transkript-stimmen-meeting-erkennung/T04.md) |
| T05 | Lokale Stimmabdrücke | – | [T05](0002-live-transkript-stimmen-meeting-erkennung/T05.md) |
| T06 | Sprecher zuordnen und anzeigen | T04, T05 | [T06](0002-live-transkript-stimmen-meeting-erkennung/T06.md) |
| T07 | Sprecher per Klick einer Person zuordnen | T06 | [T07](0002-live-transkript-stimmen-meeting-erkennung/T07.md) |
| T08 | Personenliste | T07 | [T08](0002-live-transkript-stimmen-meeting-erkennung/T08.md) |
| T09 | Meeting-Erkennung: Start-Hinweis und automatischer Stopp | T08 | [T09](0002-live-transkript-stimmen-meeting-erkennung/T09.md) |
| T10 | Teilnehmer und Sprecher-Vorschläge | T09 | [T10](0002-live-transkript-stimmen-meeting-erkennung/T10.md) |
| T11 | Teams-Fenster auslesen | T10 | [T11](0002-live-transkript-stimmen-meeting-erkennung/T11.md) |
| T12 | Texte und Dokumentation | T10 | [T12](0002-live-transkript-stimmen-meeting-erkennung/T12.md) |

T01, T02 und T05 sind voneinander unabhängig. T06–T10 hängen aneinander, weil sie dieselben Dateien ändern (`RecordingPage.xaml`, `MeetingPage.xaml`, `SettingsPage.xaml`, `Resources.resw`, `MainWindow.xaml`).

## 10. Offene Punkte
keine
