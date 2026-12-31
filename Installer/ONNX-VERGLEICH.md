# ONNX-Versuche für Kale und XTTS

## Ergebnis

Kale ließ sich mit den vorhandenen Gewichten exportieren. Der offizielle
Kokoro-Exporter verwendet eine andere Modellstruktur. Für Kale wurde daher
dessen Exportprinzip zusammen mit Kales eigenem ONNX-Audio-Head verwendet.
Die 12 Vergleiche mit 4 Stimmen und 3 Tokenfolgen hatten identische
Samplezahlen. Die RMS-Abweichung lag zwischen etwa 0,0000014 und 0,0000079.

Für XTTS wurden GPT mit KV-Cache und Vocoder getrennt exportiert.
Die Tests verwendeten die vorhandenen FP16-Gewichte und den CPU-Provider.
Vier GPT-Schrittprüfungen zeigten Logit-RMS von etwa 0,00042 bis 0,01023.
Die drei Vocoder-Prüfungen hatten gleiche Samplezahlen und RMS von etwa
0,00019 bis 0,00059. Eine zusammenhängende Synthese für zwei Sprecher
erreichte das Ende des Textes. Sie benötigte 9,32 bzw. 11,80 Sekunden für
4,875 bzw. 6,261 Sekunden Audio. Die Texteingabe bestand aus einer festen
Tokenfolge. Ein umfassender Sprach- und Hörvergleich steht aus.

Die installierte Mod und ihre Laufzeitdateien blieben unverändert. Es wurde
kein ONNX-Modell zur Produktion umgeschaltet. XTTS CPU mit seinen separat
quantisierten Gewichten wurde durch diesen FP16-Test nicht validiert.
GPU-Beschleunigung mit ONNX wurde ebenfalls nicht geprüft. Die vorhandenen
PT-Dateien bleiben bis zur Integration und Abnahme erforderlich.

## Vorgehen und Grenzen

Kales Audio-Head ersetzt komplexe STFT-Rechnung durch reelle Faltungen.
Der Export ersetzt außerdem die Mitgliedschaftsprüfung für die kleinen
Symbolmengen durch einen Tensorvergleich. Als Eingang dient ein expliziter
Rauschvektor, damit Referenz und ONNX denselben Zufallsanteil erhalten.

XTTS nutzt getrennte GPT- und Vocoder-Graphen sowie die vorhandenen
Einbettungen und Sprecherprofile. Die Schleife für die Token-Erzeugung
läuft außerhalb des Graphen. Der Versuch folgt dem Aufbau des
[Streaming-Projekts](https://github.com/sjamthe/XTTSv2-Streaming-ONNX).
Es wurden keine fremden Modellgewichte übernommen. Das dort verlinkte
[Gewichtsrepository](https://huggingface.co/pltobing/XTTSv2-Streaming-ONNX)
ist zugangsbeschränkt und mit CC BY-NC 4.0 gekennzeichnet.

Der [Kokoro-Exporter](https://github.com/hexgrad/kokoro/blob/main/examples/export.py)
war die Vorlage für die Untersuchung. Der erfolgreiche Kale-Export
verwendet die projektspezifischen lokalen Kale-Quellen einschließlich
`KaleVendor/kale/onnx.py`.

## Wiederholung

Die Versuchsskripte liegen unter `VoiceEngines/ExperimentalOnnx`.
Sie benötigen die lokale Python-Umgebung mit PyTorch, ONNX und ONNX Runtime.
Kale benötigt zusätzlich den bisherigen lokalen Quellstand mit
`KaleVendor`, `Kennungen/361_model.safetensors`, `Kennungen/361_config.json`
und den Bibliotheken unter `torchcpu` und `KaleTools`. Die Pfade sind
Argumente der Skripte und werden nicht automatisch heruntergeladen.

```powershell
python VoiceEngines/ExperimentalOnnx/kale_export.py $KaleQuellstand $KaleOnnx
python VoiceEngines/ExperimentalOnnx/kale_validate.py $KaleQuellstand $KaleOnnx
python VoiceEngines/ExperimentalOnnx/xtts_split_export.py gpt $XttsPt $GptOnnx
python VoiceEngines/ExperimentalOnnx/xtts_split_export.py vocoder $XttsPt $VocoderOnnx
python VoiceEngines/ExperimentalOnnx/xtts_gpt_validate.py validate $XttsPt $GptOnnx
python VoiceEngines/ExperimentalOnnx/xtts_vocoder_validate.py voc $XttsPt $VocoderOnnx
python VoiceEngines/ExperimentalOnnx/xtts_pipeline_test.py $XttsPt $GptOnnx $VocoderOnnx $Ausgabeordner
```

Für `$XttsPt` wurde das vorhandene CUDA-FP16-Modell verwendet. Die
Exportdateien benötigen zusammen rund 0,8 GB zusätzlichen Platz. Die
Pipeline-Prüfung schreibt zwei WAV-Dateien in den angegebenen Ordner.

## Nächster Schritt

Kale in einer getrennten Testanbindung laden und mit längeren deutschen
Texten sowie allen Profilen prüfen. Für XTTS zunächst Laufzeit und
Speicherbedarf unter Spielbelastung messen, danach GPU und CPU-INT8
gesondert untersuchen. Erst nach bestandener Abnahme die bisherigen
PT-Anbindungen im Paket ersetzen.
