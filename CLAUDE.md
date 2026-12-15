# Meeting Notes

Windows-11-App (x64, WinUI 3, .NET 10): nimmt Mikrofon und Teams-Ton auf, transkribiert und fasst über OpenAI zusammen. Spec: `docs/specs/0001-teams-meeting-transkription.md`, `docs/specs/0002-live-transkript-stimmen-meeting-erkennung.md`.

| Zweck | Befehl |
|---|---|
| Install / Dev | `dotnet restore` / `dotnet run --project src/MeetingNotes.App` |
| Alle Tests / Einzeltest | `dotnet test --project tests/MeetingNotes.Tests --no-progress` / `… --filter "FullyQualifiedName~<Klasse>"` |
| Lint / Typecheck | `dotnet format --verify-no-changes` / `dotnet build -warnaserror` |
| E2E (eine Klasse) | `powershell -File scripts/check.ps1 -E2EFilter <Klasse>` |
| Store-Paket (MSIX) | `powershell -File scripts/build-msix.ps1 -Version <X.Y.Z>` (`-SelfSigned` für lokale Tests; Ergebnis in `artifacts/`) |
| Prüfen (alles) / Testreste abräumen | `powershell -File scripts/check.ps1` (`-Filter <Name>`, `-SkipE2E`; ohne `Audio`/`Live`) / `powershell -File scripts/clean-test.ps1` |

- Integration: main, merge
- E2E: FlaUI gegen die unpackaged gebaute App, nur lokal auf diesem Windows-Rechner, nacheinander (ein Desktop, echte Maus und Tastatur); App-Start und -Stopp nur über `AppDriver` (startet `bin/MeetingNotes.App/Debug/…/MeetingNotes.App.exe`, gebaut von `dotnet build` bzw. `check.ps1`). Test-Geräte: Fenster 1360×860, hell und dunkel (`MEETINGNOTES_THEME`).
- Test-Schalter (gelesen nur in `Core/AppEnvironment.cs`): `MEETINGNOTES_PROFILE` = Profilordner (ohne: gepackt `ApplicationData.Current.LocalFolder`, unpackaged `%LOCALAPPDATA%\MeetingNotes`); `MEETINGNOTES_THEME` = `Light`/`Dark` erzwingt das Theme (ohne: System); `MEETINGNOTES_TEAMS_FILE` = JSON-Datei statt des echten Teams-Meeting-Zustands (`AppDriver` setzt sie immer auf `<profil>\teams.json`, Helfer `TeamsFile`).
- Jeder Test nutzt ein eigenes Profil (`TestProfile.Create()`, `%TEMP%\MeetingNotes.Test.<guid>`); OpenAI nur über `OpenAiStub` (`MEETINGNOTES_OPENAI_BASEURL`), Ton über Dateien (`MEETINGNOTES_AUDIO_FILES`, `MEETINGNOTES_TARGET_PROCESS`). Testkategorien `Audio` und `Live` laufen nur lokal und auf ausdrücklichen Aufruf.
- Bekannte Fehlschläge der E2E-Suite: `docs/testumgebung.md`.
- Vorschau: `dotnet run --project src/MeetingNotes.App` (Desktop-App, kein Port).
- Design: https://claude.ai/artifact/AVV6VkA97sZF6hiRffMWTm#page-p0001 · nur WinUI 3 und Windows Community Toolkit, nur Theme-Ressourcen, Texte deutsch in `Resources.resw`.
- Aufbau: Logik und ViewModels in `MeetingNotes.Core`, Windows-Zugriffe in `MeetingNotes.Platform` hinter Core-Schnittstellen, Views ohne Logik in `MeetingNotes.App`.
- Nicht im Umfang: Wort-für-Wort-Echtzeit, Aufnahme ohne Klick, Kalenderanbindung (Microsoft 365), Stimmerkennung der eigenen Spur, andere Meeting-Tools, lokale Transkription, Englisch, ARM64, Windows 10, Telemetrie.
- Akzeptierte Risiken: Audio und Transkript gehen an OpenAI; Schlüssel im Windows-Tresor ist für Programme desselben Benutzers lesbar; Daten lokal unverschlüsselt; Stimmabdrücke liegen lokal unverschlüsselt; das Auslesen des Teams-Fensters kann nach Teams-Updates leer bleiben; `MEETINGNOTES_*`-Schalter wirken auch im Store-Build.
