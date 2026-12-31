# Kale ohne Node, JavaScript und WebAssembly

## Ergebnis

Die installierte Mod und das manuelle Veröffentlichungspaket wurden geprüft.
Im Mod-Ordner sind keine Dateien mit den Endungen .exe, .js, .mjs oder .wasm
vorhanden. Der Installer selbst ist eine separate EXE.

Der deutsche Kale-Planer läuft als RTKalePlanner.dll. Die ursprünglichen
Sprachdaten bleiben erhalten. Die früheren Laufzeitdateien liegen in der
Sicherung unter Projekt-Sicherung-1.0.0/Kale-Planer-Nativ.

## Tatsächliche Prüfungen

- 12 deutsche Vergleichstexte lieferten identische Tokenfolgen zum bisherigen Planer.
- Drei Texte mit allen vier Kale-Stimmen erzeugten zwölf gültige, endliche Audioausgaben.
- Der .NET-Release-Build hatte 0 Fehler und 3 Referenzwarnungen.
- Die Mod-Anbindung wurde mit dem installierten Ordner und dem Staging getestet.
- Die Paketprüfung meldete 185 aktive Profile, 4063 Zuordnungsschlüssel und keine Fehler.
- Das manuelle ZIP bestand den vollständigen CRC-Test.
- Der Installer wurde separat entpackt und getestet. Die Entfernung alter
  Node-/JavaScript-/WebAssembly-Dateien wurde mit Testdateien geprüft.
- Die 515 Hardlinks wurden im Installtest mit normalem Windows-Dateizugriff
  wiederhergestellt und geprüft. Im eingeschränkten Erstversuch fehlten sie.

## Offen

Ein vollständiger Test im laufenden Spiel und eine tatsächliche Nexus-Prüfung
stehen aus. Eine Annahme durch Nexus ist daher nicht garantiert.
Es wurde nichts veröffentlicht oder gepusht.