# Lokaler Integrationsstand für 0.9.6

Der Entwicklungsstand schließt MMS aus. 453 zusätzliche technische Profil-IDs ergänzen 249 bestehende IDs. Die Profilanzahl lässt keine sichere Aussage über die Anzahl verschiedener Personen zu. Sprachstile und Emotionen erhöhen diese Zahl nicht.

| Paket | Profile | Laufzeit |
|---|---:|---|
| TinyVoca 0.6 | 73 | LibTorch CPU, acht Ausdrucksvarianten einschließlich neutral |
| XTTS v2 | 58 | LibTorch CPU, deutsche Textzerlegung und 24-kHz-Ausgabe |
| Bark | 10 | Vulkan, F16, vorgegebene deutsche Sprachprofile |
| Voxtral | 2 | Vulkan, de_female und de_male |
| ZONOS3 Mini | 2 | Vulkan, Liesel und Wolfgang |
| Parler | 4 | Vulkan, deutsche Namensvorgaben |
| KugelAudio | 2 | Vulkan, default und clear |
| Reverb | 2 | audio.cpp, deutsche Standardstimmen |
| MOSS | 125 | Vulkan, getrennte Adapter und Referenzcodes |
| Humaneness | 30 | Vulkan, getrennte Adapter ohne Referenzaudio |
| CSS10 | 1 | EveryVoice, TorchScript CPU mit HiFi-GAN |
| Phonon | 1 | Deutsche Standardstimme, ONNX Runtime und LiteRT, 24 kHz |
| Kani | 1 | Bert, quantisiertes LFM2 mit NanoCodec über ONNX |
| Kartoffel-Orpheus Natural | 19 | Vulkan, Q8_0 und SNAC |
| Kartoffel-Orpheus Synthetic | 4 | Vulkan, Q8_0 und SNAC |
| Qwen3 CustomVoice | 9 | Vulkan, deutsche Sprachvorgabe |
| Pocket mit Kokoro-Profilen | 37 | ONNX, eigene neuere deutsche Gewichte |
| Pocket | 26 | ONNX, deutsche Sprachzustände |
| Tiny-TTS | 21 | ONNX, experimenteller Vocoder und 256 auswählbare Stile plus Standard |
| Supertonic 3 | 10 | Sherpa |
| Kale Nano | 4 | LibTorch CPU |
| AkinVox | 3 | LibTorch CPU, deutscher Adapter |
| Canora | 0 | Entfernt, zuvor 2 ONNX-Stimmen |
| M-AILABS | 2 | ONNX |
| Victoria, Anna, Kantodel, MIO | 4 | Sherpa, ONNX und Piper |

Der neuere deutsche Pocket-Export stammt aus lineofflight/pocket-tts-onnx, Revision ce39866d523c9267070bfbd6a76f6a9d2ae66be5. Die beiden Pocket-Pakete dürfen nicht dieselben Modellgewichte verwenden.

## Prüfung

Release-Build der Mod mit null Fehlern und zwei bekannten Referenzwarnungen. Der C++-Build meldete Konvertierungswarnungen in LibTorch-Headern. Das eigenständige C#-Prüfprogramm verwendete NativeTtsService.FetchAsync und die installierten Paketverzeichnisse. Im ersten vollständigen Lauf wurden 143 Profile bei Tempo 1,5 geprüft. Im Erweiterungslauf waren es 40 Profile bei Tempo 1,0. Beide Läufe enthielten zusätzlich Thorsten und MLS 002. Für alle Anfragen kamen WAV-Daten mit Nutzsignal und der angefragten Profilkennung zurück. Der reguläre Ersatzsprecher war für diese Vorschauanfragen abgeschaltet.

Der frühere Test der lokal installierten DLL erfasste bei Tempo 0,6 je ein Profil aus den 14 Zusatzpaketen sowie Thorsten und MLS 002. Ergebnis waren 16 erfolgreiche WAV-Ausgaben. Die vorhandenen JSON-Dateien für Profile und Charakterzuweisungen sowie Settings.xml blieben bytegleich mit der Sicherung.

Kein In-Game-Test, keine Abnahme von Stimmqualität, Artikulation, emotionaler Wirkung oder stabiler Echtzeit. Einzelne Synthesen benötigen mehrere Sekunden. Die Testzeiten umfassen gegebenenfalls das erstmalige Laden. Bei Victoria bleibt eine Warnung zum Lautzeichen U+0327. Das Auswahlmenü und native Prozessstarts unter Unity müssen im Spiel geprüft werden. Keine automatische Emotionserkennung.

## Erweiterung um vier lokale Pakete

Die Prüfungen liefen mit kurzen deutschen Texten, Tempo 1,0 und ausgeschaltetem Ersatzsprecher. 58 XTTS-, 19 Orpheus-Natural-, vier Orpheus-Synthetic- und acht Qwen3-Profile lieferten in den Erst- oder Nachtests WAV-Daten mit 24 kHz. Für XTTS lautete der Satz „Der Wind weht über die Brücke.“, für die GPU-Modelle „Willkommen an Bord!“. Die unterschiedlichen Texte und Ladezeiten schränken den Vergleich ein.

Baldur Sanjin erreichte zunächst kein Endsignal. Ein zweiter Syntheseversuch im XTTS-Prozess war erfolgreich. Bei Sophia, Anne und Uncle Fu hatte die Audioausgabe die jeweilige Obergrenze erreicht. Die Worker verwerfen solche Ausgaben jetzt und versuchen die Synthese mit einem anderen Zufallsstart. Die Nachtests blieben unter der Grenze. Sophia bleibt auffällig mit 35,8 Sekunden Rechenzeit und knapp zwölf Sekunden Audio für drei Wörter. Vor einer Verwendung im Spiel ist eine Hörprüfung sinnvoll. Die beiden CPU-Versuche für Orpheus wurden wegen langer Laufzeit abgebrochen. Die installierten GPU-Pakete wurden mit Vulkan auf einer RTX 4060 getestet.

Die Menülogik für die Paketwahl wurde für alle 272 Zusatzprofile in beide Richtungen getestet. Mit den bisherigen 249 IDs ergeben sich 521 eindeutige technische Profil-IDs. Keine Höranalyse und kein Start des Spiels. Mod-Version unverändert bei 0.9.6.

Der abschließende Wechseltest mit der installierten DLL und Tempo 1,15 lieferte sechs erfolgreiche Ausgaben für Aaron Dreschner, Marie, Emma, Aiden, Thorsten und MLS 002. Settings.xml und Charakterstimmen.json blieben bytegleich mit den Sicherungen. Die vier neuen Paketverzeichnisse wurden mit den Build-Dateien per SHA-256 abgeglichen. Die lokale Installation dieser Pakete benötigt zusammen 9,32 GB.

## Erweiterung um 22 Profile

Die Mod hat für die zehn Bark-Profile jeweils einen kürzeren Testsatz mit 24 kHz erzeugt. Der längere Ersttest hatte bei neun Profilen die Grenze des Grobdecoders erreicht. Die neue Textaufteilung begrenzt Abschnitte auf 28 Zeichen und teilt bei Erreichen der Kontextgrenze erneut. Eine längere Vorschau mit Bark 0 bei Tempo 1,15 brauchte rund 54 Sekunden. Die Rechenzeit schränkt den Einsatz in Dialogen ein.

Voxtral, KugelAudio und Reverb lieferten je zwei Ausgaben mit 24 kHz. Bei Parler und ZONOS3 waren es vier und zwei Ausgaben mit 44,1 kHz. Im installierten Wechseltest mit Bark, Voxtral, ZONOS3, Parler, KugelAudio und den beiden bisherigen Kontrollstimmen wurden alle sieben Anfragen beantwortet. Reverb wurde anschließend separat über den Sprachdienst geprüft.

## Erweiterung um 158 technische Profile

CSS10, Kani Bert und Qwen Sohee lieferten über die installierte Mod-DLL bei Tempo 1,5 WAV-Daten mit den angeforderten Profilkennungen. Die gemessenen Zeiten einschließlich Modellstart betrugen 4,4, 11,2 und 13,2 Sekunden. Sohee bleibt wegen der möglichen Überschneidung mit MIO als technische Variante gekennzeichnet. Kani Thorsten wurde nicht zusätzlich aufgenommen.

## Abschluss der 181 Profile

Nach der Freigabe auf Hugging Face wurden die acht deutschen Phonon-Dateien anhand der veröffentlichten SHA-256-Prüfliste validiert. Der lokale Export benötigt einschließlich Laufzeitbibliotheken rund 226 MB. Der Release-Build 0.9.6 ergab null Fehler und zwei bekannte Warnungen. Der Test der installierten DLL erreichte 29 Paketgruppen. Phonon, Thorsten und MLS 002 antworteten beim Wechseltest mit der angeforderten Profilkennung. Einstellungen und Charakterzuweisungen blieben bytegleich.

Alle 181 Profile sind lokal eingebunden. Die MOSS-Profile mediathek_0125, mediathek_0218 und mediathek_0489 lieferten nach der Ergänzung eines zweiten Syntheseversuchs mit Zeitvorgabe ebenfalls Audiodaten. Für 702 installierte Profile liegen 702 WAV-Dateien mit verschiedenen PCM-Prüfsummen vor. Probe 702 wurde mit aktiver Sprachverarbeitung 119 bei Tempo 1,5 in 3,853 Sekunden erzeugt und dauert 2,747 Sekunden. Der Test erfasst die Synthese vor dem Unity-Mixer. Als Nächstes folgen die Hörbewertung und ein Spieltest mit längeren Dialogen und Paketwechseln. Die Weitergabe der Pakete wurde nicht freigegeben.

Die bereitgestellten MOSS-Referenzaufnahmen sind für die Synthese erforderlich. Die Adapter bleiben vom Basismodell getrennt. Humaneness benötigt die Gewichte des Hauptmodells und keine zusätzliche Referenzaufnahme.

## Zählung der Thorsten-Stimme

Für die Stimmenzählung zählt de_DE-thorsten-high als eine Stimme. Die acht Einträge von de_DE-thorsten_emotional-medium stehen in ihrem Feld emotion_variants und zählen als Ausdrucksvarianten derselben Stimmenfamilie. Das separate Piper-Modell bleibt als Laufzeitdatei erforderlich. Die Varianten sind belustigt, wütend, angewidert, betrunken, neutral, schläfrig, überrascht und flüsternd.

Die aktuelle Sprachprüfung führt Thorsten einmal. Die Zählung der technischen Profile ist keine Garantie für unterschiedliche Sprecheridentitäten über alle Modelle hinweg.
