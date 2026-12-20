# Rogue Trader German TTS

**Version:** 0.9.6 – Public Beta / Öffentliche Beta
**Author / Autor:** Zuckerhutphilip
**Game / Spiel:** Warhammer 40,000: Rogue Trader

[Deutsch](#deutsch) | [English](#english)

## Deutsch

### Übersicht

Rogue Trader German TTS bietet eine KI-generierte deutsche Sprachausgabe in Echtzeit. Die Mod verwendet eine lokal ausgeführte, angepasste native Version von Piper 1.8.0. Auch ursprünglich englisch vertonte Dialoge werden auf Deutsch wiedergegeben.

- 249 Sprecherprofile und automatische, dauerhafte Charakterstimmenzuordnung
- Festgelegte Stimmen für 13 Begleiter sowie geschlechtsabhängige Stimmen für den Spielercharakter
- Vertonung von Dialogen, Erzählertexten, Zwischensequenzen, Umgebungsdialogen, Kampf- und Bewegungskommentaren
- Einstellbare Sprechgeschwindigkeit und separate Lautstärkeregler
- Lokale Verarbeitung ohne Cloud-Dienste, API-Schlüssel, Abonnements oder Internetverbindung während des Spiels

### Neuerungen in Version 0.9.6

- Die lokale Sprachanalyse berücksichtigt Satzbau und Kontext bei der Aussprache und setzt Sprechpausen gezielter ein.
- Das optionale technische Sprachprotokoll erfasst Analyse- und Synthesezeiten ohne Dialogtext.
- Die Mod liest Sprachdaten direkt aus JSONL-Dateien. Das frühere Python-Quellpaket entfällt.

### Neuerungen in Version 0.9.5

- Erweiterte Ausspracheverarbeitung mit 88.889 modellspezifischen Zuordnungen für 14 Sprachmodelle.
- Individuelle Aussprachekorrekturen für unterschiedliche Sprachmodelle.
- Aktualisierte Installationstexte für die native TTS-Engine.
- Einzelne Aussprachefehler und leichte Verzögerungen bleiben möglich. Die kontextabhängige Aussprache und grammatische Analyse werden weiterentwickelt.

### Neuerungen in Version 0.9.3

- Native C++-Integration von Piper statt eingebetteter Python-Umgebung und HTTP-TTS-Server.
- ONNX Runtime 1.22.0 und native MLS-Sprachsynthese mit Dauersteuerung.
- RAM-abhängige Modellverwaltung mit automatischer Freigabe nicht benötigter Modelle bei Speicherdruck.
- Priorisierte Synthesewarteschlange und Abbruch nicht mehr benötigter Sprachausgaben.
- Verbesserte Satzverarbeitung, Fehlerbehandlung und reduzierte CPU-Aktivität im Leerlauf.
- Gesamtlautstärke und separate Regler für Dialoge, Zwischensequenzen, Umgebungsdialoge, Kampf und Bewegung (jeweils 0–100 %).
- Überarbeitete Installationspakete ohne Python-Laufzeit.

### Voraussetzungen und Installation

Benötigt werden Windows x64, das Spiel und ein bereits eingerichteter, kompatibler UnityModManager (UMM 0.25.0 wurde verwendet). UnityModManager ist nicht Bestandteil der Mod.

Beende das Spiel vor der Installation.

**Installer (empfohlen, nur auf GitHub):** Entpacke das heruntergeladene Installer-Paket, starte die Setup-Datei und folge den Anweisungen. Prüfe den vorgeschlagenen Mod-Ordner. Der Installer benötigt keine Administratorrechte und ist nicht digital signiert.

**Manuell:** Entpacke den vollständigen Mod-Ordner `RogueTraderGermanTTS` in das UnityModManager-Verzeichnis des Spiels. Der standardmäßig verwendete Pfad lautet:

```text
%USERPROFILE%\AppData\LocalLow\Owlcat Games\Warhammer 40000 Rogue Trader\UnityModManager\RogueTraderGermanTTS
```

`Info.json`, `RogueTraderGermanTTS.dll` und der Ordner `TTS` müssen direkt darin liegen. Starte das Spiel und aktiviere die Mod bei Bedarf in UnityModManager.

### Aktualisierung und Deinstallation

Sichere vor einem Update `Settings.xml` und `TTS\Charakterstimmen.json`, sofern vorhanden. Der Installer ist darauf ausgelegt, diese Dateien zu erhalten. Alte Python-Komponenten werden nicht automatisch entfernt. Bei einem Wechsel von einer Python-basierten Version empfiehlt sich eine saubere Neuinstallation nach Sicherung persönlicher Einstellungen.

Bei einem manuellen Update empfiehlt sich nach der Sicherung ein sauberer Austausch des alten Mod-Ordners. Stelle anschließend die gesicherten Einstellungen und Charakterzuordnungen wieder her. Eine bloße Überkopie kann alte Python-Dateien zurücklassen.

Für die Deinstallation der Installer-Version verwende die Windows-App-Verwaltung. Bei manueller Installation entferne den Mod-Ordner bei geschlossenem Spiel. Sichere persönliche Einstellungen vorher, wenn du sie behalten möchtest.

### Einstellungen

Die Einstellungen sind über UnityModManager erreichbar. Die Gesamtlautstärke und die jeweilige Kategorielautstärke werden miteinander multipliziert. Bei 0 % wird die betreffende Sprachausgabe stummgeschaltet; dies stellt nicht automatisch die englische Originalvertonung wieder her. Die Sprechgeschwindigkeit ist einstellbar. Einstellungen für Zwischensequenzen und Einheitenkommentare sowie eine Rücksetzfunktion sind vorhanden.

### Quellcode und Kompilierung

Das GitHub-Repository dient der Transparenz, technischen Prüfung und Sicherheitsanalyse. Es ist kein eigenständig spielbares Paket. Spielbibliotheken, fertige Binärdateien, Sprachmodelle und die Ersatztextdatenbank sind nicht Bestandteil des Mod-Quellcode-Repositorys. Frühere Versionen bleiben über die Commit-Historie zugänglich.

Voraussetzungen für den C#-Build:

- Windows, .NET SDK 11.0.100 (getestete Version)
- Lokale Spielinstallation und kompatible UnityModManager.dll
- NuGet-Zugriff für die Wiederherstellung der Abhängigkeiten

Das Projekt verwendet .NET Standard 2.1, C# 9.0, NAudio.Core 2.2.1 und NAudio.WinMM 2.2.1.

1. Lade den Quellcode herunter.
2. Ermittle den Managed-Ordner des Spiels: `Warhammer 40,000 Rogue Trader\WH40KRT_Data\Managed`.
3. Passe `GamePath` in `RogueTraderGermanTTS.csproj` an deine Installation an.
4. Lege `UnityModManager.dll` im Unterordner `UnityModManager` des Projekts ab.
5. Führe im Projektordner folgende Befehle aus:

```cmd
dotnet restore RogueTraderGermanTTS.csproj
dotnet build RogueTraderGermanTTS.csproj -c Release -p:Platform=AnyCPU
```

Ausgabe: `bin\Release\netstandard2.1\RogueTraderGermanTTS.dll`.

Der C#-Build war erfolgreich mit zwei bekannten Assembly-Versionskonfliktwarnungen (System.Net.Http und System.IO.Compression). Eine binäridentische Reproduktion wurde nicht überprüft.

Die native Laufzeit verwendet Piper 1.8.0, ONNX Runtime 1.22.0, eSpeak NG und Microsoft Visual C++-Laufzeitbibliotheken. Die Quellen für Piper, eSpeak NG, DWDS/SFST und UDPipe sowie Build-Anleitungen liegen im GitHub-Repository unter `Licenses\Source`. Für die native Kompilierung werden Visual Studio 2022 Build Tools, CMake 3.26 oder neuer, Git und ein Windows SDK benötigt. Ein erneuter Build allein aus dieser Beilage wurde nicht durchgeführt.

### Installer erstellen

Verwendet wird Inno Setup 7.1.1. Das Skript `Setup.iss` benötigt einen vollständigen Distributionsordner gemäß seiner `SourceFolder`-Definition, einschließlich Mod-DLL, nativer Laufzeit, Sprachmodellen, Konfigurationen und Lizenzbeilage. Öffne das Skript in Inno Setup und kompiliere es.

### Datenschutz und Sicherheit

Die Sprachsynthese erfolgt innerhalb des Spielprozesses. Es wird kein Python-Prozess und kein lokaler HTTP-TTS-Server benötigt. Es erfolgen keine automatischen Downloads während des Spiels. Konfigurationen und Diagnoseprotokolle werden lokal gespeichert.

### Entwicklungsstand

Version 0.9.6 ist eine öffentliche Beta. Die integrierten Aussprachedaten wurden auf dem Entwicklungsrechner im Spiel getestet. Eine vollständige akustische Prüfung aller Zuordnungen sowie ein erneuter Installationstest des finalen Installers wurden nicht durchgeführt. Aussprachefehler, unpassende Stimmen, überlappende Sprachausgaben und weitere Einschränkungen sind möglich. Eine umfassende Kompatibilitätsprüfung auf anderen Rechnern oder Betriebssystemen wurde nicht durchgeführt. Emotionale Sprecherprofile werden noch nicht automatisch anhand des Dialogkontexts ausgewählt.

Die Mod ist kostenlos. Fehlerberichte und konstruktives Feedback sind willkommen.

## English

### Overview

Rogue Trader German TTS provides real-time AI-generated German voice acting using a locally executed, modified native version of Piper 1.8.0. Originally English-voiced dialogue is also replaced with German speech.

- 249 speaker profiles and automatic persistent character voice assignments
- Fixed voices for 13 companions and gender-based player character voices
- Voice acting for dialogue, narration, cutscenes, ambient dialogue, combat and movement comments
- Adjustable speech speed and separate volume controls
- No cloud services, API keys, subscriptions or internet connection required during gameplay

### What's new in version 0.9.6

- Local speech analysis uses syntax and context to guide pronunciation and pause placement.
- Optional diagnostics record analysis and synthesis times without dialogue text.
- Language data is read directly from JSONL files. The legacy Python source package has been removed.

### What's new in version 0.9.5

- Expanded pronunciation processing with 88,889 model-specific mappings across 14 voice models.
- Individual pronunciation corrections tailored to different voice models.
- Updated installer messages for the native TTS engine.
- Individual pronunciation errors and slight playback delays remain possible. Context-dependent pronunciation and grammatical analysis are still under development.

### What's new in version 0.9.3

- Native C++ Piper integration replaces the embedded Python environment and HTTP TTS server.
- ONNX Runtime 1.22.0 and native duration-controlled MLS synthesis.
- RAM-dependent model management with automatic eviction of unnecessary models under memory pressure.
- Prioritized synthesis queue and cancellation of obsolete speech requests.
- Improved sentence processing, error handling and reduced idle CPU activity.
- Master volume and separate dialogue, cutscene, ambient, combat and movement volume controls (0–100% each).
- Updated installation packages without a Python runtime.

### Requirements and installation

Windows x64, the game and an already configured compatible UnityModManager are required (UMM 0.25.0 was used). UnityModManager is not bundled with the mod.

Close the game before installing.

**Installer (recommended, GitHub only):** Extract the downloaded installer package, launch the setup executable and follow the instructions. Verify the proposed mod directory. The installer does not require administrator privileges and is not digitally signed.

**Manual:** Extract the complete `RogueTraderGermanTTS` folder into the game's UnityModManager directory. The default path is:

```text
%USERPROFILE%\AppData\LocalLow\Owlcat Games\Warhammer 40000 Rogue Trader\UnityModManager\RogueTraderGermanTTS
```

`Info.json`, `RogueTraderGermanTTS.dll` and the `TTS` folder must be directly inside this directory. Launch the game and enable the mod in UnityModManager if necessary.

### Updating and uninstalling

Back up `Settings.xml` and `TTS\Charakterstimmen.json`, if present, before updating. The installer is designed to preserve these files. Obsolete Python components are not automatically removed. When upgrading from a Python-based version, a clean installation after backing up personal settings is recommended.

For manual updates, a clean replacement of the old mod folder after backing up these files is recommended. Restore your saved settings and character assignments afterwards. Simply overwriting the old installation may leave obsolete Python files behind.

For installer-based installations, use Windows Apps settings to uninstall. For manual installations, remove the mod directory while the game is closed. Back up personal settings first if you wish to keep them.

### Settings

Settings are available through UnityModManager. Master and category volume are multiplied. Setting a volume to 0% mutes the corresponding speech; it does not automatically restore the original English voice acting. Speech speed is adjustable. Cutscene and unit comment settings and a reset function are available.

### Source code and building

The GitHub repository provides source code for transparency, technical inspection and security review. It is not a standalone playable distribution. Game assemblies, compiled binaries, voice models and the replacement text database are not included in the mod source repository. Previous versions remain accessible through the commit history.

C# build requirements:

- Windows, .NET SDK 11.0.100 (tested version)
- Local game installation and compatible UnityModManager.dll
- NuGet access to restore dependencies

The project targets .NET Standard 2.1 and uses C# 9.0, NAudio.Core 2.2.1 and NAudio.WinMM 2.2.1.

1. Download the source code.
2. Locate the game's managed assemblies: `Warhammer 40,000 Rogue Trader\WH40KRT_Data\Managed`.
3. Adjust `GamePath` in `RogueTraderGermanTTS.csproj` to match your installation.
4. Place `UnityModManager.dll` inside the project's `UnityModManager` subdirectory.
5. Run the following commands in the project directory:

```cmd
dotnet restore RogueTraderGermanTTS.csproj
dotnet build RogueTraderGermanTTS.csproj -c Release -p:Platform=AnyCPU
```

Output: `bin\Release\netstandard2.1\RogueTraderGermanTTS.dll`.

The C# build succeeded with two known assembly version conflict warnings (System.Net.Http and System.IO.Compression). Binary-identical reproduction has not been verified.

The native runtime uses Piper 1.8.0, ONNX Runtime 1.22.0, eSpeak NG and Microsoft Visual C++ runtime libraries. Sources and build instructions for Piper, eSpeak NG, DWDS/SFST and UDPipe are in the GitHub repository under `Licenses\Source`. Native compilation requires Visual Studio 2022 Build Tools, CMake 3.26 or newer, Git and a Windows SDK. A fresh build solely from the included source bundle has not been performed.

### Building the installer

Inno Setup 7.1.1 is used. The `Setup.iss` script requires a complete distribution directory matching its `SourceFolder` definition, including the mod DLL, native runtime, voice models, configuration and license files. Open the script in Inno Setup and compile it.

### Security and privacy

Speech synthesis runs inside the game process. No Python process or local HTTP TTS server is required. No automatic downloads occur during gameplay. Configuration and diagnostic logs are stored locally.

### Development status

Version 0.9.6 is a public beta. The integrated pronunciation data was tested in-game on the development computer. Comprehensive acoustic testing of all mappings and a new installation test of the final installer have not been performed. Pronunciation issues, inappropriate voice assignments, overlapping playback and other limitations may occur. Comprehensive compatibility testing on other computers or operating systems has not been performed. Emotional voice variants are not yet selected automatically based on dialogue context.

The mod is free of charge. Bug reports and constructive feedback are welcome.

## Downloads / Distribution

- GitHub Releases: https://github.com/zuckerhutphilip-stack/RogueTraderGermanTTS/releases
- Nexus Mods: https://www.nexusmods.com/warhammer40kroguetrader/mods/733

Manual package: Nexus Mods and GitHub. Automatic installer: GitHub only. / Manuelles Paket: Nexus Mods und GitHub. Automatischer Installer: ausschließlich GitHub.

## Credits and licensing / Danksagung und Lizenzen

Developed by / Entwickelt von Zuckerhutphilip.

AI-assisted development was used extensively. / Bei der Entwicklung wurde umfangreich KI-Unterstützung eingesetzt.

Third-party components and voice models remain subject to their respective licenses and permissions. Modified Piper code is distributed under the applicable GNU GPL terms. See the accompanying `Licenses` directory. Publication does not grant a general license to the author's own code beyond rights required by applicable licenses. / Drittanbieterkomponenten und Sprachmodelle unterliegen ihren jeweiligen Lizenzen und Genehmigungen. Der modifizierte Piper-Code wird unter den geltenden GNU-GPL-Bedingungen weitergegeben. Siehe den beigefügten Ordner `Licenses`. Die Veröffentlichung gewährt keine allgemeine Lizenz am eigenen Code des Autors über die Rechte hinaus, die sich aus anwendbaren Lizenzen ergeben.

This is an unofficial fan-made modification, not affiliated with or endorsed by Owlcat Games or Games Workshop. / Dies ist eine inoffizielle Fan-Modifikation ohne Verbindung zu oder Unterstützung durch Owlcat Games oder Games Workshop.
