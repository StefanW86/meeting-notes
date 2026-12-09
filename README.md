# MeetingAssist

Windows-11-App (x64): nimmt Mikrofon und Teams-Ton auf, transkribiert über OpenAI und fasst das Gespräch zusammen. Daten bleiben lokal; es wird ein eigener OpenAI-Schlüssel benötigt. Spec: `docs/specs/0001-teams-meeting-transkription.md`.

## Installation

Aus dem Microsoft Store: nach „MeetingAssist“ suchen und installieren. Danach in den Einstellungen den OpenAI-Schlüssel eintragen.

## Entwicklung

Voraussetzung: .NET 10 SDK, Windows 11.

| Zweck | Befehl |
|---|---|
| Wiederherstellen / Starten | `dotnet restore` / `dotnet run --project src/MeetingAssist.App` |
| Alle Tests | `dotnet test --project tests/MeetingAssist.Tests --no-progress` |
| Lint / Typecheck | `dotnet format --verify-no-changes` / `dotnet build -warnaserror` |
| Alles prüfen | `powershell -File scripts/check.ps1` (`-SkipE2E` ohne Oberflächentests) |
| Store-Paket bauen | `powershell -File scripts/build-msix.ps1 -Version 1.0.0` (Ergebnis in `artifacts/`; `-SelfSigned` für ein testsigniertes `.msix`) |

## Veröffentlichung

Ein Git-Tag `vX.Y.Z` löst `.github/workflows/release.yml` aus: Prüfung, MSIX-Build mit der Version `X.Y.Z.0`, Veröffentlichung im Store.

```
git tag v1.0.0
git push origin v1.0.0
```

Benötigt werden die Secrets `STORE_TENANT_ID`, `STORE_CLIENT_ID`, `STORE_CLIENT_SECRET`, `STORE_SELLER_ID` und die Repository-Variablen `STORE_PRODUCT_ID`, `STORE_IDENTITY_NAME`, `STORE_PUBLISHER`, `STORE_PUBLISHER_DISPLAY_NAME`. Fehlen die Zugangsdaten, endet der Lauf vor der Veröffentlichung mit einer Meldung. Die erste Einreichung im Partner Center erfolgt von Hand; Texte dafür stehen in `docs/store/eintrag-de.md`.

## Datenschutz

Siehe `docs/datenschutz.md`.
