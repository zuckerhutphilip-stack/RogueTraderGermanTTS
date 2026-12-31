# Lizenzprüfung für Version 1.0.0

## Ergebnis

**Das vorliegende Veröffentlichungspaket ist noch nicht vollständig zur Weitergabe geklärt.** Die kostenlose Abgabe allein erfüllt nicht automatisch sämtliche Bedingungen. Die öffentlich dokumentierten Bedingungen werden hier mit dem lokalen Paketstand verglichen. Individuelle Vereinbarungen mit Rechteinhabern lagen für diese Prüfung nicht als Nachweis vor. Sie können die Bewertung ändern.

Geprüft wurde der vorbereitete Staging-Bestand unter `Release-1.0.0/Paket/staging/RogueTraderGermanTTS` sowie der lokale Quellstand und das Lizenzverzeichnis. Eine vollständige rechtliche Freigabe und ein Abgleich jedes einzelnen Fremdbinärartefakts wurden nicht erreicht. Es wurde nichts veröffentlicht oder aus der installierten Mod gelöscht.

## Vorrangige Punkte

| Bestandteil | Befund | Vor der Veröffentlichung |
| --- | --- | --- |
| Reverb | Die verwendete GGUF-Modellkarte nennt CC BY-NC 4.0 für die Gewichte und eine eigene Boson-Lizenz für den eingebetteten Higgs-Audio-2-Tokenizer. Reverb ist als Erzähler vorgesehen. | Nichtkommerzielle Nutzung sicherstellen, Urheber und Änderungen nennen. Boson- und Meta-Lizenzkopien, NOTICE und den vorgeschriebenen sichtbaren Higgs-Hinweis ergänzen. Die Schwelle von 100.000 aktiven Nutzern im Vorjahr und die weiteren Boson-Bedingungen prüfen. Der Apache-Text allein deckt die Gewichte nicht ab. |
| XTTS v2 | Die Gewichte stehen unter der Coqui Public Model License. Die CPU- und CUDA-Exporte enthalten Modellgewichte. Die Lizenz erlaubt nichtkommerzielle Zwecke unter Bedingungen und verlangt bei Weitergabe eine Kopie oder URL der Bedingungen. | CPML-URL oder Text zuverlässig mitgeben, auch bei modifizierten Gewichten. Für Einnahmen aus der Nutzung oder Ausgabe gesonderte Rechte klären. Der PyTorch-Lizenztext ersetzt die CPML nicht. |
| GLaDOS und GLaDOS-Turret | Die Dateien liegen in `TTS/voices`. Die GLaDOS-Modellkarte beschreibt Training mit aus Portal-Spieldateien gewonnenen Sprachaufnahmen. Ein hinreichender Nachweis der Weitergaberechte für die konkreten Stimmen wurde nicht gefunden. | Vor Weitergabe Rechte nachweisen oder die Dateien samt Verweisen aus dem Paket entfernen. Die Herkunft der Turret-Datei gesondert bestätigen. Eine Deaktivierung allein entfernt die Datei nicht. |
| Jarvis und Miro | Die lokalen ONNX-Prüfsummen stimmen mit den geprüften öffentlichen Modellversionen überein. Jarvis ist CC BY-NC-SA 4.0, Miro CC BY-NC-ND 4.0. | Nichtkommerzielle Weitergabe und Namensnennung beachten. Bei Bearbeitung die jeweiligen SA- bzw. ND-Bedingungen prüfen. Für Miro ist insbesondere das Teilen bearbeiteter Materialien eingeschränkt. |
| UDPipe-Modelle | Die Programmquellen stehen unter MPL 2.0. Der Hersteller nennt für seine Sprachmodelle üblicherweise CC BY-NC-SA mit möglichen zusätzlichen Datenbedingungen. Die exakte Herkunft von `model.udpipe` und `model-gsd.udpipe` ist noch nicht belegt. | Originalmodell, Version, Prüfsumme, Datensatz und Lizenz für beide Dateien zuordnen. MPL-Pflichten für die betroffenen Quelldateien gesondert erfüllen. |
| NVIDIA | Im XTTS-Paket liegen CUDA- und cuDNN-Dateien. Die mitgelieferten PyTorch-Texte belegen deren Weitergaberecht nicht. | DLL-Versionen mit den jeweiligen NVIDIA-Bedingungen und den zulässigen Redistributables abgleichen. Nur ausdrücklich weitergebbare Dateien mit den erforderlichen Bedingungen ausliefern. |

Nexus Donation Points sind optional. Für Komponenten mit NC- oder CPML-Bedingungen ist eine Vergütung rechtlich gesondert zu prüfen. Bis zur Klärung den Upload nicht für Donation Points anmelden und keine bezahlte Nutzung zusagen. Auch andere direkte oder indirekte Vergütungen können relevant sein. Ein kostenloser Download kann trotzdem Teil einer kommerziellen Tätigkeit sein.

## Weitere Sprachsysteme

| System | Öffentlicher Nachweis und verbleibende Prüfung |
| --- | --- |
| BlueTTS | [BlueV3 ONNX](https://huggingface.co/notmax123/BlueV3-onnx) nennt MIT. [Blue-Codec](https://huggingface.co/notmax123/blue-codec) nennt OpenRAIL-M. Laut Modellkarte enthalten die deutschen und italienischen Frontends Wiktionary-Lexika unter CC BY-SA. Die lokalen `LICENSES.md` und `LICENSE.OpenRAIL-M` prüfen und den Betreibern der Quellen die erforderliche Namensnennung und Änderungen zuordnen. Laufzeit- und Stimmenhinweise erhalten. |
| Scylla’s Band | [Modellkarte](https://huggingface.co/spybyscript/scyllasband) und lokale `THIRD_PARTY_NOTICES.md` enthalten Apache- bzw. Drittkomponentenhinweise. Modell- und Stimmenherkunft sowie die erhaltenen NOTICE-Dateien mit dem ausgelieferten Stand abgleichen. |
| TinyTTS | [Scicom Tiny-TTS](https://huggingface.co/Scicom-intl/Tiny-TTS) nennt Apache 2.0. Die lokale Ausgabe verwendet ONNX-Exporte. Urheberhinweise und Änderungen mitgeben und die Herkunft der aus Gemini abgeleiteten Stimmen separat bewerten. |
| TinyVoca | [Kartoffel TinyVoca Small](https://huggingface.co/SebastianBodza/Kartoffel-TinyVoca-Small) nennt CC BY 4.0. Die lokale Dokumentation nennt Version 0.6. Den konkreten Export und die Sprecherherkunft mit dieser Version abgleichen, Urheber und Änderungen nennen. |
| Pocket und PocketKokoro | [Kyutai Pocket TTS](https://huggingface.co/kyutai/pocket-tts) und [Pocket-Kokoro-Stimmen](https://huggingface.co/lineofflight/pocket-tts-kokoro-voices) nennen CC BY 4.0. Für die verwendeten Sprecherzustände zusätzlich die ursprünglichen Stimmquellen und Bedingungen dokumentieren. Die abgeleiteten Zustände als solche kennzeichnen. |
| Qwen | [Qwen3-TTS CustomVoice](https://huggingface.co/Qwen/Qwen3-TTS-12Hz-0.6B-CustomVoice) nennt Apache 2.0. Lokal werden konvertierte GGUF- und Codec-Dateien genutzt. Die konkreten Revisionen, Codec-Herkunft und NOTICE-Pflichten abgleichen. |
| Kale / Phony | `Licenses/Source/Kale-Phony/NOTICE.md` nennt MIT für Phony, Apache für weitere Komponenten und CC BY 4.0 für das modifizierte deutsche MFA-Lexikon. Die genannten Urheber, Änderungen und die Lizenzen für alle tatsächlich verwendeten Modell- und Sprachdateien erhalten. [Designed Voices](https://huggingface.co/Fraunhofer-IEM/designed-voices-tts) separat anhand der exportierten Gewichte prüfen. |
| Anna / Kokoro | Die lokale Ausgabe enthält einen deutschen Kokoro-Export und Stimmenzustände. Die genaue Herkunft von Modell und `df_anna.bin` muss noch versions- und dateigenau nachgewiesen werden. Die Lizenz des Programmcodes allein reicht für diesen Nachweis nicht. |

Für alle Einträge mit offenem Versions- oder Stimmnachweis gilt die Einstufung als vorläufig. Die öffentliche Modellkarte ist kein Nachweis einer gesonderten Einwilligung einer realen Stimme.

## Piper und Sprachdaten

Die SHA-256-Werte der 15 lokalen ONNX-Dateien im Ordner `TTS/voices` stehen in [Piper-Modellpruefung-1.0.0.csv](Piper-Modellpruefung-1.0.0.csv). Die Modellkarten der einzelnen Stimmen sind maßgeblich. Eine Lizenz für das Piper-Programm ist keine pauschale Lizenz für alle Stimmen.

* [Kerstin](https://huggingface.co/rhasspy/piper-voices/blob/main/de/de_DE/kerstin/low/MODEL_CARD) und [Thorsten](https://huggingface.co/rhasspy/piper-voices/blob/main/de/de_DE/thorsten/high/MODEL_CARD) nennen für die Datensätze CC0. [Thorsten Emotional](https://huggingface.co/rhasspy/piper-voices/blob/main/de/de_DE/thorsten_emotional/medium/MODEL_CARD) nennt ebenfalls CC0.
* [MLS](https://huggingface.co/rhasspy/piper-voices/blob/main/de/de_DE/mls/medium/MODEL_CARD) nennt CC BY 4.0. Auch bei deaktivierten Sprecher-IDs bleibt die mitgelieferte Modellgewichtsdatei relevant.
* [Eva K](https://huggingface.co/rhasspy/piper-voices/blob/main/de/de_DE/eva_k/x_low/MODEL_CARD) und [Karlsson](https://huggingface.co/rhasspy/piper-voices/blob/main/de/de_DE/karlsson/low/MODEL_CARD) verweisen auf M-AILABS. Die ursprünglichen Datensatzbedingungen und erforderliche Attribution separat prüfen.
* [GLaDOS](https://huggingface.co/systemofapwne/piper-de-glados), [Jarvis](https://huggingface.co/ufozone/piper-de_DE-jarvis-high) und [Miro](https://huggingface.co/OpenVoiceOS/pipertts_de-DE_miro) siehe Vorrangliste. Für die übrigen Modelle einschließlich Audio Book, Lila, DII und MLS Duration fehlt noch der vollständige eindeutige Abgleich mit den ursprünglichen Modellkarten. Kein Freigabestatus allein aus dem Dateinamen.
* eSpeak NG ist im lokalen Quellstand GPL-3.0. Piper ist im übernommenen Quellstand ebenfalls mit GPL-3.0 gekennzeichnet. Die Pflichten für tatsächlich weitergegebene Binärdateien und deren passenden, vollständigen Quellcode einschließlich Änderungen und Build-Hinweisen prüfen. Die enthaltenen zusätzlichen Drittanbieterhinweise beachten.
* SFST trägt im übernommenen Quellverzeichnis GPL-2.0. Die Vereinbarkeit und Bereitstellung des konkreten DWDS/SFST-Builds prüfen. Für die abgeleiteten DWDS-Laufzeitdaten ist eine eigenständige Datenfreigabe nachzuweisen. Der SFST-Quellcode belegt sie nicht.
* UDPipe-Code steht unter MPL 2.0. Bei Änderungen an MPL-Dateien deren Quelltext unter den MPL-Bedingungen zugänglich machen. [UDPipe upstream](https://github.com/ufal/udpipe) unterscheidet Software und Sprachmodelle.

## Paket und Bereitstellung

`Licenses/Distribution/manifest.json` verzeichnet ausgelagerte Lizenzdateien samt Prüfsummen. Viele Texte liegen damit im Repository statt im Paket. Die erforderliche Form der Mitgabe muss pro Lizenz geprüft werden. Ein allgemeiner Nexus-Link ersetzt vorgeschriebene Lizenzkopien oder NOTICE-Dateien nicht automatisch. Der Link auf `v1.0.0` muss nach einem ausdrücklich freigegebenen Release erreichbar sein.

Microsoft-VC-Laufzeiten anhand der [Microsoft-Redistributionsliste](https://learn.microsoft.com/en-us/cpp/windows/redistributing-visual-cpp-files?view=msvc-170) abgleichen. ONNX Runtime, LibTorch, AudioCpp, CrispASR sowie eingebettete Python- und weitere Drittbibliotheken besitzen jeweils eigene Bedingungen. Die lokale Sammlung enthält viele Drittanbietertexte. Die vollständige Zuordnung aller ausgelieferten DLL-Versionen und der Quellcodepflichten bleibt offen.

Für `TTS/Aussprache.json`, `TTS/Aussprache_117_27_001_Modelle.json`, `TTS/Ersatztexte.json` und die linguistischen Daten unter `TTS/119` Herkunft und Nutzungsrechte dokumentieren. Keine Spielassemblies wurden für diese Prüfung als Bestandteil identifiziert. Ob einzelne Texte oder Daten aus dem Spiel übernommen wurden und weitergegeben werden dürfen, ist gesondert nachzuweisen. Keine privaten Daten oder fremden Spielressourcen ohne entsprechende Rechte veröffentlichen.

## Maßgebliche Bedingungen

* [Reverb GGUF Modellkarte](https://huggingface.co/JRufer/Reverb-TTS-GGUF) und [Boson-Lizenz](https://huggingface.co/bosonai/higgs-audio-v2-tokenizer/blob/main/LICENSE)
* [Meta Llama 3 Lizenz](https://llama.meta.com/llama3/license/) und [Nutzungsrichtlinie](https://llama.meta.com/llama3/use-policy)
* [Coqui Public Model License](https://huggingface.co/tts-hub/XTTS-v2/blob/5810ab17a612e0b13fd5838885a4eb81621d84ec/LICENSE.txt)
* [CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), [CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/) und [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/)
* [CUDA 12.6.3 EULA](https://docs.nvidia.com/cuda/archive/12.6.3/eula/index.html) und [cuDNN EULA](https://docs.nvidia.com/deeplearning/cudnn/latest/reference/eula.html)
* [Nexus Donation Points Regeln](https://help.nexusmods.com/article/68-donation-points-system-terms-of-service)

## Nächster konkreter Schritt

Die Rechtebelege der Rechteinhaber mit den offenen Positionen abgleichen. Anschließend fehlende Hinweise und Lizenzkopien mitgeben oder ungeklärte Dateien aus dem Veröffentlichungspaket entfernen. Danach Paket, Quellen und Lizenzlinks erneut prüfen. Eine Änderung am installierten Spiel oder eine Veröffentlichung ist dafür noch nicht erfolgt.
