# Abnahmeprotokoll

Stand 29. November 2026. Auf dem lokalen Windows-11-Rechner (26H2, Build 26300.9974, x64-Zielarchitektur) wurde kein SDK installiert und kein Build ausgeführt. Die Tabellen unterscheiden die Prüfung im GitHub-Lauf und die praktische Abnahme auf Windows 11.

## Build und automatisierte Prüfungen

Die [Workflow-Übersicht](https://github.com/CSM-800/SolShift/actions/workflows/windows-release.yml) führt zu den Laufprotokollen und ZIP-Downloads. In jedem erfolgreichen Lauf enthält **Summary** ZIP-Größe, Summe der entpackten Dateigrößen und Dateianzahl. Die .NET-10-Paketprüfung verlangt unter anderem die mitgelieferte Windows-Desktop-Laufzeit und `coreclr.dll`. Der GitHub-Runner verwendet Windows Server 2025. [Runner-Image](https://github.com/actions/runner-images/blob/main/images/windows/Windows2025-Readme.md)

Das Skript prüft unter beiden Zielframeworks Koordinaten mit Komma und Punkt, Grenzwerte, UTC-Datumsgrenzen, Sommerzeit, Polartag und Polarnacht sowie die Fälligkeit nach einem verpassten Sonnenuntergang. Es prüft auch, ob die Profil-Datei eine manuelle Übersteuerung mit unverändertem Ablaufzeitpunkt wieder einliest und ob danach wieder der Sonnenstand gilt.

| Berlin, lokale Zeit | Referenz Aufgang | Referenz Untergang |
| --- | ---: | ---: |
| 21.06.2026 | 04:43 | 21:33 |
| 21.12.2026 | 08:14 | 15:54 |

Der Test vergleicht mit einer Toleranz von fünf Minuten und gibt die berechneten Zeiten samt UTC-Abstand im Laufprotokoll aus. [Referenz Juni](https://www.timeanddate.com/sun/germany/berlin?month=6&year=2026) · [Referenz Dezember](https://www.timeanddate.com/sun/germany/berlin?month=12&year=2026)

## Windows-11-Desktop

Unter Windows 11 wurde bisher die Betriebssystemversion erfasst. Die folgenden Abnahmetests wurden dort noch nicht ausgeführt.

| Prüfung | Nachweis am Desktop |
| --- | --- |
| Installation und Start | Beide ZIPs entpacken und die EXEs als Standardbenutzer starten. .NET 10 zusätzlich auf Windows 11 ohne installierte .NET 10 Desktop Runtime starten. |
| Erststart | Beide DWORDs vor und nach dem Start vergleichen. Leere und ungültige Koordinaten dürfen sie nicht ändern. Nach gültigen Koordinaten Modus und nächsten Wechsel im Tray prüfen. |
| Windows-Oberflächen | Hell und Dunkel manuell wählen und die Reaktion von Taskleiste, Startmenü, Explorer und einer App mit Systemdesign beobachten. |
| Standby | Vor einem Sonnenuntergang schlafen legen und danach aufwecken. Dunkel und den nächsten Sonnenaufgang kontrollieren. |
| Übersteuerung und Neustart | Nach Sonnenuntergang „Jetzt hell“ wählen, Ablaufzeit ablesen, neu starten und dieselbe Zeit vergleichen. „Automatisch“ muss sofort wieder Dunkel setzen. |
| Tray und Einzelinstanz | Einstellungen schließen und Tray prüfen. Bei laufender App die andere Variante starten. „Beenden“ muss den verbleibenden Prozess beenden. |
| Autostart | Aktivieren, ab- und wieder anmelden, gestarteten EXE-Pfad prüfen. Deaktivieren und Abmeldung/Anmeldung wiederholen. |
| Privater Arbeitssatz | Varianten auf demselben Windows-11-PC nacheinander starten, Einstellungen schließen und bei identischem Profil, gleichem Anmeldestatus und nach zwei Minuten Leerlauf den privaten Arbeitssatz vergleichen. |

Für den Arbeitssatz im Task-Manager unter **Details** dieselbe Spalte **Arbeitssatz (privat)** für beide Messungen verwenden. Je Variante drei Werte im Abstand von 15 Sekunden erfassen und den Median in MiB protokollieren. Messwerte stehen aus.
