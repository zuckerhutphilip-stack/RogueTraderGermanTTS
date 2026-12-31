# Rogue Trader German TTS

**Version 1.0.0 · Windows x64**

[Deutsch](#deutsch) | [English](#english)

## Deutsch

Die Mod vertont deutsche Dialoge und unterstützte Äußerungen in Warhammer 40,000: Rogue Trader lokal. Für die Sprachausgabe werden keine Cloud-Dienste oder API-Schlüssel benötigt.

### Funktionen

- Automatische, dauerhafte Stimmenzuordnung für Figuren mit Berücksichtigung von Stimmmerkmalen und einer Qualitätsrangfolge.
- Reverb männlich als Standard für den Erzähler und männlichen Spielercharakter, Reverb weiblich für den weiblichen Spielercharakter.
- 185 aktive Sprecherprofile aus acht lokalen Sprachsystemen: TinyTTS, TinyVoca, Pocket, PocketKokoro, BlueTTS, Kale, Scylla’s Band und Reverb.
- Kontextabhängige Aussprache, grammatische und semantische Verarbeitung, Sprechpausen und unterstützte Ausdrucksvarianten.
- Hintergrundvorbereitung von Dialogen. Spontane Umgebungs-, Kampf- und Bewegungskommentare können separat begrenzt werden und werden erst bei verfügbarer, noch passender Ausgabe abgespielt.
- Dialogschutz unterdrückt störende Hintergrundstimmen und deren Sprechblasen während wichtiger Gespräche.
- Einstellbares Sprechtempo, getrennte Lautstärke- und Häufigkeitsregler, Sprachproben und optionale technische Diagnose.
- **Freie Liebe** erlaubt optional ausgewählte gleichgeschlechtliche Romanzen mit Heinrix beziehungsweise Cassia und passt hinterlegte Textstellen an. Weitere Spielbedingungen bleiben bestehen.

### Installation

Windows x64, das Spiel und ein eingerichteter UnityModManager werden benötigt. Das Spiel vor der Installation beenden und vorhandene Mod-Dateien sichern.

Für die manuelle Installation den Ordner `RogueTraderGermanTTS` aus dem ZIP in das `UnityModManager`-Verzeichnis des Spiels entpacken. Üblicher Pfad

`%USERPROFILE%\AppData\LocalLow\Owlcat Games\Warhammer 40000 Rogue Trader\UnityModManager`

Auf NTFS kann `Restore-Hardlinks.ps1` nach dem Entpacken identische Dateien zusammenführen. Der Installer verwendet dafür ebenfalls die mitgelieferte Prüfliste. Die gemeinsam genutzten Dateien werden vor dem Verknüpfen per SHA-256 verglichen.

Beim Installer müssen die Setup-Datei und alle zugehörigen `.bin`-Dateien im selben Ordner liegen. Vorhandene Einstellungen bleiben erhalten. Die bisherige Stimmenzuordnung wird vor der Aktualisierung gesichert.

### Lizenzen und Hinweise

Lizenztexte befinden sich unter [Licenses/Distribution](https://github.com/zuckerhutphilip-stack/RogueTraderGermanTTS/tree/v1.0.0/Licenses/Distribution). Urheber- und technische Begleithinweise bleiben bei den jeweiligen Komponenten. Die Mod enthält keine Spieldateien des Originalspiels. Der Installer ist nicht digital signiert. Einige Sprachsysteme benötigen viel Arbeitsspeicher oder Grafikspeicher.

## English

The mod provides locally generated German speech for supported dialogue and ambient lines in Warhammer 40,000: Rogue Trader. No cloud service or API key is required.

It includes persistent character voice assignments, pronunciation and linguistic processing, supported expressive variants, dialogue prefetching, separate controls for ambient, combat and movement comments, dialogue protection and the optional Free Love setting.

Windows x64, the game and UnityModManager are required. Close the game and back up the existing mod before installing. Extract the mod folder into the game's `UnityModManager` directory, or keep the installer executable and all its `.bin` files together and run the installer. The optional hardlink restoration reduces disk usage on NTFS.

License texts are available under [Licenses/Distribution](https://github.com/zuckerhutphilip-stack/RogueTraderGermanTTS/tree/v1.0.0/Licenses/Distribution). The installer is unsigned. Hardware requirements vary by voice engine.
