# Store-Eintrag Meeting Notes (Deutsch)

Zum Einfügen ins Partner Center. Datenschutz-URL: Adresse der veröffentlichten `docs/datenschutz.md`.

## Kurzbeschreibung

Nimmt Teams-Besprechungen auf, transkribiert sie und fasst sie zusammen.

## Beschreibung

Meeting Notes nimmt Ihr Mikrofon und den Ton von Microsoft Teams auf, lässt die Aufnahme über OpenAI in Text umsetzen und erstellt eine Zusammenfassung. Alles bleibt lokal auf Ihrem Rechner; die App hat keinen eigenen Server und keine Telemetrie. Zur Transkription und Zusammenfassung sendet sie Audio-Abschnitte (schon während der Aufnahme) und Transkript mit Ihrem eigenen OpenAI-Schlüssel an OpenAI.

Holen Sie vor jeder Aufnahme die Einwilligung aller Gesprächsteilnehmer ein.

## Funktionen

- Aufnahme von Mikrofon und Teams-Ton, per Tastenkürzel oder Infobereich-Symbol steuerbar
- Live-Transkript: Abschnitte erscheinen schon während der Aufnahme
- Transkript mit getrennten Beiträgen von „Ich“ und den Gesprächspartnern
- Sprechererkennung mit gespeicherten Personen: Stimmabdrücke bleiben lokal, die Zuordnung bestätigen Sie selbst, Personen lassen sich löschen
- Meeting-Erkennung: Hinweis zum Aufnahmestart und automatischer Stopp, abschaltbar
- Zusammenfassung des Gesprächs, Transkript bearbeitbar
- Suche über alle Meetings, Wiedergabe ab einem Abschnitt
- Einstellbare Löschfrist für das Audio (7, 14, 30 oder 90 Tage)
- Start mit Windows, läuft im Infobereich

## Schlagworte

Besprechung, Meeting, Teams, Transkription, Zusammenfassung, Protokoll, Aufnahme, Diktat

## Hinweise für die Store-Prüfer

- Die App benötigt einen eigenen OpenAI-API-Schlüssel (Einstellungen). Ohne Schlüssel lässt sich aufnehmen, aber nicht transkribieren; die Aufnahmen werden nach Eingabe des Schlüssels verarbeitet.
- Für Aufnahmen des Gesprächspartners muss Microsoft Teams installiert sein und ein Meeting laufen. Das Mikrofon lässt sich ohne Teams testen.
- Berechtigungen: `runFullTrust` (Desktop-App mit Zugriff auf den Teams-Prozesston), `internetClient` (Verbindung zu OpenAI), Mikrofon.
- Der Autostart ist anfangs ausgeschaltet und wird in den Einstellungen der App aktiviert.
