# Prüfung weiterer deutscher Sprachsysteme

Stand 27. Dezember 2026. Untersucht wurden die elf zuvor als fehlend identifizierten Systeme im [Subtitld-Katalog](https://subtitld.org/addons). Die Angaben zu Plattformtests, Geschwindigkeit und Speicher stammen überwiegend von Subtitld. Sopro, Scylla’s Band und Chatterbox wurden zusätzlich auf dem lokalen Windows-PC ausgeführt.

## Ergebnis

Alle elf Systeme werden für Deutsch angeboten. Zehn haben laut Subtitld ein Windows-x64-Paket. sanoTTS hat derzeit keines. Sieben Systeme kommen laut den veröffentlichten Angaben mit vergleichsweise offenen Modelllizenzen infrage. BlueTTS und sanoTTS erfordern zusätzliche Lizenzprüfung. KittenTTS 2 und OmniVoice sind für eine frei weitergebbare Mod besonders problematisch.

| System | Deutsche Stimmen bzw. Referenzen | Modellgröße ungefähr | Windows laut Anbieter | Modellrechte laut Anbieter | Aufwand für einen ersten Mod-Adapter |
|---|---|---:|---|---|---|
| [Sopro](https://subtitld.org/addons/sopro) | 8 Vorlagen und Klonen | 336 MB | Synthesis in CI | Apache-2.0; Rechte der Vorlagen separat | 2–4 Tage |
| [Scylla’s Band](https://subtitld.org/addons/scyllasband) | 14 feste Stimmen | 240 MB | Synthesis in CI | Apache-2.0, enthaltene Teile MIT | 3–6 Tage |
| [Chatterbox](https://subtitld.org/addons/chatterbox) | 8 Vorlagen und Klonen, multilingual | 1,3 GB | Synthesis in CI | MIT für Gewichte laut Anbieter, Vorlagen separat | 2–5 Tage |
| [BlueTTS](https://subtitld.org/addons/bluetts) | 15 Vorlagen und Klonen | 428 MB, optional 136 MB für Klonen | Synthesis in CI | MIT und OpenRAIL-M für Vocoder, Vorlagen CC-BY-4.0, deutsche Lexika CC-BY-SA | 3–6 Tage |
| [Libra TTS](https://subtitld.org/addons/libra-tts) | 8 Stimmen, 12 Stile | 1,75 GB | Build und begrenzte CI-Synthese | Apache-2.0 | 2–5 Tage |
| [Ming-3.0-TTS](https://subtitld.org/addons/ming) | 5 feste Stimmen, Klonen und Beschreibungen | 1,74 GB | Build geprüft, Modelllauf nicht bestätigt | MIT für Gewichte laut Anbieter | 4–7 Tage |
| [VoxCPM2](https://subtitld.org/addons/voxcpm) | 7 vorgefertigte Beschreibungen und Klonen | 2,8 GB | Synthesis und Klonen in CI | Apache-2.0 | 4–8 Tage |
| [Audio8 TTS](https://subtitld.org/addons/audio8) | Klonen aus Referenz | 1 GB | Synthesis in CI | Apache-2.0 für die angegebenen Exporte | 3–6 Tage |
| [sanoTTS](https://subtitld.org/addons/sanotts) | Deutsch Standard und Tiny, mögliche Varianten derselben Stimme | bis 9 MB je Stimme | Kein Windows-Paket | Engine MIT, Stimmen GPL-3.0, Add-on GPL-3.0-or-later | 3–6 Tage, Windows-Portierung offen |
| [KittenTTS 2](https://subtitld.org/addons/kittentts) | Deutsche Vorlagen und Klonen, genaue Sprecherzahl offen | 2,1 GB | Synthesis in CI | Stellon Labs Community License, Registrierung und Umsatz-/Finanzierungsgrenzen für kommerzielle Nutzung | 3–6 Tage, Rechte vorher klären |
| [OmniVoice](https://subtitld.org/addons/omnivoice) | Klonen und beschriebene Stimmen | 1,35 GB | Synthesis und Klonen in CI | CC-BY-NC für Gewichte laut Anbieter, kommerzielle Nutzung ausgeschlossen | 3–6 Tage, für öffentliche Mod zurückstellen |

Die Tage sind grobe Entwicklungsaufwandsschätzungen je System für einen funktionsfähigen Adapter. Lizenzprüfung, gemeinsame Laufzeitpflege, Ingame-Abnahme und umfangreiche Qualitätsoptimierung kommen hinzu. Emotionen und Stile zählen nicht als zusätzliche Stimmen. Bei Klonen hängt die Zahl von rechtmäßig verfügbaren Referenzaufnahmen ab. Die angegebenen Vorlagen sind noch keine nachgewiesen unterschiedlichen deutschen Sprecher in unserer Mod.

## Lokale Windows-Prüfung

Die offiziellen Windows-Pakete wurden anhand der veröffentlichten SHA-256-Digests geprüft. Alle drei Selbsttests waren erfolgreich. Mit den vorhandenen Warhammer-Testsätzen A und B entstanden je vier WAV-Dateien für zwei Stimmen. Die Dateien hatten ein von null verschiedenes Signal und 24 kHz. Für Chatterbox wurden zusätzlich zwei englisch benannte Vorlagen auf Deutsch geprüft.

| System | Deutsche Proben | Gemessene Zeit pro Satz |
|---|---:|---|
| Sopro | 4 von 4 | 4,45–4,78 s nach dem ersten Aufruf; erster Aufruf mit Download 21,68 s |
| Scylla’s Band | 4 von 4 | 0,58–0,80 s nach dem ersten Aufruf; erster Aufruf mit Download 17,55 s |
| Chatterbox Multilingual | 4 von 4 | 12,29–33,53 s inklusive gegebenenfalls Modellstart, nach dem Download |

Die Messung verwendet die eigenständigen Subtitld-Laufzeiten. Es wurden keine Mod-Adapter gebaut und keine Ingame-Latenz gemessen. Die WAV-Prüfung bestätigt ein Nutzsignal, keine korrekte Aussprache oder Stimmqualität. Die Prüfdateien liegen im separaten Codex-Prüfbereich `Subtitld-Pruefung`.

## Technischer Abgleich

Der vorhandene `NativeVoiceWorker` startet getrennte Prozesse und überträgt Text, Sprecherkennung, Tempo und PCM über ein Binärprotokoll. Ein neuer Adapter muss dieses Protokoll bedienen, Modelle laden und Abbruch sowie Zeitlimits berücksichtigen. Es wurde kein neuer Adapter implementiert.

Im lokalen AudioCpp-Quellbaum sind bereits Quellverzeichnisse für VoxCPM2, Ming, OmniVoice, KittenTTS 2 und Libra vorhanden. Das belegt keine Kompatibilität der aktuell installierten Binärdateien. Ein Neubau und ein Test der jeweiligen Modellversion sind nötig. Sopro und Chatterbox bieten laut Subtitld ONNX-Wege; Scylla nutzt eine eigene Laufzeit. BlueTTS benötigt zusätzlich seine deutschen Lesedaten.

VoxCPM2 und Ming sind laut Subtitld auf CPU langsam. Audio8 und OmniVoice sind ebenfalls für spontane Dialoge kritisch. Die veröffentlichten Zeiten beziehen sich auf andere Rechner. Im Spiel müssen Startzeit, Latenz, Abbruch, Speicherverbrauch und lange deutsche Dialoge gemessen werden. Eine RTX 4060 ist lokal vorhanden. GPU-Beschleunigung dieser konkreten Adapter wurde nicht geprüft.

## Speicherplanung

Die Summe der genannten Modelle beträgt grob 13 GB dezimal ohne zusätzliche Laufzeiten, Kopien und optionale Referenz-Encoder. Für separate Laufzeiten und Arbeitsdateien zunächst etwa 16–22 GB einplanen. Auf C: waren bei der Prüfung rund 31,58 GiB frei. Die vereinbarte Reserve von 10 GiB begrenzt den verfügbaren Platz. Deshalb einzeln vorbereiten, Größen nachmessen und vorhandene Bibliotheken nur bei nachgewiesener Kompatibilität gemeinsam nutzen.

## Empfehlung

Zuerst Sopro und Scylla prüfen. Sie verbinden geringen Modellbedarf mit Windows-Nachweisen. Chatterbox folgt als vielseitiger Kandidat. BlueTTS ist für feste Stimmen interessant, erfordert aber eine Prüfung der OpenRAIL-M- und CC-BY-SA-Bedingungen. Libra, Ming und VoxCPM2 folgen bei ausreichender Latenz. Audio8 eignet sich eher als weiterer Kandidat. KittenTTS 2, OmniVoice und sanoTTS bis zur Klärung ihrer Einschränkungen zurückstellen.

Vor Veröffentlichung müssen die konkreten Gewichte, Sprachvorlagen, Lexika und Abhängigkeiten samt Versionen geprüft werden. Für Stimmklone sind geeignete Nutzungsrechte an den Referenzen erforderlich. Öffentlich zugängliche Downloads allein erteilen keine Weitergaberechte. Die bestehende Mod, ihre 702 Profile, die Versionsnummer und Sicherungen wurden für diese Prüfung nicht verändert.
