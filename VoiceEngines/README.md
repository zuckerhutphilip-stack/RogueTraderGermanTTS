# Zusätzliche Sprachsysteme für Windows x64

Die Zusatzpakete sind optional. Die bisherige Piper-Installation bleibt erforderlich. Die Erweiterung ändert die Mod-Version nicht. Modellgewichte und externe Laufzeiten gehören nicht in diesen Quellcodeordner.

## Benutzung

Im UnityModManager unter „Zusätzliche Stimmen“ ein Profil wählen und „Probehören“ anklicken. Die Vorschau unterbricht laufende Sprache. „Als Erzähler verwenden“ speichert das Profil. „Standard wiederherstellen“ schaltet auf den bisherigen Erzähler zurück. Die Ausdrucksauswahl betrifft ausschließlich die Vorschau. Die Mod leitet keine Emotionen aus Dialogen ab. „Vorheriges Paket“ und „Nächstes Paket“ springen zum ersten Profil der jeweiligen Gruppe. XTTS v2 enthält 58 Namen ohne verifizierte Geschlechtszuordnung. Orpheus Natural und Synthetic sind experimentell. Sie benötigen Vulkan und genügend freien Grafikspeicher neben dem laufenden Spiel. Die Mod gibt das jeweils andere Orpheus-Modell vor einem Wechsel frei.

Die automatische Vergabe zusätzlicher Stimmen ist anfangs ausgeschaltet. Ist sie aktiv, stehen bei der allgemeinen Vergabe nur Profile mit passendem Geschlecht zur Auswahl. Unbekannte Zuordnungen bleiben als solche gekennzeichnet. Die festen Rollen und der Spieler behalten ihre bisherigen Regeln. Bereits eingetragene Zusatzprofile in Charakterstimmen.json bleiben gültig. Als ungültig erkannte Pakete werden beim Laden übersprungen. Bei einem Synthesefehler im normalen Spiel versucht die Mod den Standarderzähler. Bei der Vorschau wird der Fehler gemeldet, damit ein ausgefallenes Profil erkennbar bleibt.

## Aufbau

Jedes Paket besitzt ein eigenes Verzeichnis unter TTS/Engines mit profiles.json. Der C#-Code legt die ausführbaren Programme fest. Modellnamen aus JSON können keine beliebigen Programme wählen. Mio TTS wurde nach der Hörprüfung entfernt.

Die anderen Engines laufen als lokale Windows-Prozesse mit getrennten Bibliotheken. Das vermeidet Kollisionen zwischen den verwendeten ONNX- und eSpeak-Versionen. Der Mod-Cache hält die Prozesse bis zur Verdrängung oder zum Herunterfahren offen. Die Kommunikation erfolgt über anonyme Pipes ohne Netzwerk. Worker.h beschreibt das Protokoll. Ein Auftrag enthält Sprecher-ID, Stil-ID, Tempo, UTF-8-Länge und Text. Eine Antwort enthält Abtastrate, Sampleanzahl und mono Float32. Das Zeitlimit je Abschnitt liegt bei 30 Sekunden, für XTTS bei 60 und für Orpheus bei 90 Sekunden. Lange Texte werden vorab unterteilt. Bei Abbruch wird der laufende Worker beendet. Einige Systeme erhalten eine nachgeschaltete Tempoanpassung per Überlappungsaddition.

## Lokaler Entwicklungsbuild

Die Beispiele setzen das vorhandene, separat verwaltete Verzeichnis mit Modellgewichten und Werkzeugen voraus. Die Python-Skripte werden nur für den Export verwendet. Das Spiel benötigt kein Python. Die Exportwerkzeuge sind kein vollständiger Downloader und kein Installer.

- C# mit dem vorhandenen Mod-Projekt im Release-Modus bauen. Für die C++-Programme werden MSVC 2022 x64 und C++17 benötigt.
- build.cmd, ort.cmd und kale.cmd erhalten das Arbeitsverzeichnis als erstes Argument. Die Programme landen dort in Workers. Verwendet werden die vorhandenen Sherpa-Pakete unter libs und legacy, LibTorch unter torchcpu sowie Microsoft.ML.OnnxRuntime 1.32.0 aus dem lokalen NuGet-Cache.
- Für TinyVoca wird der lokale TorchScript-Export tiny6.pt aus Version 0.6 verwendet. Der bestehende Export verwendet dynamische Längen, Sprecher und Ausdruck. Das Frontend im Spiel nutzt eSpeak und die Symboltabelle des Modells. Das vollständige Dizione-Frontend wurde nicht portiert.
- export_kale.py benötigt die Quellen aus Fraunhofer-IEM/designed-voices-tts, Revision 24bc402df7fdb29adb07e27e4f707edd523788dc, mit vendor/kale und vendor/kokoro unter KaleVendor. export_akin.py verwendet die Quellen aus akinvox/kokoro-multispeaker, Revision 393fc10dd3dc7d48435c3bed57e9d51455bdc38b, unter Akin. Der Export sichert native_models.py und erhält die Längen der LSTM-Sequenzen als Tensoren. Die ursprünglichen Gewichte werden nicht überschrieben.
- stage.py erhält das Arbeitsverzeichnis und einen neuen Zielordner. Danach stage_ort.py, stage_kale.py, stage_akin.py, stage_tinytts.py und stage_pocket.py mit denselben Argumenten aufrufen. Ein zweiter Aufruf von stage_pocket.py mit drittem Argument kokoro erzeugt das getrennte Pocket-Kokoro-Paket. Die jüngere Modellrevision verwendet FP32 für Flow und Decoder, trotz der gemeinsamen Dateinamen.
- Smoke.cs.txt ist ein eigenständiges C#-Prüfprogramm für die kompilierte Mod-DLL. Es benötigt Repository, TTS-Verzeichnis, Managed-Verzeichnis des Spiels, DLL-Pfad, optional all, extra, xtts, orpheus, qwen oder eine Profil-ID und die Geschwindigkeit. Es verwendet den tatsächlichen Dienst, die Warteschlange und die WAV-Ausgabe. Es prüft weder Unity-Oberfläche noch Lautsprecherwiedergabe.

### XTTS v2

Der lokale Export verwendet tts-hub/XTTS-v2 in Revision 345b56f6fbe25cca7103f7f34e471b8fe8e4945f. Im Arbeitsverzeichnis liegen model.pth, vocab.json, config.json und LICENSE.txt unter Rest/23, die Sprecherdatei unter Kennungen/23_speakers_xtts.pth und die Modellmetadaten einschließlich LFS-Prüfsummen unter Checks23.json. Python mit PyTorch 2.8 CPU und tokenizers wird nur für die Vorbereitung verwendet.

1. export_xtts.py mit dem Arbeitsverzeichnis aufrufen. Das Skript überprüft beide Gewichtsdateien und exportiert das Modell mit dynamisch quantisierten Transformer-Projektionen.
2. xtts.cmd mit dem Arbeitsverzeichnis aufrufen. LibTorch liegt unter torchcpu/torch.
3. stage_xtts.py mit Arbeitsverzeichnis und Paketwurzel aufrufen. Es prüft sieben deutsche Texte gegen den Original-Tokenizer und erzeugt Engines/xtts. Die Gewichtelizenz liegt im Paket.
4. Bei fehlendem Endsignal wird die Synthese für denselben Sprecher einmal mit geändertem Zufallsstart wiederholt. Eine Qualitätsprüfung der quantisierten Ausgabe steht aus.

### Kartoffel-Orpheus

Die lokalen Q8_0-Modelle stammen aus cstr/kartoffel-orpheus-3b-german-natural-GGUF (36eca4d9d6834b36c09be5254864ea5905fcd60f) und cstr/kartoffel-orpheus-3b-german-synthetic-GGUF (2e17c69ca8bf1521f56b1d395f654aad6c5c8250). Der Audiodecoder stammt aus cstr/snac-24khz-GGUF (23441bacb71a70ad8962262e1ad7fae482d3c296).

1. Die Dateien unter Rest/177, Rest/255 und Rest/1499 ablegen. Die zugehörigen Metadaten mit SHA-256 stehen in Checks177.json, Checks255.json und ChecksSNAC.json.
2. Aus CrispStrobe/CrispASR v0.8.61 den Header src/orpheus.h ins Arbeitsverzeichnis legen und libcrispasr-windows-x86_64-vulkan.tar.gz unter Vulkan entpacken.
3. orpheus.cmd mit Arbeitsverzeichnis und zweitem Argument vulkan aufrufen. Danach stage_orpheus.py mit Arbeitsverzeichnis und Paketwurzel aufrufen. Die Mod startet ausschließlich OrpheusVk.exe. Für beide Varianten wird der Sprecher über den Namen im Modell ausgewählt. Die erweiterten Emotionspräfixe der synthetischen Variante sind noch offen.

### Qwen3 CustomVoice

Die Konvertierung cstr/qwen3-tts-0.6b-customvoice-GGUF (29094dcb46f19b0898616aa9aeb876aa9aa6e086) liegt unter Rest/43. Der Codec cstr/qwen3-tts-tokenizer-12hz-GGUF (344e279551177654762e5c7d39e217834325f222) liegt unter Rest/1500. Die Metadaten liegen in Checks43.json und ChecksQCodec.json. Verwendet werden die gleiche Vulkan-Bibliothek wie bei Orpheus und der zugehörige Header src/qwen3_tts.h im Arbeitsverzeichnis. qwen.cmd mit dem Arbeitsverzeichnis aufrufen, danach stage_qwen.py mit Arbeitsverzeichnis und Paketwurzel. Für MSVC 14.44 enthält der Worker zwei lokale Hilfsfunktionen für die neuere Bibliothek.

Qwen3 verwendet die Sprachvorgabe German. Sohee ist ein zusätzliches technisches Profil mit möglicher Überschneidung zu MIO. Bei einem Wechsel zwischen Orpheus und Qwen3 wird das vorherige GPU-Modell freigegeben.

### Bark, Voxtral, ZONOS3 Mini, Parler und KugelAudio

Alle fünf Windows-Programme verwenden die Vulkan-Bibliotheken von CrispASR v0.8.61 und die gleichnamigen C-Header aus src (bark_tts.h, voxtral_tts.h, zonos3_tts.h, parler_tts.h, kugelaudio.h). Die mitgelieferten Build-Dateien bark_voxtral.cmd, zonos.cmd, parler.cmd und kugel.cmd erhalten das Arbeitsverzeichnis als Argument. MSVC 14.44 benötigt die beiden lokalen Kompatibilitätsheader. Zur Laufzeit werden keine Python-Pakete benötigt.

| Paket | Modell und Revision | Eingabeverzeichnis |
|---|---|---|
| Bark | cstr/bark-small-GGUF F16, 04321dc14108ac2f0d8ecc1e222dc364fc3f0e96 | Rest/229 |
| Voxtral | cstr/voxtral-4b-tts-GGUF Q4_K, aec6a93fb3a1dcb6c71ead7132ecc97a0a42cfa6 | Rest/136 |
| ZONOS3 | Zyphra/ZONOS3-Mini, 8843977b1f3340c2bd8d7082692809ad5189e33c | Rest/11/gguf |
| Parler | parler-tts/parler-tts-mini-multilingual-v1.1, 11b27d57855dec1ce0914ba1f12363bf2ea75ba3 | Rest/64 |
| KugelAudio | cstr/kugelaudio-0-open-GGUF Q4_K, 0ebed1eec52bae4a27fd76874c0817b994203a1f | Rest/61 |

Für jedes Eingabeverzeichnis die Hugging-Face-Metadaten mit LFS-Prüfsummen als ChecksNUMMER.json ablegen. Dann die folgenden Vorbereitungen durchführen.

- prepare_bark.py erhält das Arbeitsverzeichnis. Es verpackt die drei Arrays je Stimme aus suno/bark (70a8a7d34168586dc5d028fa9666aceade177992) unter Rest/58. Die Mod unterteilt Bark-Texte in Abschnitte mit maximal 28 Zeichen. Bei ausgeschöpftem Decoder-Kontext versucht der Prozess eine weitere Teilung an Wortgrenzen.
- ZONOS3 verwendet backbone-ptq.gguf, zac-keep2.gguf und die deutschen Embeddings unter voices/German.
- export_parler.py erhält das Arbeitsverzeichnis. Benötigt werden convert-parler-to-gguf.py und _speaker_identity_arg.py aus derselben CrispASR-Version, gguf 0.19, PyTorch, safetensors, huggingface_hub und sentencepiece. Der T5-Tokenizer von google/flan-t5-large liegt unter Rest/64/description_tokenizer/spiece.model (SHA-256 d60acb128cf7b7f2536e8f38a5b18a05535c9e14c7a355904270e15b0945ea86). Die Namensvorgaben beeinflussen die Synthese. Eine konstante Sprecheridentität ist damit nicht garantiert.
- Für KugelAudio mit convert-kugelaudio-voice-to-gguf.py die beiden mitgelieferten Stimmen aus kugelaudio/kugelaudio-0-open (55a171ae0208a57fa8853209989e8c0d95572e89) per --voice-pt, --name und --output nach Workers/default.gguf und Workers/clear.gguf umwandeln.

stage_presets.py erhält Arbeitsverzeichnis, Paketwurzel und jeweils einen Paketnamen (bark, voxtral, zonos, parler kugel oder reverb). Der Smoke-Test unterstützt presets für alle 22 Profile und switches für den Modellwechsel. check_adapters.py erstellt getrennt davon eine Bestandsliste der MOSS- und Humaneness-Adapter aus den lokalen Metadaten. Diese Liste aktiviert keine Stimmen.

### Reverb und Hörproben

Reverb verwendet JRufer/Reverb-TTS-GGUF, Revision 180f437fe7970f1cb2a5e09bea4c168ee67899e0, Q8_0 unter Rest/40 und Checks40.json. Die Windows-x64-Vulkan-Bibliothek von audio.cpp v0.9.8-mr3-acemusic liegt unter AudioCpp181 mit include und libs. reverb.cmd mit Arbeitsverzeichnis aufrufen, danach stage_presets.py mit Paketnamen reverb.

Audition.cs.txt ist ein eigenständiges Prüfprogramm für den Mod-Sprachdienst. Argumente sind Repository, TTS-Verzeichnis, Managed-Verzeichnis, DLL, Audio-Ausgabeordner und UTF-8-TSV mit Nummer und Profil-ID. Verwendet werden die automatische Sprachverarbeitung, Tempo 1,5 und neutrale Vorschau. Die Vorbereitung muss erfolgreich abgeschlossen sein. Ein Ersatzsprecher ist ausgeschlossen. Die WAV-Dateien bilden die Ausgabe vor dem Unity-Mixer ab. make_audition.py liest die TSV-Dateien und den Unterordner Audio im ersten Argument, prüft die Profile gegen das TTS-Verzeichnis im zweiten Argument und erstellt Stimmenvergleich.html sowie Pruefliste.csv.

## Grenzen

### Phonon

Nach autorisiertem Download des deutschen Ordners aus gradium/phonon-40m-compute-flow, Revision a93c351ef162f9177b2922dae8c605a08444ddd2, zuerst phonon.cmd mit dem Arbeitsverzeichnis aufrufen. Danach export_phonon.py mit dem Arbeitsverzeichnis und dem deutschen Quellordner ausführen. Der Export erwartet PyTorch CPU 2.8, GGUF, ONNX, ONNX Runtime, NumPy und SentencePiece sowie ai-edge-litert 2.5.0 unter PhononTools und das NuGet-Paket Microsoft.ML.OnnxRuntime 1.32.0. Er prüft die acht Eingabedateien, exportiert den Transformer und vergleicht zwei Sequenzlängen mit der PyTorch-Implementierung. Die beiden Referenzdateien können im Unterordner assets oder neben den Modelldateien liegen. PocketCommon.h teilt die Tokenisierung und ONNX-Hilfsfunktionen mit Pocket. Phonon verwendet den Byte-Offset 404. Die installierte Laufzeit benötigt kein Python. Quellen und Lizenzhinweise stehen in Phonon-NOTICE.txt.

### CSS10 und Kani

css.cmd kompiliert CssVoice.cpp gegen LibTorch CPU. export_css.py erhält das Arbeitsverzeichnis. Es prüft die Prüfsummen der beiden EveryVoice-CSS10-German-Checkpoints unter Rest/1490 anhand von Checks1490.json. Der Export übernimmt das Zeicheninventar aus dem Checkpoint und vergleicht zwei dynamische Längen vor und nach dem Tracing. Für die DLLs wird ein bereits vorbereitetes Kale-Paket benötigt.

kani.cmd kompiliert KaniVoice.cpp mit LibTorch und ONNX Runtime 1.32.0. export_kani.py erhält das Arbeitsverzeichnis mit Rest/464, Checks464.json, KaniSources/decoder.onnx und KaniSources/codec.json. Die Quelldateien stammen aus nineninesix/kani-tts-400m-de und NeuralCodecs/nemo-nano-codec-22khz-0.6kbps-12.5fps-ONNX. Nach dem CSS-Paket das Kani-Paket erzeugen und Workers/KaniVoice.exe nach Sprachpakete1/Engines/kani kopieren. Die vereinfachte Tokenisierung ist auf deutsche Dialogtexte ausgelegt.

### MOSS und Humaneness

moss.cmd baut den Vulkan-Worker mit den lokalen CrispASR-Quellen und Bibliotheken der Version 0.8.61. moss_prompt.py erzeugt die Variante der Prompt-Vorlage mit variabler Zeitvorgabe. export_moss.py erwartet Arbeitsverzeichnis, Paketname und Teilaufgabe. Mit model das Basismodell konvertieren, mit adapters 0 125 für MOSS oder adapters 0 30 für Humaneness die separaten Projektionen erzeugen. stage kopiert Programm und Bibliotheken. Das passende Decoder-GGUF als codec.gguf bereitstellen. Für MOSS zusätzlich mit ref die Referenzen konvertieren und mit MossVoice.exe --encode sowie list.txt über die Standardeingabe im Referenzverzeichnis verarbeiten. Dort muss encoder.gguf liegen. Zum Schluss mit profiles die Profilzuordnung erzeugen.

Die akustische Qualität, Stabilität in Unity, Langzeit-RAM-Nutzung und Latenz bei langen Dialogen müssen separat geprüft werden. Tiny-TTS verwendet eine experimentelle Audiorekonstruktion. Die deutsche Lautzuordnung ist für mehrere Modelle angenähert. Für Victoria gibt es eine Warnung zum Zeichen U+0327. Die 37 Pocket-Kokoro-Zustände benötigen den neueren deutschen lineofflight-Export. Die Profile sind technische Sprecherkennungen. Unterschiede der Sprecheridentität über Modellfamilien hinweg sind nicht garantiert.

Es wurde keine Freigabe zur Weitergabe von Gewichten, Daten oder Fremdbibliotheken erteilt. Die Pakete sind ausschließlich für den lokalen Entwicklungstest vorbereitet. Vor öffentlicher Verteilung sind die jeweiligen Rechte, Lizenzen und Quellcodepflichten separat zu prüfen.

### Lautschrift für zusätzliche Frontends

TinyTTS sowie Anna können einzelne geeignete IPA-Wörter direkt übernehmen. Die übrigen externen Systeme erhalten die ausgeschriebenen, normalisierten Wörter. Mehrwort- und fremdsprachige Markierungen bleiben bei diesen Frontends als Text erhalten. Eine modellübergreifende IPA-Treue ist damit nicht gewährleistet.

Für die IPA-Frontends werden OrtVoice.cpp und TinyTTS.cpp mit der ONNX-Runtime aus ort.cmd gebaut. OrtVoice.exe wird als OrtVoiceIpa.exe, TinyTTS.exe als TinyTTSIpa.exe unter TTS/Engines/IpaRuntime abgelegt. Daneben gehören die zur Build-Version passenden onnxruntime.dll und onnxruntime_providers_shared.dll. Die Sprachmodelle und eSpeak-Daten verbleiben in ihren bisherigen Engine-Verzeichnissen.

### Optionales XTTS-CUDA-Paket

Der CPU-Worker bleibt verfügbar. Ein vollständiges lokales Paket unter
`TTS/Engines/xtts/cuda` aktiviert den CUDA-Worker. Er benötigt einen
NVIDIA-Treiber und mindestens 3 GiB freien CUDA-Speicher beim Start.
Bei einem Start- oder Synthesefehler vor der ersten ausgegebenen Portion
verwendet die Mod für den Rest der Sitzung den CPU-Worker derselben Stimme.
Ein Fehler nach Beginn der Wiedergabe wird protokolliert.

Für den FP16-Export erhält `export_xtts.py` als zweites Argument einen
neuen Zielordner. Der Standardaufruf ohne zweites Argument erzeugt weiterhin
den CPU-Export. `xtts_cuda.cmd` erhält den LibTorch-CUDA-Ordner und den
Build-Zielordner. `stage_xtts_cuda.py` benötigt die Optionen
`--libtorch`, `--worker`, `--model`, `--notices` und `--dest`.
Das Ziel muss neu sein. Die Datei `ready.flag` wird erst nach der
Prüfsummenprüfung geschrieben. `--hardlink` kann Platz auf NTFS sparen.

CUDA-Pakete bleiben lokale Entwicklungsartefakte. Vor einer Verteilung
müssen die Bedingungen sämtlicher CUDA- und Fremdbibliotheken sowie der
Modellgewichte geprüft werden. Der Installer wurde für dieses optionale
Paket noch nicht angepasst.

Die Mod gibt CUDA-Abschnitte während der weiteren Synthese wieder. Der
WAV-Export verwendet dieselben Abschnittsdaten und denselben Pegel. Die
Wiedergabe startet nach dem ersten fertig erzeugten Abschnitt. Bei
CPU-Fallback und den übrigen Engines bleibt die bisherige WAV-Wiedergabe
erhalten. `benchmark_realtime.py`, `benchmark_xtts_cuda.py` und
`benchmark_transcripts.py` dienen der lokalen Prüfung. Die Worterkennung
ist eine automatische Näherung.

### Optionales Parler-CUDA-Paket

`parler_cuda.cmd` erhält den Ordner mit den CrispASR-0.8.61-Headern,
den entpackten offiziellen Windows-CUDA-12.6-Library-Ordner und einen
Build-Zielordner. Der Worker verwendet den optionalen Parler-Cache und
Temperatur 0,6. Vor dem Modellstart prüft er mindestens 3 GiB freien
Grafikspeicher.

`stage_parler_cuda.py` erhält `--lib-root`, `--worker` und `--dest`.
Das Ziel muss neu sein und heißt `TTS/Engines/CrispCuda`. Mit `--hardlink`
können die Bibliotheken auf NTFS gemeinsam genutzt werden. Das Skript
schreibt `parler.ready` erst nach der Prüfsummenprüfung. Die Mod verwendet
den bisherigen Vulkan-Worker, wenn CUDA vor der ersten Ausgabe scheitert.
Bei laufender Wiedergabe wird kein anderer Sprecher eingesetzt.

Das lokale Paket benötigt einen passenden NVIDIA-Treiber. Vor der
Weitergabe sind CUDA- und Modellrechte sowie der Installer gesondert zu
prüfen. Die Benchmarks `benchmark_revisions.py` und
`benchmark_transcripts.py` vergleichen die Ausgaben und die automatische
Worterkennung. Ergebnisse stehen in `REALTIME_STATUS.md`.

### Deutscher Kale-Lautplaner

Die lokale Kale-Anbindung verwendet bei vorhandenem `planner/ready.flag` den
deutschen Phony-/nrmlz-Frontend von Fraunhofer. Zusammenhängende Wörter werden
vor der Synthese in einem Lautplan gehalten. An erkannten Satzzeichen gelten
die Pausenziele aus NativeProsody119 (Komma 150 ms, Doppelpunkt 210 ms,
Semikolon 230 ms, Satzende 240 ms). Bei fehlendem oder fehlerhaftem Planer
bleibt die bisherige eSpeak-Anbindung verfügbar.

`stage_kale_planner.py <neuer-planner-ordner>` lädt die per SHA-256
festgelegten Windows- und Frontend-Dateien. Mit `--source <cache>` können
bereits heruntergeladene Dateien verwendet werden. Die Lizenz- und
Urheberhinweise liegen unter Licenses/Source/Kale-Phony und werden mitkopiert.
Der zusätzliche lokale Node-Laufzeitbestand benötigt rund 110 MB.
Die Installer-Verpackung und Weitergaberechte sind vor Veröffentlichung
gesondert zu prüfen.
Kantodel und Supertonic wurden auf Nutzerwunsch aus der aktiven Mod und der Paketvorbereitung entfernt. Historische Testergebnisse bleiben erhalten.
