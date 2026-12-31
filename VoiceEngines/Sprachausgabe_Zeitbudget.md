# Zeitbudget der Sprachausgabe

## Stand der Quellcodeänderung

- Zwei Sekunden dienen als Ziel für den ersten verfügbaren Audioabschnitt einschließlich der Wartezeit in der Warteschlange.
- Sobald Audio bereitsteht, beginnt die Wiedergabe ohne zusätzliche Wartezeit.
- Bei den vorhandenen CUDA-Streams für XTTS und Parler werden geeignete Satzzeichen bevorzugt. Die Wiedergabe berücksichtigt die im Text vorgesehenen kurzen Pausen und bereits vorhandene Stille.
- Fehlende Abschnitte werden als Lücken protokolliert. Die Zwei-Sekunden-Grenze ist derzeit ein Messziel und keine garantierte Obergrenze.
- Es findet kein automatischer Wechsel zu einer anderen Stimme statt. Ohne verfügbares Audio kann die unveränderte Stimme die Frist überschreiten.

## Prüfung

Der Windows-Release-Build lief mit 0 Fehlern und 2 Referenzwarnungen durch. Sechs künstliche Audiotests für Pausen, Abschnittsgrenzen, Abschluss und Wiederaufnahme waren erfolgreich. Die Wiedergabe im Spiel und die Klangqualität wurden für diese Änderung noch nicht geprüft. Die installierte Mod wurde nicht ersetzt.

Für eine verbindliche Obergrenze ist eine Entscheidung über den Fall nötig, dass die gewünschte Stimme nicht rechtzeitig liefert. Eine mögliche Lösung wäre eine freigegebene schnelle Ersatzstimme. Auch während der Wiedergabe muss der nächste Abschnitt rechtzeitig bereitstehen, damit die Pause natürlich bleibt.

## Überprüfung der Ausschlüsse

Die erste Auswahl schloss 23 Zusatzpakete aufgrund teils einzelner Kaltstarts aus. Das war für eine pauschale Einstufung aller Profile zu weitgehend. Elf Pakete mit 228 Profilen wurden aus der Sicherung wiederhergestellt. Die wartende Installation und Auslagerung wurden angehalten.

Zwölf Zusatzpakete mit 123 Profilen bleiben in der installierten Auswahl deaktiviert. Der überarbeitete Quellstand schließt zusätzlich drei einzelne ONNX-Modelle aus. Er lädt 576 von ursprünglich 702 Profilen und wurde noch nicht installiert. Die 579 Profile auf dem Datenträger entsprechen der bisherigen DLL mit den zwölf deaktivierten Paketen. Eine bereits laufende Spielsitzung lädt Änderungen erst beim Neustart.

Die 649 neutralen Prüfungen und 1.180 MLS-Messungen decken nicht sämtliche Emotionen ab. Die tatsächliche Wiedergabe im Spiel wurde nicht gemessen. Einzelne Grenzfälle und Kaltstarts bleiben bei der Bewertung zu berücksichtigen. Originalprofile liegen gesichert vor.
