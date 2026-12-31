# Stimmenbereinigung nach Sprachprüfung

Die abgeschlossene Prüfung umfasste 533 Profile. 265 bestanden, 173
versagten und 95 waren nach der vereinbarten Regel für Emotionsvarianten
ausgenommen. Die 95 bleiben erhalten.

## Änderungen

- Die 173 versagten Profile wurden aus den installierten Profilverzeichnissen
  entfernt. Die Quellcode-Fassung enthält zusätzlich eine Sperrliste.
- Von 236 MLS-Profilen bleiben 131. Das gemeinsam genutzte ONNX-Modell und
  das Dauer-Modell bleiben für diese Stimmen erhalten.
- AkinVox, CSS, Mailabs und Victoria verloren alle Profile. Ihre installierten
  Engine-Verzeichnisse wurden entfernt. Die drei einzelnen Modelle
  Kerstin Medium, Pavoque Low und Ramona Low wurden samt Konfiguration
  entfernt.
- Gespeicherte Zuordnungen zu verworfenen Profilen wurden entfernt.
  Ungültige Ersatzstimmen im Profilbestand wurden korrigiert.

## Kontrolle

Die installierte DLL konnte die bereinigten Daten mit 360 Profilen laden.
Die neue Release-Fassung konnte dieselben Daten ebenfalls laden.
Der Release-Build hatte 0 Fehler und 2 Referenzwarnungen.
Die vollständige Wiedergabe im Spiel wurde noch nicht geprüft.

Die Metadaten vor der Bereinigung sind separat gesichert. Die gelöschten
Modelldateien sind in dieser Metadatensicherung nicht enthalten.
Die installierte DLL wurde wegen der weiteren Unterschiede zum Quellstand
beibehalten. Die installierten Profile und Engine-Dateien wurden bereinigt.
