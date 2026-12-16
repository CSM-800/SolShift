# Changelog

## Unveröffentlicht

- Das ZIP enthält nur noch `SolShift.exe`. Die Konfigurationsdatei `SolShift.exe.config` entfällt. SolShift setzt weiterhin .NET Framework 4.8.1 voraus.

## 1.2 · 16. Dezember 2026

- SolShift verwendet für die Anwendung und den Infobereich der Windows-Taskleiste ein neues Symbol. Es bleibt im **Light Mode** und im **Dark Mode** gleich.

## 1.1 · 29. November 2026

- SolShift verschlüsselt gespeicherte Koordinaten mit Windows DPAPI für das aktuelle Benutzerkonto.
- Beim ersten Einlesen eines regulären Profils aus Version 1.0 werden die Koordinaten verschlüsselt gespeichert. Eine noch gültige manuelle Designwahl bleibt erhalten.
- Kann Windows die verschlüsselten Koordinaten nicht lesen, lässt sich der Standort erneut in den Einstellungen eingeben.

## 1.0 · 29. November 2026

- Erste reguläre Ausgabe von SolShift für Windows 11 x64 mit .NET Framework 4.8.1. Die App wechselt das Design nach Sonnenstand, lässt eine vorübergehende manuelle Designwahl zu und bietet einen optionalen Autostart.
- Die manuellen Tray-Einträge heißen **Light Mode** und **Dark Mode**.
- Die Profilverwaltung begrenzt die Länge des XML-Dokuments, weist DTDs ab und deaktiviert die Auflösung externer XML-Ressourcen. Bestehende reguläre Profile bleiben lesbar.
