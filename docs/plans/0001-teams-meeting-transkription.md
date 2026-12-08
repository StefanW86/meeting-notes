# 0001 – Teams-Meetings lokal aufnehmen, transkribieren und zusammenfassen

- **Status:** Accepted
- **Date:** 2026-12-08
- **Design:** https://claude.ai/artifact/AVV6VkA97sZF6hiRffMWTm#page-p0001 (freigegeben 2026-12-08)

## Intent

Die in Teams eingebaute Transkription steht nicht in jedem Meeting zur Verfügung. MeetingAssist ist eine Windows-Desktop-App, die den Ton eines Teams-Meetings direkt am eigenen Rechner mitschneidet (eigenes Mikrofon und Ton der Gegenseite), nach dem Meeting ein Transkript erstellt, das „Ich“ und „Andere“ unterscheidet, und daraus eine strukturierte Zusammenfassung erzeugt. Zunächst nutzt der Autor die App allein; sie wird aber öffentlich über den Microsoft Store angeboten, sodass auch andere sie mit ihrem eigenen OpenAI-Schlüssel nutzen können.

## User stories

1. Als Meeting-Teilnehmer möchte ich eine Aufnahme per Tray-Menü, globalem Tastenkürzel oder Knopf im Fenster starten und stoppen, damit ich ohne Umstellung in Teams mitschneiden kann.
2. Als Meeting-Teilnehmer möchte ich beim Aufnahmestart einen vorformulierten Einwilligungshinweis kopieren können, damit ich die anderen Teilnehmer im Teams-Chat schnell informieren kann.
3. Als Meeting-Teilnehmer möchte ich jederzeit deutlich sehen, ob gerade aufgenommen wird, damit ich nichts versehentlich aufnehme oder vergesse zu stoppen.
4. Als Nutzer möchte ich nach dem Stopp automatisch ein Transkript mit Zeitstempeln erhalten, in dem „Ich“ und „Andere“ getrennt sind, damit ich nachvollziehen kann, was ich und was die Gegenseite gesagt hat.
5. (Entfallen am 2026-12-08: einzelne Sprecher der Gegenseite werden nicht getrennt und nicht benannt, siehe Entscheidung 6.)
6. Als Nutzer möchte ich nach dem Meeting automatisch eine Zusammenfassung mit Kurzfassung, Themen, Entscheidungen, Aufgaben und offenen Punkten erhalten, damit ich kein Protokoll von Hand schreiben muss.
7. Als Nutzer möchte ich den Zusammenfassungs-Prompt anpassen und eine Zusammenfassung neu erzeugen, damit Stil und Inhalt zu meinen Bedürfnissen passen.
8. Als Nutzer möchte ich Transkript und Zusammenfassung korrigieren, damit falsch erkannte Namen und Fachbegriffe stimmen.
9. Als Nutzer möchte ich per Klick auf einen Transkript-Abschnitt die zugehörige Stelle im Audio hören, damit ich unklare Stellen prüfen kann.
10. Als Nutzer möchte ich über alle Meetings im Volltext suchen, damit ich Besprochenes wiederfinde.
11. Als Nutzer möchte ich Zusammenfassung oder Transkript in die Zwischenablage kopieren und als Markdown-Datei exportieren, damit ich sie in Mail, Chat oder Notizen weiterverwenden kann.
12. Als Nutzer möchte ich, dass eine fehlgeschlagene Verarbeitung automatisch wiederholt wird und ich sie zusätzlich von Hand anstoßen kann, damit keine Aufnahme verloren geht.
13. Als Nutzer möchte ich, dass Audioaufnahmen nach einer einstellbaren Frist automatisch gelöscht werden, damit sich keine sensiblen Aufnahmen ansammeln.
14. Als neuer Nutzer möchte ich meinen eigenen OpenAI-Schlüssel hinterlegen, damit die App auf mein Konto abrechnet.

## Goals

- Aufnahme ohne Treiberinstallation und ohne Änderung der Audiogeräte in Teams.
- Zwei getrennte Spuren: Mikrofon („Ich“) und Teams-Ton („die anderen“).
- Transkript und Zusammenfassung liegen wenige Minuten nach dem Stopp vor.
- Keine Aufnahme geht durch Netz- oder API-Fehler verloren.
- Logik vollständig von der Darstellung getrennt und ohne Oberfläche testbar.

## Non-goals

- Live-Transkript während des Meetings.
- Automatische Erkennung von Meeting-Beginn oder -Ende, automatische Aufnahme, Erinnerungen.
- Trennung der einzelnen Sprecher der Gegenseite, deren Umbenennung sowie echte Namen aus Teams (UI-Automation) oder dem Outlook-Kalender; als spätere Ausbaustufe denkbar.
- Andere Meeting-Tools (Zoom, Webex, Browser) oder Aufnahme des gesamten Ausgabegeräts.
- Lokale Transkription (Whisper auf dem eigenen Rechner).
- Eigene virtuelle Audiogeräte oder Fremdtreiber wie VB-Cable.
- Export als Word oder PDF, mehrere Zusammenfassungs-Vorlagen, hinterlegbare Fachbegriffslisten.
- Englische Oberfläche, ARM64, Windows 10.
- Gemeinsame Nutzung von Meetings zwischen Nutzern, Cloud-Synchronisation, Benutzerkonten.

## Anti-goals

- Die App darf nie ohne ausdrückliche Handlung des Nutzers aufnehmen.
- Sie darf den Meeting-Ton nicht beeinflussen oder unterbrechen; ein Fehler der App lässt das Meeting unberührt.
- Meeting-Daten verlassen den Rechner ausschließlich in Richtung OpenAI-API und nur zur Transkription und Zusammenfassung; kein eigener Server, keine Telemetrie mit Inhalten.
- Kein heimliches Aufnehmen fördern: der Aufnahmezustand ist immer sichtbar, der Einwilligungshinweis wird aktiv angeboten.

## Platforms

- Windows 11, x64, native Desktop-App. Nur dafür wird entworfen, gebaut und getestet.
- Verteilung als MSIX über den Microsoft Store, öffentlich gelistet. Der Store verlangt eine Datenschutzerklärung.
- Oberfläche nur auf Deutsch; alle Texte liegen in Ressourcendateien, damit weitere Sprachen später ergänzt werden können.

## Technology

- **Sprache und Laufzeit:** C# auf der aktuellen stabilen .NET-Version, sofern das Windows App SDK sie unterstützt, sonst .NET 10 (LTS).
- **Frontend:** WinUI 3 (Windows App SDK). Bedienelemente ausschließlich aus dem WinUI-Standard und dem Windows Community Toolkit; keine selbst gebauten Controls, wo es dort ein passendes gibt. MVVM; ViewModels und gesamte Logik liegen in UI-freien Projekten.
- **Backend:** keines. Alle Daten liegen lokal im Benutzerprofil.
- **Audio:** WASAPI. Mikrofon-Aufnahme vom Windows-Standard-Kommunikationsgerät (in den Einstellungen änderbar) und Prozess-Loopback ausschließlich für den Teams-Prozess.
- **API:** OpenAI-API direkt aus der App mit dem Schlüssel des Nutzers.
  - Transkription beider Spuren als reiner Text; die Zeitstempel entstehen in der App durch Zerlegen der Aufnahme an Sprechpausen.
  - Zusammenfassung über ein Sprachmodell mit anpassbarem Prompt.
- **Geheimnisse:** Der OpenAI-Schlüssel liegt in der Windows-Anmeldeinformationsverwaltung, nie in Klartextdateien.

## Constraints

- § 201 StGB: Aufnehmen ohne Wissen der Teilnehmer ist strafbar. Die Einwilligung holt der Nutzer selbst ein; die App unterstützt mit dem Hinweistext.
- Firmen-Audio wird an OpenAI übertragen; das ist bewusst akzeptiert.
- Die OpenAI-API begrenzt die Dateigröße je Anfrage; lange Meetings müssen in Abschnitten verarbeitet werden.
- Store-Richtlinien: Datenschutzerklärung, Store-Eintrag mit Beschreibung und Screenshots, Prüfung jeder Version.
- Es läuft immer nur eine Aufnahme gleichzeitig.

## Approaches considered

**Audio-Abgriff**
- *WASAPI-Loopback ohne Treiber (gewählt):* keine Installation, keine Umstellung in Teams, zwei Spuren trennen „Ich“ und „die anderen“ von selbst, Meeting-Ton bleibt von der App unabhängig.
- *Virtuelle Geräte über Fremdtreiber (verworfen):* braucht Adminrechte, Umstellung in Teams, und ein App-Fehler kann den Meeting-Ton unterbrechen.
- *Eigener virtueller Treiber (verworfen):* Kernel-Treiberentwicklung und kostenpflichtige Signatur, unverhältnismäßiger Aufwand. Das war die ursprüngliche Idee des Nutzers; sie wurde zugunsten des Loopbacks aufgegeben.

**Transkription**
- *OpenAI-API (gewählt):* beste Qualität, keine Hardware-Anforderungen, ein Anbieter für Transkription und Zusammenfassung, vorhandenes Budget.
- *Lokal mit Whisper (verworfen):* Audio bliebe lokal, braucht aber eine gute GPU oder viel Zeit.
- *Beides umschaltbar (verworfen):* doppelter Bau- und Testaufwand.

**Zeitpunkt**
- *Nach dem Meeting (gewählt):* einfacher, robuster, bessere Erkennung.
- *Live (verworfen):* Streaming, Abbruchbehandlung, mehr Aufwand, schlechtere Erkennung.

**Sprechererkennung**
- *Nur „Ich“ und „Andere“ (gewählt, geändert am 2026-12-08):* OpenAI schaltet am 26.02.2027 alle Modelle mit Sprechertrennung und Zeitstempeln ab, der Nachfolger `gpt-transcribe` liefert nur Text. Die zwei Spuren trennen „Ich“ und „Andere“ sicher; Zeitstempel erzeugt die App selbst.
- *Anonyme Sprecher per OpenAI-Diarisierung plus Umbenennen (ursprünglich gewählt, verworfen):* nur noch bis 26.02.2027 verfügbar.
- *Lokale Sprechertrennung per Stimm-Modell (verworfen):* ein Anbieter bliebe, aber Qualität unbelegt und mehr Aufwand.
- *Anderer Cloud-Anbieter mit Sprechertrennung (verworfen):* zweiter Anbieter und zweiter Schlüssel für jeden Nutzer.
- *Namen aus Teams per UI-Automation (zurückgestellt):* fragil bei Teams-Updates und minimiertem Fenster.

**UI-Framework**
- *WinUI 3 (gewählt):* natives Windows-11-Aussehen, aktuelles Microsoft-Framework, Wunsch des Nutzers.
- *WPF (verworfen):* ausgereifter, aber technisch älter.
- *Avalonia (verworfen):* plattformübergreifender Vorteil greift nicht, da der Audio-Abgriff Windows-spezifisch ist.

**Verteilung**
- *MSIX über den Microsoft Store, öffentlich (gewählt):* Signatur durch Microsoft, Installation und Updates ohne Adminrechte und ohne Warnung. Empfohlen war zunächst ein portables ZIP über GitHub Releases bzw. ein selbst erstelltes Zertifikat und ein nicht gelisteter Store-Eintrag; der Nutzer hat sich für MSIX, Store und öffentliche Listung entschieden.
- *Portables ZIP (verworfen):* SmartScreen-Warnung ohne Zertifikat.
- *Selbst erstelltes oder gekauftes Zertifikat (verworfen):* Adminrechte je Rechner bzw. laufende Kosten.

## Decisions

1. **Aufnahme:** Zwei Spuren per WASAPI, Mikrofon und Prozess-Loopback nur für Teams. Läuft Teams beim Start der Aufnahme nicht, erscheint eine Fehlermeldung und es wird nicht aufgenommen. *Grund:* Systemklänge, Musik und andere Programme sollen nicht im Transkript landen.
2. **Start und Stopp nur manuell** über Tray-Menü, globales Tastenkürzel oder Fenster. Keine Meeting-Erkennung, keine Erinnerung. *Grund:* volle Kontrolle; vergessene Aufnahmen nimmt der Nutzer in Kauf.
3. **Präsenz:** Die App läuft beim Schließen des Fensters im Infobereich weiter und kann mit Windows starten. Das Tray-Symbol zeigt den Aufnahmezustand deutlich.
4. **Einwilligung:** Beim Aufnahmestart wird ein anpassbarer Hinweistext zum Kopieren angeboten; die Aufnahme startet sofort und hängt nicht von einer Bestätigung ab.
5. **Titel:** Vorschlag aus dem Titel des Teams-Meetingfensters, sonst „Meeting vom <Datum, Uhrzeit>“; jederzeit umbenennbar. Kein Zugriff auf Postfach oder Kalender.
6. **Verarbeitung nach dem Stopp:** Die App zerlegt beide Spuren an Sprechpausen in Abschnitte mit Zeitstempel und lässt den Text über OpenAI transkribieren. Abschnitte der Mikrofonspur heißen „Ich“, Abschnitte der Teams-Spur „Andere“; beide werden zeitlich zu einem Transkript zusammengeführt. Mehrere gestoppte Meetings werden nacheinander verarbeitet.
7. (Entfallen am 2026-12-08: Sprecher umbenennen.)
8. **Zusammenfassung:** feste Struktur (Kurzfassung, besprochene Themen, Entscheidungen, Aufgaben mit Verantwortlichen, offene Punkte) in der Sprache des Meetings. Der Prompt ist in den Einstellungen änderbar; die Zusammenfassung lässt sich neu erzeugen und nutzt dann das korrigierte Transkript.
9. **Fehlerfall:** Szenario „Stopp nach 90 Minuten, OpenAI nicht erreichbar oder Abbruch mittendrin“: Die Aufnahme ist gespeichert, das Meeting steht als „Verarbeitung fehlgeschlagen“ in der Liste, die App wiederholt im Hintergrund einige Male und setzt bei bereits fertigen Abschnitten fort; danach bleibt „Erneut versuchen“.
10. **Audio-Aufbewahrung:** komprimiert lokal, automatische Löschung nach einstellbarer Frist (Standard 30 Tage). Die Frist beginnt erst nach erfolgreicher Verarbeitung. Transkript und Zusammenfassung bleiben, bis der Nutzer das Meeting löscht.
11. **Arbeiten mit Meetings:** Meeting-Liste, Volltextsuche über Titel, Transkripte und Zusammenfassungen mit Sprung zur Fundstelle, Nachhören per Klick auf einen Abschnitt (solange Audio vorhanden), Korrigieren von Transkript und Zusammenfassung.
12. **Ausgabe:** Kopieren in die Zwischenablage (formatiert) und Export als Markdown-Datei an einen wählbaren Ort.
13. **Mikrofon:** Windows-Standard-Kommunikationsgerät, in den Einstellungen änderbar.
14. **OpenAI-Schlüssel:** Jeder Nutzer trägt seinen eigenen ein; ohne Schlüssel ist Aufnehmen möglich, die Verarbeitung aber nicht, und die App weist darauf hin.
15. **Verteilung:** MSIX über den Microsoft Store, öffentlich gelistet, Oberfläche nur Deutsch.

## Glossary

- **Meeting:** eine Aufnahme samt Titel, Zeitpunkt, Transkript, Zusammenfassung und (befristet) Audio.
- **Aufnahme:** der laufende oder gespeicherte Mitschnitt mit zwei Spuren.
- **Spur:** eine der beiden Tonquellen, Mikrofon („Ich“) oder Teams-Ton („die anderen“).
- **Gegenseite:** alle Teilnehmer außer dem Nutzer, zu hören auf der Teams-Spur.
- **Sprecherkennung:** „Ich“ (Mikrofonspur) oder „Andere“ (Teams-Spur); weitere Sprecher gibt es nicht.
- **Abschnitt:** ein zusammenhängender Redebeitrag einer Spur zwischen zwei Sprechpausen, mit Zeitstempel.
- **Verarbeitung:** Transkription und Zusammenfassung nach dem Stopp.
- **Einwilligungshinweis:** anpassbarer Text, mit dem der Nutzer die Teilnehmer über die Aufnahme informiert.
- **Löschfrist:** Zeitraum nach erfolgreicher Verarbeitung, nach dem das Audio automatisch gelöscht wird.

## Left to the builder

- Konkrete OpenAI-Modelle für Transkription und Zusammenfassung, das Verfahren zum Erkennen von Sprechpausen sowie Abschnittsgröße und Anzahl der automatischen Wiederholungen.
- Speicherformat der lokalen Daten (z. B. SQLite mit Volltextindex) und Audio-Codec.
- Wahl der Audio-Bibliothek für WASAPI und Prozess-Loopback.
- Standard-Tastenkürzel und Wortlaut des Standard-Einwilligungshinweises und des Standard-Prompts.
