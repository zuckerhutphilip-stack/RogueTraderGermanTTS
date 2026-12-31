# Veröffentlichung 1.0.0

## Stand der lokalen Vorbereitung

- [x] Versionsnummer in Mod-Metadaten, Projekt und Installer auf 1.0.0 gesetzt.
- [x] Stimmenzuordnung und Freie-Liebe-Funktion im Quellstand enthalten.
- [x] Release-Build erstellt.
- [x] Deutsche Einstellungen mit getrennten Reglern und Erklärungen dokumentiert.
- [x] Lizenztexte und technische Begleithinweise für die Paketaufteilung vorbereitet.
- [x] Installer-Aktualisierung und Hardlink-Wiederherstellung mit kleinen Prüfdaten getestet.
- [x] Manuelles ZIP und vollständigen extrahierten Paketbestand geprüft. Hardlinks nach Unterbrechung separat fertiggestellt und geprüft.
- [x] Prüfsummen für ZIP, Setup und alle fünf BIN-Dateien erstellt.
- [x] Vollständigen Installertest ohne Unterbrechung mit normalem Windows-Dateizugriff wiederholt. 2.392 Dateien und 818 automatisch erstellte Hardlinks geprüft.
- [ ] Vollständige Abnahme im laufenden Spiel durchführen.
- [ ] Öffentliche Erreichbarkeit des getaggten Lizenzverzeichnisses prüfen.
- [ ] Rechte und Bedingungen aller ausgelieferten Modelle, Laufzeiten und Daten anhand der vorliegenden Vereinbarungen abschließend bestätigen.
- [ ] NVIDIA-DLLs und erforderliche Hinweise anhand der jeweiligen Weitergabebedingungen prüfen. Siehe [NVIDIA-Hinweise](Licenses/NVIDIA-CUDA-cuDNN.md).
- [ ] Nach ausdrücklicher Freigabe Quellstand und Release-Dateien veröffentlichen.

## Vor der Veröffentlichung

1. Im Spiel Dialoge, Erzähler und Spielercharakter prüfen. Auch Umgebung, Kampf und Bewegung samt Sprechblasen sowie die Regler testen.
2. „Freie Liebe“ für beide vorgesehenen Romanzen prüfen. Bestehende Spielentscheidungen und andere Voraussetzungen bleiben relevant.
3. GitHub-Quellstand und Lizenzverzeichnis prüfen und nach Freigabe als `v1.0.0` veröffentlichen.
4. Die Setup-EXE und sämtliche nummerierten BIN-Dateien gemeinsam als GitHub-Release-Dateien hochladen.
5. Den Lizenzlink mit dem veröffentlichten Tag prüfen. Danach das manuelle ZIP und die vorbereitete Beschreibung auf Nexus verwenden.

Die Mod enthält keine Spielassemblies. Der Installer ist nicht digital signiert. Vor einem Update den vorhandenen Mod-Ordner sichern.
