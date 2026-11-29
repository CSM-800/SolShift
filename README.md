# SolShift

SolShift ist eine deutschsprachige Windows-11-Tray-App. Sie stellt das System- und App-Design bei Sonnenaufgang auf **Hell** und bei Sonnenuntergang auf **Dunkel**. Die Sonnenzeiten werden offline berechnet.

## Download und Start

Unter [Actions → SolShift Windows Release](https://github.com/CSM-800/SolShift/actions/workflows/windows-release.yml) einen erfolgreichen Lauf öffnen und unten im Abschnitt **Artifacts** eines der ZIPs herunterladen. GitHub verlangt für den Download eine Anmeldung. Wer Schreibzugriff hat, kann über **Run workflow** einen neuen Lauf auf dem Standardbranch starten. Die Zusammenfassung des Laufs zeigt die Größen in Bytes.

| ZIP | Laufzeit |
| --- | --- |
| `SolShift-net481-win-x64.zip` | .NET Framework 4.8.1 aus Windows |
| `SolShift-net10-win-x64-self-contained.zip` | .NET 10 inklusive Desktop-Laufzeit im Programmordner |

Das gewählte ZIP vollständig entpacken und `SolShift.exe` aus dem entpackten Ordner starten. Beide Varianten sind für Windows 11 x64 ab 22H2 vorgesehen und benötigen weder Setup noch Administratorrechte. Beide nutzen dasselbe Profil und erlauben zusammen eine Instanz pro Benutzer.

## Bedienung

- Beim ersten Start Breiten- und Längengrad speichern. Dezimalkomma und Dezimalpunkt sind möglich. Bis zum Speichern bleibt das Design unverändert.
- Ein Rechtsklick auf das Tray-Symbol zeigt das gesetzte Design und den nächsten Sonnenauf- oder Sonnenuntergang in der lokalen Windows-Zeit. **Jetzt hell** oder **Jetzt dunkel** gilt bis zum angezeigten Ablauf. **Automatisch** beendet die Übersteuerung sofort.
- Die Einstellungen lassen sich auch durch Doppelklick auf das Symbol öffnen. **Mit Windows starten** ist standardmäßig aus. Der Autostart verwendet den Pfad der EXE, in der die Option gespeichert wurde.
- Das Schließen der Einstellungen lässt SolShift im Tray weiterlaufen. **Beenden** schließt die App.

Die Einstellungen liegen unter `%LOCALAPPDATA%\SolShift\Einstellungen.xml`. Apps mit eigener Design-Einstellung können ihr eigenes Design verwenden.

## Berechnung und Build

Die Berechnung verwendet die Zeitgleichung und Sonnendeklination der NOAA sowie den Standardzenit von 90,833°. SolShift sucht die tatsächlichen Übertritte des berechneten Horizonts, verarbeitet die Zeitpunkte in UTC und verwendet die Windows-Zeitzone für Kalendertag und Anzeige. An Tagen ohne Sonnenereignis zeigt das Menü das fehlende Ereignis und den nächsten berechneten Wechsel. [NOAA General Solar Position Calculations](https://gml.noaa.gov/grad/solcalc/solareqns.PDF)

Der manuelle Workflow baut beide x64-Varianten auf einem GitHub-gehosteten Windows-Server-2025-Runner. Für einen lokalen Entwicklungsbuild auf einem separaten Windows-Entwicklungsrechner mit .NET 10 SDK und .NET Framework 4.8.1 kann dasselbe Skript verwendet werden.

```powershell
./scripts/Build-Release.ps1
```

Das Skript prüft zunächst die gemeinsame Logik und schreibt danach beide ZIPs unter `artifacts/`. Die [Abnahmedokumentation](ABNAHME.md) führt die Prüfungen und ihren Status auf.
