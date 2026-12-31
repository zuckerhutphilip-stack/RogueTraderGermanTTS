# Nexus – Rogue Trader German TTS 1.0.0

## Kurzbeschreibung

1.0.0 Full Release: Ende der öffentlichen Beta! 185 Sprecherprofile aus acht Sprachsystemen, verbesserte Aussprache, dynamische Sprachanalyse, Hintergrundvorbereitung, neue NPC-Regler, Gesprächsschutz und „Freie Liebe“.

## Installation

Spiel beenden, vorhandene Mod sichern und den Ordner `RogueTraderGermanTTS`
aus dem manuellen ZIP in den `UnityModManager`-Ordner des Spiels kopieren.
Windows x64 und ein eingerichteter UnityModManager werden benötigt.

## Lizenzhinweise

Vollständige Lizenztexte und Drittanbieter-Hinweise liegen unter
[Licenses/Distribution](https://github.com/zuckerhutphilip-stack/RogueTraderGermanTTS/tree/v1.0.0/Licenses/Distribution).
Urheber- und technische Begleithinweise bleiben bei den Komponenten.

## Technische Hinweise

Die Sprachgenerierung läuft lokal. Der deutsche Kale-Planer ist eine native
DLL. Node.js, JavaScript und WebAssembly werden zur Laufzeit nicht benötigt.
Die beiden PowerShell-Hilfsskripte dienen der Aktualisierung von
Stimmenzuordnungen und der optionalen Wiederherstellung von NTFS-Hardlinks.