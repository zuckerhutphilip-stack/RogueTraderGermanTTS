# Nativer deutscher Kale-Planer

Die deutsche Normalisierung und Phonemisierung verwenden dieselben gepinnten
Phony- und nrmlz-Quelldaten wie der bisherige Planer. WABT wasm2c übersetzt
die beiden Module während der Entwicklung in C. Die fertige DLL benötigt
weder Node noch JavaScript noch eine WebAssembly-Laufzeit. Die Sprachdaten
unter TTS/Engines/kale/planner bleiben erforderlich.

## Build

Benötigt werden Windows x64, Visual Studio 2022 Build Tools mit C++,
WABT 1.0.42 und SIMDe mit dem Commit
71fd833d9666141edcd1d3c109a80e228303d8d7.
Die ursprünglichen Phony- und nrmlz-Module gehören ausschließlich zu den
Entwicklungsquellen. Die gepinnten Sprachdaten sind in
KalePlannerAssets.json dokumentiert.

`build_kale_planner.cmd <WABT-Verzeichnis> <ursprüngliches-planner-Verzeichnis> <Build-Verzeichnis> <SIMDe-Verzeichnis>`

Die DLL im Build-Verzeichnis wird als RTKalePlanner.dll neben RTKale.dll
installiert. WABT und SIMDe werden beim Build statisch eingebunden.
Die Lizenzhinweise liegen unter Licenses/Source/Kale-Phony.

## Schnittstelle

kp_open lädt die Sprachdaten. kp_plan liefert die durch Kommas getrennten
Token-IDs als ASCII-Zeichenfolge. Der Zeiger bleibt bis zum nächsten Aufruf
oder bis kp_close gültig. Auf Fehler liefert kp_plan einen Nullzeiger.
Die Aufrufe werden innerhalb der Bibliothek serialisiert.