# SolShift

SolShift ist eine deutschsprachige Windows-11-Tray-App. Sie stellt das System- und App-Design bei Sonnenaufgang auf **Hell** und bei Sonnenuntergang auf **Dunkel**. Die Sonnenzeiten werden offline berechnet.

## Download und Start

Das ZIP aus den [GitHub Releases](https://github.com/CSM-800/SolShift/releases) vollständig entpacken und `SolShift.exe` aus dem entpackten Ordner starten. SolShift setzt Windows 11 x64 und .NET Framework 4.8.1 voraus, das Windows 11 seit 22H2 mitbringt. Die App läuft ohne Setup oder Administratorrechte. Pro Benutzer ist eine Instanz aktiv.

Die vorhandene Windows-Laufzeit hält das ZIP bei rund 15 KB. Der .NET-10-Vergleichsbuild kam mit gebündelter Desktop-Laufzeit auf rund 51,5 MB. Im Praxistest benötigte die Framework-Variante außerdem weniger Arbeitsspeicher und bot dieselben Funktionen.

## Bedienung

- Beim ersten Start Breiten- und Längengrad speichern. Dezimalkomma und Dezimalpunkt sind möglich. Bis zum Speichern bleibt das Design unverändert.
- Ein Rechtsklick auf das Tray-Symbol zeigt das eingestellte Design und den nächsten Sonnenauf- oder Sonnenuntergang in der lokalen Windows-Zeit. Mit **Light Mode** oder **Dark Mode** kannst du das Design vorübergehend manuell einstellen. Deine Auswahl gilt auch nach einem Neustart der App bis zum angezeigten Zeitpunkt. Mit **Automatisch** übernimmt SolShift sofort wieder die Designwahl.
- Die Einstellungen lassen sich auch durch Doppelklick auf das Symbol öffnen. **Mit Windows starten** ist standardmäßig aus. Der Autostart verwendet den Pfad der EXE, in der die Option gespeichert wurde.
- Das Schließen der Einstellungen lässt SolShift im Tray weiterlaufen. **Beenden** schließt die App.

Die Einstellungen liegen unter `%LOCALAPPDATA%\SolShift\Einstellungen.xml`. SolShift verschlüsselt die Koordinaten mit Windows DPAPI für das aktuelle Benutzerkonto. Beim ersten Start mit Version 1.1 werden bestehende Klartext-Koordinaten automatisch verschlüsselt gespeichert. Bei einem Wechsel des Windows-Kontos oder Rechners kann eine erneute Eingabe nötig sein. Die App liest höchstens 16.384 XML-Zeichen und lehnt DTDs ab. Apps mit eigener Design-Einstellung können ihr eigenes Design verwenden.

## Berechnung und Build

Die Berechnung verwendet die Zeitgleichung und Sonnendeklination der NOAA sowie den Standardzenit von 90,833°. SolShift sucht die tatsächlichen Übertritte des berechneten Horizonts, verarbeitet die Zeitpunkte in UTC und verwendet die Windows-Zeitzone für Kalendertag und Anzeige. An Tagen ohne Sonnenereignis zeigt das Menü das fehlende Ereignis und den nächsten berechneten Wechsel. [NOAA General Solar Position Calculations](https://gml.noaa.gov/grad/solcalc/solareqns.PDF)

Der [Release-Workflow](https://github.com/CSM-800/SolShift/actions/workflows/windows-release.yml) prüft und baut SolShift mit MSBuild auf einem GitHub-gehosteten Windows-Runner. Ein manueller Lauf stellt das ZIP unter **Artifacts** bereit. Ein Git-Tag passend zur Projektversion, etwa `v1.0`, veröffentlicht das geprüfte ZIP als GitHub Release.

Auf einem Windows-Entwicklungsrechner mit aktuellen Visual Studio Build Tools, dem .NET-Desktop-Build-Workload, dem .NET Framework 4.8.1 Targeting Pack und einer Entwickler-PowerShell führt dasselbe Skript die Prüfungen und den Build aus.

```powershell
./scripts/Build-Release.ps1
```

Das Skript schreibt `artifacts/SolShift-<Version>-net481-win-x64.zip`. Der [Changelog](CHANGELOG.md) beschreibt Änderungen pro Release.
