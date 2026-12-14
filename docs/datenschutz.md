# Datenschutzerklärung Meeting Notes

Meeting Notes nimmt Ihr Mikrofon und den Ton von Microsoft Teams auf, lässt ihn von OpenAI transkribieren und fasst ihn zusammen. Die App hat keinen Server des Herausgebers; es gibt keine Telemetrie und keine Nutzungsstatistik.

## Welche Daten verarbeitet werden

| Datenart | Inhalt |
|---|---|
| Audio | Aufnahme von Mikrofon und Teams-Ton während einer Aufnahme |
| Transkript | Text der Aufnahme, in Abschnitten je Sprecher („Ich“, Sprecher der Gegenseite als „Sprecher n“ bzw. mit dem zugeordneten Personennamen) |
| Zusammenfassung | von OpenAI aus dem Transkript erstellte Zusammenfassung |
| Einstellungen | Löschfrist, Tastenkürzel, Autostart und weitere Optionen der App |
| Stimmabdrücke | Biometrische Merkmale der Stimmen Ihrer Gesprächspartner, lokal berechnet; je Sprecher eines Meetings mit dem Meeting gespeichert, je zugeordneter Person dauerhaft |
| Teilnehmernamen | Namen der Teilnehmer und der Sprecheranzeige aus dem Teams-Fenster |
| OpenAI-Schlüssel | Ihr eigener API-Schlüssel für OpenAI |

## Wo die Daten liegen

- Audio, Transkript, Zusammenfassung und Einstellungen liegen nur lokal auf Ihrem Rechner, im Datenordner der App (bei der Store-Version im lokalen App-Ordner des Pakets). Sie sind nicht verschlüsselt und für Programme Ihres Windows-Benutzers lesbar.
- Stimmabdrücke werden lokal berechnet und nur in der lokalen Datenbank gespeichert, nie übertragen. Der Stimmabdruck jedes Sprechers eines Meetings wird, auch ohne Zuordnung, mit dem Meeting gespeichert und beim Löschen des Meetings entfernt. Ordnen Sie einen Sprecher in der App einer Person zu, bleibt sein Stimmabdruck an der Person gespeichert, auch wenn Sie das Meeting löschen, bis Sie die Zuordnung aufheben oder die Person löschen. Sie sind nicht verschlüsselt. Über die Personenliste löschen Sie einzelne Personen samt Stimmabdruck; die Stimmerkennung lässt sich in den Einstellungen abschalten.
- Die Namen der Teilnehmer und der Sprecheranzeige liest die App lokal aus dem Teams-Fenster, und zwar nur während einer Aufnahme und wenn „Teams-Meetings erkennen“ eingeschaltet ist; auch diese Funktion lässt sich abschalten. Ein Teams-Meeting erkennt die App lokal daran, dass ein Prozess von Teams eine aktive Audio-Sitzung auf einem Aufnahmegerät hat; nichts davon verlässt Ihren Rechner.
- Der OpenAI-Schlüssel liegt in der Windows-Anmeldeinformationsverwaltung (Tresor). Auch er ist für Programme desselben Benutzers lesbar.

## Was übertragen wird

- Zur Transkription sendet die App Audio-Abschnitte an OpenAI, und zwar schon während der Aufnahme, nicht erst an deren Ende; zur Zusammenfassung das Transkript. Die Übertragung erfolgt mit Ihrem OpenAI-Schlüssel und unterliegt den Bedingungen und der Datenschutzerklärung von OpenAI.
- Laut OpenAI werden Daten, die über die API gesendet werden, nicht zum Training der Modelle genutzt. Texteingaben der Zusammenfassung werden laut OpenAI bis zu 30 Tage zur Missbrauchserkennung gespeichert.
- An andere Empfänger, insbesondere den Herausgeber der App, wird nichts übertragen. Es gibt keine Telemetrie.

## Löschfristen

- Das Audio wird nach der eingestellten Löschfrist (7, 14, 30 oder 90 Tage) ab erfolgreicher Verarbeitung gelöscht. Transkript und Zusammenfassung bleiben, bis Sie das Meeting löschen.
- Ein Meeting löschen Sie in der App; dabei werden seine Daten und sein Audio endgültig entfernt.
- Beim Deinstallieren der App werden die Daten im Paketordner entfernt. Den OpenAI-Schlüssel können Sie in der Windows-Anmeldeinformationsverwaltung löschen.
- Bei OpenAI gespeicherte Daten richten sich nach deren Fristen (siehe oben).

## Einwilligung der Gesprächsteilnehmer

Wer das nichtöffentlich gesprochene Wort ohne Einwilligung aufnimmt, kann sich nach § 201 StGB strafbar machen. Holen Sie vor jeder Aufnahme die Einwilligung aller Gesprächsteilnehmer ein. Dafür sind Sie als Nutzer verantwortlich. Das gilt auch für die Erkennung der Stimmen, die Stimmabdrücke erzeugt.

## Kontakt

<Kontakt>
