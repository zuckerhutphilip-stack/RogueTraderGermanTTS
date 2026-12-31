# Sprachprüfung

## Umfang

Die Werkzeuge prüfen die installierten Profildefinitionen und rufen den
Sprachdienst der installierten Mod über einen separaten Testhost auf.
Der Dienst verwendet die produktive Text-, Linguistik-, Synthese- und
Audioverarbeitung. Der Testhost verwendet Standarddialoge mit Tempo 1,0 und
automatischer Analyse. Die tatsächliche Spielkonfiguration kann davon abweichen.
Der Test läuft parallel zum Spiel und löst keine Dialoge im Spiel aus.

Die Profilinventur zählt technische IDs und hinterlegte Varianten. Eine
unabhängige Sprecheridentität oder wahrnehmbare Emotion lässt sich daraus
allein nicht ableiten. Die fünf Grundtexte und die kurzen Variantenprüfungen
bilden einen ersten Durchgang. Wiederholungen, weitere lange Texte und
gleichzeitige Anfragen sind gesonderte Prüfungen.

## Werkzeuge

- `audit_inventory.py` liest die installierten Definitionen und erzeugt
  Inventar und eindeutige Testfälle. Voreinstellungen und explizite
  Ausdrucksvarianten werden getrennt geprüft.
- `AuditRunner.cs.txt` ist ein eigenständiger .NET-10-Testhost. Er erfasst
  Gesamtzeit, gegebenenfalls den ersten Audioabschnitt, Audiodauer, Pegel und
  Grafikspeicher vor dem Auftrag. Er speichert WAV und Ergebnis je Fall.
- `audit_supervise.ps1` setzt den Host bei knappem Grafikspeicher fort.
  Erfolgreiche Fälle werden übersprungen. Der Host stoppt bei weniger als
  1 GiB freiem Grafikspeicher vor einem Auftrag, fehlendem Spielprozess oder
  weniger als 10 GiB freiem Plattenplatz. Die Prüfung vor dem Auftrag schützt
  nicht vor einem späteren Speicheranstieg während der Synthese.
- `audit_analyze.py` prüft WAV-Dateien mit einem vorhandenen lokalen
  faster-whisper-Modell und setzt die Transkription fort. Wortabweichungen
  sind Hinweise und können auch durch die Erkennung entstehen.
- `audit_report.py` erstellt eine HTML-Übersicht, eine CSV je Profil
  und eine maschinenlesbare Zusammenfassung.
- `audit_triage.py` erstellt eine Leistungstabelle und eine Prüfliste
  für auffällige Pegel oder Wortabweichungen. Die Hinweise sind keine
  bestätigten Aussprachefehler.
- `audit_watch.py` aktualisiert die Berichte und startet nach dem
  Spielende die lokale Wortprüfung der bereits erzeugten Dateien.
  Startet das Spiel erneut, hält die Wortprüfung an.
- `audit_assets.py` erfasst Dateigrößen der Laufzeitpakete und
  gemeinsam genutzte Dateiinhalte anhand der Windows-Dateiidentität.
  Die linguistischen Daten unter `119` werden separat benötigt.
- `audit_monitor.py` protokolliert CPU-Zeiten, Arbeitsspeicher und
  Datenträgerzugriffe der Prozessbäume sowie die gesamte GPU-Auslastung.
  Die GPU-Werte lassen sich nicht einzelnen Prozessen zuordnen.
- `stage_subtitld_audit.ps1` erstellt eine getrennte Testfassung des
  Sprachdienstes für Scylla’s Band, Sopro und Chatterbox. Der
  `SubtitldBridge.cs.txt`-Adapter verbindet deren vorhandene Windows-Laufzeiten
  mit der Verarbeitungskette. Modellabhängige Ausspracheanpassungen für diese
  neuen Systeme sind noch nicht validiert.

Die Testdateien gehören in einen getrennten Ergebnisordner. Die installierte
Mod wird dabei nicht geändert. Für den Testhost wird die Laufzeitstruktur mit
lesenden Verweisen auf vorhandene Modelle aufgebaut. Schreibbare Protokolle
liegen im Testordner. Der Host speichert keine zuverlässige Aussage zur
Emotion, Natürlichkeit oder Phonemtreue. Diese erfordern zusätzliche Verfahren
und teilweise menschliche Hörprüfung.

## Grenzen und weitere Prüfungen

Echte Ingame-Auslösung, Bildrate, Frametimes, langfristige Last, genaue
CPU-/RAM-Messung, Phonem-Alignment und systematische Qualitätsvergleiche
benötigen weitere Messungen. Für noch nicht integrierte Modelle fehlen
gegebenenfalls Adapter zur gleichen Verarbeitungskette. Einzeltests aus
anderen Laufzeiten gelten als separate Vorprüfung. Änderungen an aktiven
Stimmen und Systemen bleiben bis zur Auswertung und Freigabe aus.
