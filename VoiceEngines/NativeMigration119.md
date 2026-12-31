# Native Sprachausgabe 1.0.0 – Entwicklungsstand

Die installierte Mod und die veröffentlichten bzw. vorbereiteten Archive wurden für diesen Vergleich nicht ersetzt. Testbasis ist die lokal gebaute Mod-DLL unter .NET 11 x64 außerhalb von Unity. Der Release-Build für netstandard2.1 hatte 0 Fehler und 3 Warnungen.

## Reproduktion

1. VoiceEngines/reverb_dll.cmd mit AudioCpp181 als erstem und einem existierenden absoluten Ausgabeordner als zweitem Argument aufrufen. Die vorhandene audiocpp.dll der Mod beibehalten. Die DLL aus dem Entwicklungspaket hat einen anderen Hash.
2. Die Mod im Release-Modus kompilieren. Installer/build_release.py wie bisher mit --installed, --build und --output ausführen und zusätzlich --native-reverb mit dem Pfad zu RTReverb.dll setzen. Ein frisches Ziel verwenden. Staging verwendet Hardlinks. Geteilte Dateien niemals überschreiben.
3. VoiceEngines/NativeSmoke.cs.txt als Program.cs in einer .NET-11-Konsolenanwendung verwenden. Argumente sind der absolute Modordner und der Managed-Ordner des Spiels. Den Test vor einem Archivbau getrennt durchführen, weil LiteRT neue Cachedateien erzeugt.
4. Zum zusätzlichen Vergleich VoiceEngines/compare_reverb_dll.py mit dem ursprünglichen Reverb-Ordner und dem Pfad zur neuen DLL ausführen.

## Ergebnisse

Der Satz „Der Freihändler betritt die Brücke.“ lieferte für 14 Scylla-, 2 Reverb-, 21 TinyTTS- und 1 Anna-Profil endliche, nicht durchgehend stumme Audiodaten. Die Prüfung umfasst keine Worterkennung oder Hörbewertung. Alle 818 Hardlink-Paare hatten vorhandene Quell- und Zielpfade.

Scylla verwendet sieben LiteRT-Modelle und die native Schnittstelle 3.x. Die Bindung folgt https://github.com/Subtitld/addon-scyllasband/blob/main/scyllasband_addon/engine.py. Deutsch, Seed 5, Standardausdruck. Alle 14 PCM16-Vergleiche mit dem Python-Add-on waren für diesen Satz bytegleich. Ein langer Testpfad führte zu einem Ladefehler. Der verkürzte bundle-Pfad funktionierte. Scylla braucht im Testpaket keine Python-Dateien. Die alte Add-on-Anbindung bleibt im Quellcode für Installationen ohne native DLL.

Reverb nutzt die C++-Brücke mit AudioCpp und Vulkan. Vier Vergleiche bei 24 kHz ergaben 10 bis 130 ms längere Audioausgaben. Die Wiederholungen variierten ebenfalls. Die bisherige Prozessisolierung entfällt. Reverb kann während eines laufenden nativen Aufrufs nicht wie ein EXE-Prozess beendet werden. Vor Freigabe müssen Abbruch, GPU-Wechsel, längere Dialoge, Speicherfreigabe und Stabilität in Unity geprüft werden.

Anna und TinyTTS verwenden weiter ihre IPA-Programme. Nur die beiden ungenutzten Programme und die bisherige Abhängigkeit der Profilerkennung von diesen Dateien wurden entfernt.

## BlueTTS und Modelldaten

Die vier ONNX-Graphen berechnen Dauer, Texteinbettung, schrittweise Aufbereitung der latenten Darstellung und Wellenform. Für die native Umsetzung fehlen unter anderem die deutsche Textnormalisierung, PolyG2P, Tokenisierung, Stilaufbereitung, Steuerung der Rechenschritte und Zusammensetzen der Abschnitte. Siehe https://github.com/Subtitld/addon-bluetts/blob/main/bluetts_addon/engine.py. Die bisherige Laufzeit bleibt erforderlich.

VoiceEngines/export_blue_arrays.py erwartet den ONNX-Ordner und einen neuen Ausgabeordner. Die sechs Felder aus stats.npz und uncond.npz wurden einzeln als NPY ausgegeben und nach dem Einlesen bytegenau verglichen. Die neuen Daten sind noch nicht an die Laufzeit angeschlossen.

Im Testpaket haben sieben Dateien eine ZIP-Signatur. Neben den beiden NPZ-Dateien sind es TinyVoca, beide XTTS-Modelle sowie Shared/Other/residual/0.bin und 1.bin. Diese enthalten auch Modellcode bzw. Teile davon. 1.bin wird im Kale-Manifest referenziert. Die Verwendung von 0.bin muss vor einer Entfernung vollständig geklärt werden. Als Nächstes den deutschen BlueTTS-Frontend-Vergleich mit den bisherigen Tokenfolgen aufbauen. Kein Nexus-Freigabenachweis.
