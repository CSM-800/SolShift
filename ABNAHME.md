# Abnahmeprotokoll der Vergleichsbuilds

Stand 29. November 2026. Auf dem lokalen Windows-11-Rechner (26H2, Build 26300.9974, x64-Zielarchitektur) wurde kein SDK installiert und kein Build ausgeführt. Die Tabellen unterscheiden die Prüfung im GitHub-Lauf und die praktische Abnahme auf Windows 11.

Dieses Protokoll dokumentiert den Vergleich vor Version 1.0. Die endgültige Ausgabe und ihre Änderungen stehen in den [GitHub Releases](https://github.com/CSM-800/SolShift/releases) und im [Changelog](CHANGELOG.md).

## Build und automatisierte Prüfungen

Der [GitHub-Lauf 46273161418](https://github.com/CSM-800/SolShift/actions/runs/46273161418) hat beide Release-Builds für Commit `b3b2822` erstellt. Beide Downloads wurden geöffnet. `SolShift.exe` liegt jeweils im Wurzelverzeichnis. Die Größen stimmen mit der Laufzusammenfassung überein. Die .NET-10-Paketprüfung bestätigte unter anderem die mitgelieferte Windows-Desktop-Laufzeit und `coreclr.dll`. Der GitHub-Runner verwendet Windows Server 2025. [Runner-Image](https://github.com/actions/runner-images/blob/main/images/windows/Windows2025-Readme.md)

| Download | ZIP (Bytes) | Entpackt (Bytes) | Dateien |
| --- | ---: | ---: | ---: |
| [.NET Framework 4.8.1 x64](https://github.com/CSM-800/SolShift/actions/runs/46273161418/artifacts/15315285582) | 15.103 | 37.040 | 2 |
| [.NET 10 Self-contained x64](https://github.com/CSM-800/SolShift/actions/runs/46273161418/artifacts/15315240725) | 51.502.785 | 123.019.287 | 270 |

Die Logiktests bestanden für beide Zielframeworks. Geprüft wurden Koordinaten mit Komma und Punkt, Grenzwerte, UTC-Datumsgrenzen, Sommerzeit, Polartag und Polarnacht sowie die Fälligkeit nach einem verpassten Sonnenuntergang. Die Profil-Datei las die manuelle Übersteuerung mit unverändertem Ablaufzeitpunkt wieder ein. Die Berechnung lieferte nach dem Ablauf den automatisch fälligen Modus.

| Berlin, lokale Zeit | Aufgang Referenz | Aufgang berechnet | Untergang Referenz | Untergang berechnet |
| --- | ---: | ---: | ---: | ---: |
| 21.06.2026 (UTC+02:00) | 04:43 | 04:42:30 | 21:33 | 21:32:56 |
| 21.12.2026 (UTC+01:00) | 08:14 | 08:14:31 | 15:54 | 15:53:49 |

Die Abweichungen lagen unter einer Minute. [Referenz Juni](https://www.timeanddate.com/sun/germany/berlin?month=6&year=2026) · [Referenz Dezember](https://www.timeanddate.com/sun/germany/berlin?month=12&year=2026)

## Windows-11-Desktop

| Prüfung | Ergebnis unter Windows 11 |
| --- | --- |
| Entpacken und direkter Start | Bestanden für beide GitHub-ZIPs. Beide EXEs zeigten das Erststartfenster. In den üblichen x64-Installationspfaden war keine separate .NET 10 Desktop Runtime vorhanden. |
| Erststart | Für beide Varianten blieben beide Design-DWORDs beim Öffnen und Schließen des leeren Erststartfensters unverändert. Es entstand keine Einstellungsdatei. In .NET 10 wurden gültige Testkoordinaten über das Einstellungsfenster gespeichert. |
| Designwechsel | Nach dem Speichern der Testkoordinaten schrieb die .NET-10-App beide DWORDs auf Dunkel (0), beim zweiten Durchlauf auf Hell (1). Die visuelle Reaktion von Taskleiste, Startmenü, Explorer und Apps mit Systemdesign steht aus. |
| Standby | Echter Standby über einen Sonnenuntergang ausstehend. Die Berechnung nach einem verpassten Wechsel bestand in CI. |
| Übersteuerung und Neustart | Bedienung und Anzeige im Tray nach Neustart ausstehend. Gespeicherter Ablauf, Ablaufgrenze und Wiederaufnahme der Automatik bestanden in CI. |
| Fenster und Einzelinstanz | Nach dem Schließen des Einstellungsfensters liefen beide Prozesse weiter. Die .NET-10-EXE beendete sich beim Start neben der Framework-Instanz mit Exitcode 0. Tray-Menüpunkt „Beenden“ ausstehend. |
| Autostart | In .NET 10 über die Einstellungen aktiviert und deaktiviert. Der Eintrag enthielt den korrekten EXE-Pfad und wurde entfernt. Die erneute Windows-Anmeldung steht aus. |

Die ursprünglichen Designwerte wurden nach den Tests bestätigt. Das Testprofil und der Test-Autostarteintrag wurden entfernt.

## Privater Arbeitssatz unter Windows 11

Gemessen im selben Windows-Benutzerkonto mit geschlossenem Einstellungsfenster vor dem Speichern eines Standorts. Die Prozesse liefen einzeln. `Win32_PerfFormattedData_PerfProc_Process.WorkingSetPrivate` lieferte pro Variante drei Stichproben mit 15 Sekunden Abstand nach zwei Minuten Leerlauf.

| Variante | Stichproben (Bytes) | Median (Bytes) | Median (MiB) |
| --- | --- | ---: | ---: |
| .NET Framework 4.8.1 x64 | 7.622.656 / 7.589.888 / 7.589.888 | 7.589.888 | 7,24 |
| .NET 10 Self-contained x64 | 7.786.496 / 7.749.632 / 7.749.632 | 7.749.632 | 7,39 |

Der Median der .NET-10-Variante lag unter diesen Bedingungen um 156 KiB höher. Eine Messung mit gespeichertem Standort steht aus.
