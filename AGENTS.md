# Hinweise zur Arbeit an SolShift

- SolShift ist eine C#-WinForms-Tray-App für Windows 11 x64. Die veröffentlichte App zielt ausschließlich auf .NET Framework 4.8.1 (`net481`). Im Tray-Menü lässt sich das Design mit **Light Mode** oder **Dark Mode** vorübergehend manuell einstellen.
- Die App liegt in `src/SolShift/`. `SolarSchedule.cs` berechnet die Sonnenzeiten und den fälligen Modus offline. `TrayApplication.cs` verwaltet Anzeige und Zeitplanung. `WindowsIntegration.cs` kapselt die benutzerspezifischen Registry-Werte und Windows-Ereignisse.
- `ProfileStore.cs` liest `%LOCALAPPDATA%\SolShift\Einstellungen.xml`. Erhalte die automatische Umstellung von Klartextprofilen aus 1.0, die DPAPI-Verschlüsselung mit `CurrentUser`, das XML-Größenlimit sowie das Verbot von DTDs und externen XML-Ressourcen. Persönliche Standortdaten bleiben im Benutzerprofil.
- Lege vor jeder Löschung vorhandener Daten dem Nutzer die konkreten Pfade vor und warte auf seine Freigabe. Löschungen sind auf das aktuelle Repository begrenzt.
- Auf dem Nutzerrechner weder ein .NET-SDK installieren noch lokal bauen. Nutze für Builds und Logiktests den GitHub-Workflow `windows-release.yml`. Die Logiktests stehen in `tests/SolShift.Checks/`. Gib an, welche Windows-11-Desktopprüfungen tatsächlich ausgeführt wurden.
- Für einen Release die Version in `src/SolShift/SolShift.csproj` und den `CHANGELOG.md` aktualisieren. Den Workflow zuerst manuell prüfen. Ein passender annotierter Git-Tag löst den Build und die Veröffentlichung des ZIPs aus.
