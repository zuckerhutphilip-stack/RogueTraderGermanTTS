
# Rogue Trader German TTS

**Version:** 0.9.0 – Public Beta  
**Author:** Zuckerhutphilip  
**Game:** Warhammer 40,000: Rogue Trader

## Overview

Rogue Trader German TTS provides real-time German AI-generated voice acting using a fully local text-to-speech system powered by Piper TTS.

The mod features 249 speaker profiles, automatic voice generation, character-specific voice assignments, narration, dialogue replacement and configurable playback settings.

No cloud services, API keys, subscriptions or internet connection are required during gameplay.

## What's New in Version 0.9.0

- Improved automatic voice distribution and character assignments.
- Fixed voice assignments for 13 companions.
- Preferred use of high-quality voice models for selected named NPCs.
- Automatic gender-based voice assignment for the player character, independent of the chosen character name.
- Automatic correction of certain existing voice assignments.
- Adjustments intended to prevent overlapping voice playback in a specific cutscene.
- Updated Windows installer and manual installation package.
- Preservation of existing user settings and character voice assignments during installation.
- Updated German and English documentation.

The player character voice assignment and the affected cutscene adjustment have not yet been fully tested in-game.

## Source Code

This repository provides the mod's source code for transparency, technical inspection and security review.

It contains:

- C# mod source code
- Visual Studio project and solution files
- Python TTS server source code
- Voice configuration files
- Inno Setup installer script
- Mod metadata
- Selected third-party license notices

The repository does not include game assemblies, compiled binaries, the portable Python environment, voice models or the replacement text database.

Therefore, the source code repository itself is not a standalone playable distribution.

Complete installation packages are provided separately through GitHub Releases.

Previous source code versions remain accessible through the repository's commit history.

## Build Requirements

- Windows
- .NET SDK 11.0.100 (tested version)
- A local installation of Warhammer 40,000: Rogue Trader
- UnityModManager.dll compatible with the game
- NuGet access for restoring dependencies

The project targets .NET Standard 2.1 and uses C# 9.0.

## Building the C# Mod

1. Download the source code from this repository.
2. Locate the game's managed assemblies in:

   `Warhammer 40,000 Rogue Trader\WH40KRT_Data\Managed`

3. Adjust the GamePath property in RogueTraderGermanTTS.csproj if the game is installed in a different location.
4. Create a UnityModManager directory in the project root.
5. Place UnityModManager.dll inside that directory.
6. Open a command prompt in the project directory.
7. Execute:

   `dotnet restore RogueTraderGermanTTS.csproj`

   `dotnet build RogueTraderGermanTTS.csproj -c Release`

The compiled mod assembly will be located at:

`bin\Release\netstandard2.1\RogueTraderGermanTTS.dll`

The project uses NAudio.Core 2.2.1 and NAudio.WinMM 2.2.1, which are restored through NuGet.

The build has been successfully tested with zero errors and two known assembly version conflict warnings involving System.Net.Http and System.IO.Compression.

Binary-identical reproduction of the distributed DLL has not yet been verified.

## Python TTS Environment

The distributed mod uses an embedded 64-bit Python 3.11.9 environment with the following dependencies:

- piper-tts 1.8.0
- onnxruntime 1.32.0
- numpy 2.4.6
- pathvalidate 3.3.1
- flatbuffers 25.12.19
- packaging 26.4
- protobuf 7.36.2

The TTS server communicates locally through 127.0.0.1:8765.

The mod automatically starts the local Python process and includes a mechanism to terminate it after the game closes.

The complete runtime additionally requires the voice models and replacement text database supplied with the distributed mod.

## Installer

The Windows installer was created using Inno Setup 7.1.1.

The installer source is available at:

`Installer\Setup.iss`

Before compiling the installer, prepare the complete distribution directory at the location specified by the SourceFolder definition in Setup.iss.

This directory must contain the compiled mod, runtime dependencies, Python environment, voice models, configuration files and applicable license notices.

Open Setup.iss in Inno Setup and compile the installer.

The installer does not require administrator privileges and is not digitally signed.

The installer is designed to preserve existing user settings and character voice assignments.

## Security and Privacy

- Local text-to-speech processing
- No external TTS services
- No API keys
- No automatic downloads during gameplay
- Local configuration and diagnostic logging

## Distribution

The complete playable distribution is provided through the following platforms, subject to availability.

### GitHub Releases

https://github.com/zuckerhutphilip-stack/RogueTraderGermanTTS/releases

Two installation packages are provided:

- **Installer:** Recommended for most users. Includes a Windows setup wizard and all required TTS runtime components.
- **Manual:** Complete mod package for manual installation.

Both packages include the required voice models and portable Python environment.

### Nexus Mods

https://www.nexusmods.com/warhammer40kroguetrader/mods/733

## Credits and Licensing

Developed by Zuckerhutphilip.

AI-assisted development was used extensively during the creation of this mod.

Third-party components and voice models remain subject to their respective licenses and permissions.

Publication of this repository does not grant a general license to redistribute or modify the author's own source code.

This is an unofficial fan-made modification and is not affiliated with or endorsed by Owlcat Games or Games Workshop.

## Development Status

Version 0.9.0 is a Public Beta.

Pronunciation issues, incorrect voice assignments, overlapping voice playback and other limitations may occur.

The mod remains under active development. Bug reports and constructive feedback are welcome.

The mod is provided free of charge.
