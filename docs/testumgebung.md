# Testumgebung

## Bekannte Fehlschläge

| Test | Gerät | seit | Ursache |
|---|---|---|---|
| `RecordingTests.NarrowWindowStacksTheCardsAndTheTranscriptInOneScrollingPage` | Fenster 1360×860 | 2026-12-15 (auch auf `main` 0226b28) | offen: `LiveTranscriptEmpty` liegt nicht im Fenster |
| `SpeakerTests.ClickOnTheSpeakerAssignsAPersonToAllTheirSectionsAndUnassignsAgain` | Fenster 1360×860 | 2026-12-15 (auch auf `main` 0226b28) | offen: Abschnitte zeigen nach dem Aufheben nicht „Sprecher 1“ |
