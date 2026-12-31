# Audiooptimierung

## TinyTTS

`IpaRuntime/TinyTTSIpa.exe` muss aus `TinyTTS.cpp` und `Phonemes.h` mit der
passenden ONNX-Runtime gebaut werden. `build_ipa.cmd <Ausgabeordner>` erzeugt
beide IPA-Programme und die zugehörigen ONNX-Runtime-DLLs. Die bestehende
native Höhenabsenkung von −6 dB bleibt erhalten.

Im lokalen Vergleich mit sechs Stimmen und zwei Sätzen lag die mittlere
automatische Wortabweichung beim bisher installierten IPA-Programm bei 45,7 %
und beim Neubau bei 10,9 %. Die Stichprobe erlaubt keine Aussage über alle
Stimmen oder Emotionen. Die Spracherkennung kann sich irren. Zusätzlich wurden
−2 und 0 dB getestet. Die −6-dB-Version hatte in dieser Stichprobe die geringste
mittlere Wortabweichung der neu gebauten Varianten.

## Weitere Systeme

`NativeSpeechTiming119.SafeEnd` erhält Wörter und IPA-Markierungen an
Anfragegrenzen. `NativeAudioRepair119` dämpft längere leise Stellen vorsichtig
und kürzt ausschließlich sehr lange, nahezu stumme Innenabschnitte. Explizite
Auslassungspunkte und Absatzwechsel werden von der Kürzung ausgenommen.
PocketKokoro und Reverb umgehen die Verarbeitung vollständig. Einzelne
Wörter oder falsch platzierte Pausen lassen sich ohne Wort-Zeitzuordnung nicht
zuverlässig aus fertigem Audio entfernen oder verschieben. Auch durchgehendes
Rauschen während der Sprache bleibt weitgehend erhalten.

Die Verarbeitung wurde mit 360 vorhandenen WAV-Dateien auf gültige Samples,
Bypass und Kürzung geprüft. Eine Hörprüfung im Spiel und Tests der
Ausdrucksvarianten stehen aus. Automatische Klangfarbenkorrekturen allein
auf Basis eines Satzes wurden wegen unsicherer Messergebnisse verworfen.
