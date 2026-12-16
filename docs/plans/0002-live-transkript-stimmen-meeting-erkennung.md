# 0002 – Live-Transkript, Stimmzuordnung und Meeting-Erkennung

- **Status:** Accepted
- **Datum:** 2026-12-14

## Absicht
Meeting Notes transkribiert heute erst nach dem Stopp und kennt nur „Ich“ und „Gegenseite“. Der Nutzer führt immer wieder Meetings mit denselben Personen und will schon während des Gesprächs mitlesen, wer was gesagt hat, ohne die Aufnahme von Hand starten und stoppen zu müssen. Dazu kommen: Live-Transkript, Teilnehmerliste aus Teams, lokale Stimmerkennung mit gespeicherten Personen, Erkennung von Meeting-Start und -Ende, und eine korrekte Versionsanzeige.

## User Stories
1. Als Nutzer will ich während der Aufnahme das Transkript mit kurzer Verzögerung mitlesen, damit ich Gesagtes nachschlagen kann, ohne das Meeting zu unterbrechen.
2. Als Nutzer will ich, dass die App die Teilnehmer des laufenden Teams-Meetings ausliest und am Meeting speichert, damit ich sie nicht eintippen muss.
3. Als Nutzer will ich, dass die Redeabschnitte der Gegenseite einzelnen Personen zugeordnet werden, damit das Transkript zeigt, wer gesprochen hat.
4. Als Nutzer will ich eine unbekannte Stimme einmal einer Person zuordnen, damit die App diese Person in späteren Meetings von selbst erkennt.
5. Als Nutzer will ich Namensvorschläge aus der Sprecheranzeige von Teams bestätigen können, damit ich Namen nicht selbst heraussuchen muss.
6. Als Nutzer will ich gespeicherte Personen ansehen, umbenennen, zusammenführen und löschen, damit falsche oder nicht mehr gewünschte Stimmprofile verschwinden.
7. Als Nutzer will ich beim Beginn eines Teams-Meetings einen Hinweis mit Start-Knopf bekommen, damit ich keine Aufnahme vergesse.
8. Als Nutzer will ich, dass die Aufnahme nach dem Ende des Meetings von selbst stoppt, damit keine Leeraufnahmen entstehen.
9. Als Nutzer will ich in den Einstellungen die Version des installierten Pakets sehen, damit ich weiß, welcher Stand läuft.

## Ziele
- Text erscheint etwa 10–30 Sekunden nach dem Gesagten, mit Sprecher.
- Transkript und Zusammenfassung sind kurz nach dem Stopp fertig, ohne doppelte Transkriptionskosten.
- Eine einmal zugeordnete Person wird in späteren Meetings ohne Zutun erkannt; keine Obergrenze für die Zahl der Personen.
- Nichts wird ohne Klick des Nutzers aufgenommen; kein Stimmprofil entsteht ohne Bestätigung.
- Fällt eine der fragilen Quellen aus (Teams-Fenster, Netz), läuft die Aufnahme unverändert weiter.

## Nicht-Ziele
- Wort-für-Wort-Echtzeit (Streaming über die Realtime-Schnittstelle).
- Automatische Aufnahme ohne Klick.
- Kalenderanbindung (Microsoft 365 / Graph), Eingeladene statt Anwesende.
- Andere Meeting-Tools als Teams, lokale Transkription des Textes, Englisch, ARM64, Windows 10, Telemetrie (wie bisher).
- Stimmerkennung für die eigene Spur: „Ich“ bleibt „Ich“.
- Erneute Gesamttranskription nach dem Stopp.

## Anti-Ziele
- Kein stilles Lernen: ein falsches Stimmprofil, das unbemerkt entsteht, ist schlimmer als ein fehlender Name.
- Stimmprofile und Tonausschnitte für die Erkennung verlassen den Rechner nicht.
- Die Erkennung von Meetings darf die App nicht aufdringlich machen (kein Fenster im Vordergrund, kein Hinweis ohne Meeting).
- Abhängigkeit von abgekündigten OpenAI-Modellen.

## Plattformen
Unverändert: Windows 11 x64, WinUI 3 Desktop-App (gepackt als MSIX und unpackaged), Testfenster 1360×860, hell und dunkel. Kein anderes Gerät erhält Design oder Tests.

## Technologie
- Bestehender Stack: .NET 10, WinUI 3, Windows Community Toolkit, CommunityToolkit.Mvvm, NAudio (WASAPI), Microsoft.Data.Sqlite, Microsoft.ML.OnnxRuntime (bereits für Silero VAD), H.NotifyIcon. Aufbau wie in `CLAUDE.md`: Logik in `Core`, Windows-Zugriffe in `Platform` hinter Core-Schnittstellen, Views ohne Logik.
- Transkription: weiter `POST v1/audio/transcriptions` mit `gpt-transcribe` (`OpenAiModels.Transcription`), jetzt je Abschnitt während der Aufnahme. Zusammenfassung unverändert.
- Stimmerkennung: lokales Sprecher-Embedding-Modell über die vorhandene ONNX-Laufzeit; Vergleich der Stimmabdrücke mit gespeicherten Personen, unbekannte Stimmen werden innerhalb des Meetings gruppiert.
- Teilnehmer und aktiver Sprecher: UI Automation gegen das Teams-Meetingfenster (in `Platform`).
- Hinweise: Windows-App-Benachrichtigungen mit Schaltflächen (Windows App SDK).
- Daten: SQLite erweitert um Personen (Name, Stimmabdruck), Teilnehmer je Meeting und Sprecher je Transkriptabschnitt.
- Tests: wie bisher eigenes Profil je Test, OpenAI nur über `OpenAiStub`, Ton über Dateien; Teams-Fenster, Meeting-Erkennung und Benachrichtigungen hinter Core-Schnittstellen mit Test-Doubles.

## Randbedingungen
- `gpt-4o-transcribe-diarize` (OpenAI-Sprechertrennung mit Stimmproben) ist abgekündigt, Abschaltung am 26.02.2027, höchstens 4 bekannte Stimmen je Anfrage; `gpt-live-transcribe` liefert keine Sprecherlabels (OpenAI-Doku, Stand 14.12.2026).
- Die Teams-Oberfläche ist keine stabile Schnittstelle: Teilnehmerliste und Sprecheranzeige können nach Updates fehlen oder nur bei geöffnetem Teilnehmerbereich lesbar sein.
- Meeting-Erkennung setzt voraus, dass die App läuft (Tray und Autostart sind vorhanden).
- `CLAUDE.md` nennt Live-Transkript und Trennung einzelner Sprecher der Gegenseite bisher als „nicht im Umfang“; die Zeile wird mit der Umsetzung angepasst, „automatische Aufnahme“ bleibt ausgeschlossen. Unter „Akzeptierte Risiken“ kommt hinzu: Stimmabdrücke liegen lokal unverschlüsselt.
- Nur WinUI 3 und Windows Community Toolkit, nur Theme-Ressourcen, Texte deutsch in `Resources.resw`.

## Betrachtete Ansätze
- **Live-Transkript**
  - Abschnitte an die bisherige Schnittstelle (gewählt): günstig, robust, nutzt den vorhandenen Client und die vorhandene Sprechpausen-Erkennung.
  - Realtime-Streaming: 1–2 Sekunden Verzögerung, aber dauerhafte Verbindung, teurer, keine Sprecherlabels. Verworfen: Mitlesen braucht keine Untertitel-Geschwindigkeit.
  - Nur im Hintergrund vortranskribieren bzw. weglassen: erfüllt den Wunsch nach Mitlesen nicht.
- **Stimmzuordnung**
  - OpenAI-Diarisierung mit Stimmproben: zuerst gewählt, nach dem Fund der Abkündigung verworfen (Abschaltung in zehn Wochen, 4 Stimmen, Stimmproben gingen bei jeder Anfrage an OpenAI).
  - Lokale Stimmerkennung (gewählt): keine Personengrenze, Profile bleiben lokal, unabhängig von OpenAI; mehr Aufwand, größeres Paket.
  - Nur Trennung mit Namen von Hand bzw. zurückstellen: keine Wiedererkennung, die dem Nutzer am wichtigsten ist.
- **Teilnehmer**
  - Teams-Fenster per UI Automation (gewählt): tatsächlich Anwesende, keine Anmeldung; fragil.
  - Kalender über Microsoft Graph bzw. Kombination: stabil, braucht aber App-Registrierung und evtl. Admin-Freigabe und zeigt Eingeladene. Verworfen.
  - Nur von Hand: bleibt als Rückfall.
- **Meeting-Start**: Benachrichtigung mit Start-Knopf (gewählt) · Fenster nach vorn (stört beim Bildschirmteilen) · automatische Aufnahme (heikel bei vertraulichen Gesprächen, weiter ausgeschlossen).
- **Meeting-Ende**: automatischer Stopp mit Karenzzeit (gewählt) · nur fragen (Leeraufnahme, wenn niemand antwortet) · sofort stoppen (kurzer Teams-Abbruch erzeugt zwei Meetings).
- **Endtranskript**: Live-Transkript ist das Ergebnis (gewählt) · nach dem Stopp neu transkribieren (doppelte Kosten, Wartezeit, Sprecherzuordnungen müssten übertragen werden).

## Entscheidungen
1. **Live-Transkript in Abschnitten.** Während der Aufnahme wird der Ton an Sprechpausen geteilt und jeder Abschnitt sofort transkribiert; der Text erscheint abschnittsweise mit Sprecher in der Aufnahmeansicht. Szenario: Nutzer will nachlesen, was vor einer halben Minute gesagt wurde.
2. **Fehler stören die Aufnahme nicht.** Schlägt ein Abschnitt fehl (Netz, Limit, Serverfehler), läuft die Aufnahme weiter, der Abschnitt wird als ausstehend angezeigt und nachgeholt (bestehende Wiederholungslogik). Ohne Schlüssel oder ohne Netz entsteht das Transkript nach dem Stopp wie bisher.
3. **Live-Transkript ist das gespeicherte Ergebnis.** Nach dem Stopp werden nur offene oder fehlgeschlagene Abschnitte nachgeholt, dann startet die Zusammenfassung. Begründung: keine doppelten Kosten, Sprecherzuordnungen bleiben erhalten; ein ungenaues Wort an Abschnittsgrenzen wird hingenommen.
4. **Teilnehmer aus dem Teams-Fenster.** Die App liest die Teilnehmerliste des laufenden Meetings und speichert sie am Meeting. Bleibt die Liste leer oder unvollständig, ergänzt der Nutzer aus den gespeicherten Personen oder tippt Namen ein; die Aufnahme hängt nie davon ab.
5. **Lokale Stimmerkennung für die Gegenseite.** Je Redeabschnitt der Teams-Spur wird ein Stimmabdruck berechnet und mit gespeicherten Personen verglichen; Treffer zeigen den Namen, unbekannte Stimmen heißen „Sprecher 1“, „Sprecher 2“ … und werden innerhalb des Meetings wiedererkannt. Die Mikrofonspur bleibt „Ich“.
6. **Zuordnen per Klick.** Klick auf einen Sprecher wählt eine Person aus Teilnehmerliste oder gespeicherten Personen oder legt eine neue an. Alle Abschnitte dieser Stimme im Meeting werden umbenannt, der Stimmabdruck wird an der Person gespeichert. Das geht während der Aufnahme und im fertigen Meeting; Fehlzuordnungen werden genauso korrigiert.
7. **Vorschläge aus der Teams-Sprecheranzeige, nie stilles Lernen.** Zeigt Teams einen Sprecher an, während eine unbekannte Stimme zu hören ist, erscheint der Abschnitt als Vorschlag („Anna?“) mit Bestätigen und Ändern. Erst die Bestätigung speichert das Profil. Szenario: zwei Personen an einem Raumgerät oder falsche Hervorhebung in Teams dürfen kein falsches Profil erzeugen.
8. **Stimmprofile lokal und verwaltbar.** Gespeichert wird nur der Stimmabdruck, kein Tonausschnitt, lokal im Profilordner, unverschlüsselt wie die übrigen Daten (akzeptiertes Risiko). Eine Personenliste zeigt alle Personen mit Umbenennen, Zusammenführen und Löschen. Die Stimmerkennung ist in den Einstellungen abschaltbar (Standard: an); abgeschaltet zeigt das Transkript „Ich“ und „Gegenseite“. Der Einwilligungstext wird um die Stimmerkennung ergänzt.
9. **Meeting-Start: Benachrichtigung mit Start-Knopf.** Erkennt die laufende App ein beginnendes Teams-Meeting und läuft keine Aufnahme, zeigt sie eine Windows-Benachrichtigung „Teams-Meeting erkannt – Aufnahme starten?“. Der Klick startet die Aufnahme und öffnet die Aufnahmeansicht mit dem Live-Transkript. Ohne Klick passiert nichts. Die Erkennung ist in den Einstellungen abschaltbar.
10. **Meeting-Ende: automatischer Stopp mit Karenzzeit** (seit 2026-12-16: Stopp sofort, ohne Karenzzeit). Erkennt die App während der Aufnahme das Ende des Meetings, läuft ein Countdown von etwa 30 Sekunden mit Benachrichtigung „Weiter aufnehmen“; ohne Reaktion stoppt die Aufnahme und die Verarbeitung beginnt. Kehrt das Meeting in der Karenzzeit zurück (Wiedereinwahl nach Abbruch), läuft die Aufnahme als ein Meeting weiter. Von Hand gestartete Aufnahmen ohne erkanntes Teams-Meeting werden nicht automatisch gestoppt.
11. **Eine Versionsquelle.** Die Einstellungen zeigen die Assembly-Version, `build-msix.ps1 -Version` setzt bisher nur das Paketmanifest, daher steht dort immer 1.0.0. Künftig setzt das Skript dieselbe Version auch für die Assemblies, sodass Paket und Anzeige übereinstimmen. Die Regel, bei jedem Paket die Patch-Version zu erhöhen, gilt weiter.
12. **Ein Plan, eine Spec.** Die Teile hängen zusammen (Live-Abschnitte tragen Sprecher, Teilnehmer speisen die Zuordnung, die Erkennung startet die Live-Ansicht); die Spec teilt in Aufgaben. Die Versionsanzeige ist unabhängig und kann als erste Aufgabe laufen.

## Glossar
- **Live-Transkript:** Transkript, das während der Aufnahme abschnittsweise entsteht und nach dem Stopp das gespeicherte Transkript ist.
- **Abschnitt:** an einer Sprechpause geschnittenes Tonstück einer Spur, das einzeln transkribiert wird.
- **Stimmabdruck:** Zahlenvektor, den das lokale Modell aus einem Redeabschnitt berechnet.
- **Person:** gespeicherter Gesprächspartner mit Name und Stimmabdruck (Stimmprofil).
- **Sprecher:** Stimme innerhalb eines Meetings; entweder einer Person zugeordnet oder unbekannt („Sprecher 1“).
- **Vorschlag:** aus der Teams-Sprecheranzeige abgeleiteter, noch nicht bestätigter Name („Anna?“).
- **Teilnehmer:** aus dem Teams-Fenster gelesene oder von Hand ergänzte Namen eines Meetings.
- **Karenzzeit:** Countdown zwischen erkanntem Meeting-Ende und automatischem Stopp.

## Dem Umsetzer überlassen
- Wahl des Sprecher-Embedding-Modells (ONNX, Lizenz für den Store geeignet) samt Schwellwerten für Treffer und Gruppierung; als Prüfpunkt mit echten Aufnahmen belegen.
- Signale für Meeting-Start und -Ende (z. B. Teams-Meetingfenster, Audio-Sitzung von Teams) und der Weg, Teilnehmerliste und aktiven Sprecher per UI Automation zu lesen; als unbelegte Annahmen mit Prüfpunkt führen.
- Abschnittslänge (Mindest- und Höchstdauer) und genaue Dauer der Karenzzeit.
- Datenbankschema und Migration für Personen, Teilnehmer und Sprecher je Abschnitt.
