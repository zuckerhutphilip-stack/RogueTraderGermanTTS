# Technische Paketprüfung 1.0.0

Kale und TinyVoca verwenden native ONNX-Anbindungen. Die Modellgewichte
liegen als ONNX-Dateien vor. Der deutsche Phony-Planer für Kale läuft als
native DLL. Node, JavaScript und WebAssembly werden zur Laufzeit nicht benötigt.
Die technische Prüfung meldet die beiden Installationsskripte separat.

Die Erkennung von ZIP-basierten Modellcontainern ist von echten Archiven
zu unterscheiden. Mit audit_nexus.py kann das entpackte Paket geprüft werden.
Eine Freigabe durch Nexus wurde nicht getestet und ist nicht garantiert.

Die vollständigen Lizenztexte werden gemäß den vereinbarten Bedingungen im
GitHub-Repository unter Licenses/Distribution bereitgestellt. Mitgelieferte
Urheber- und Komponentenhinweise bleiben erhalten.