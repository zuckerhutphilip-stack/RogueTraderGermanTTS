# BlueTTS ohne Python – Teststand für 1.0.0

## Aufbau

Die deutsche Aussprache verwendet den nativen Rust-Kern [PolyG2P](https://github.com/maxmelichov/polyg2p/tree/cbb613499adcda2d3039861c7d347c902e60fbd0) des bisherigen Add-ons. Der C#-Teil bereitet den deutschen Text auf, liest die Stilwerte aus den Stimmenprofilen und bildet die Lautzeichen auf das Vokabular ab. Die C++-Bibliothek führt vier ONNX-Graphen auf der CPU aus. Referenz für den Vergleich ist das lokale [BlueTTS-Add-on](https://github.com/Subtitld/addon-bluetts) mit BlueV3-702000. Die Steuerung folgt dessen deutscher Ausgabe mit Seed 5, acht Schritten, CFG 4 und 44.100 Hz. Die Konditionierung ist im Graphen enthalten. Der Vocoder nimmt alle 144 Kanäle direkt an. Beide NPZ-Dateien entfallen für diese Revision.

## Build und Test

1. Im Verzeichnis BlueGerman mit cargo build --release --locked die blue_german.dll bauen. build.cmd mit dem Include-Ordner der ONNX-Runtime-Header (getestet mit API 22) und einem existierenden absoluten Ausgabeverzeichnis aufrufen. Beide DLLs in dasselbe Ausgabeverzeichnis legen.
2. Mod im Release-Modus bauen. Beim Aufruf von Installer/build_release.py zusätzlich zu --native-reverb den Parameter --native-blue mit diesem Verzeichnis angeben. Der Builder übernimmt die ONNX-Laufzeit der installierten BlueTTS-Version. Die alte EXE-Anbindung bleibt für Altinstallationen erhalten.
3. Compare.cs.txt als Program.cs eines separaten .NET-11-Konsolenprojekts ausführen. Absolute Argumente sind Modordner, Managed-Ordner des Spiels, existierender Ausgabeordner und ein Dateipräfix. Je einen Prozess für den bisherigen und den neuen Stand starten. Die erzeugten Dateien enthalten Mono-Float32. Für den Vergleich alte Samples mit 32768 und neue mit 32767 multiplizieren, da der bisherige Weg PCM16-WAV verwendet.

## Messungen außerhalb von Unity

- 15 Stimmen mit dem Satz „Der Freihändler betritt die Brücke.“ gegen das bisherige Add-on verglichen. Identische Samplezahlen bei allen, maximale Abweichung 0,502 PCM16-Schritte.
- Zehn weitere Vergleiche mit Adam über die beiden Mod-DLLs. Zunächst andere Längen bei Auslassungspunkten und Klammern. Nach der Korrektur gleiche Samplezahlen in allen zehn Fällen. Maximale Abweichung 0,831 PCM16-Schritte nach Skalierung.
- Release-Build mit drei Referenzwarnungen und null Fehlern. Im vollständigen Testverzeichnis zehn EXE-Dateien, keine PY-, PYC-, PYD-, NPZ- oder ZIP-Dateien. Fünf Dateien mit ZIP-Signatur verbleiben. Alle 818 Hardlink-Paare hatten vorhandene Pfade.

## Offen

Die Auswahl deckt keine vollständige Gleichheit der Textnormalisierung ab. Fremdsprachige Einschübe, Spezialformate und sehr lange Einzelabschnitte sind offen. Die Abbruchprüfung greift vor und nach einem nativen Aufruf. Im Spiel Modellwechsel, Abbruch, Speicherfreigabe, gleichzeitige Nutzung anderer ONNX-Laufzeiten und Startzeiten prüfen. Die Komponentennachweise für die Rust-Abhängigkeiten vor der Weitergabe aktualisieren. Die Installation und die vorhandenen ZIP-Pakete wurden nicht ersetzt.
