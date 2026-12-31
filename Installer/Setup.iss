#define MyAppName "Rogue Trader German TTS"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Zuckerhutphilip"
#ifndef SourceFolder
  #define SourceFolder "RogueTraderGermanTTS"
#endif

[Setup]
AppId=RogueTraderGermanTTS
AppName={#MyAppName}
AppVersion={#MyAppVersion}
VersionInfoVersion=1.0.0.0
AppPublisher={#MyAppPublisher}
AppVerName={#MyAppName} {#MyAppVersion}
DefaultDirName={localappdata}\..\LocalLow\Owlcat Games\Warhammer 40000 Rogue Trader\UnityModManager\RogueTraderGermanTTS
DisableDirPage=no
DisableProgramGroupPage=yes
UsePreviousAppDir=no
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=Output
OutputBaseFilename=RogueTraderGermanTTS_1.0.0_Setup
Compression=zip/1
SolidCompression=no
DiskSpanning=yes
DiskSliceSize=1900000000
WizardStyle=modern
SetupLogging=yes
Uninstallable=no
CloseApplications=no
RestartApplications=no

[Languages]
Name: "german"; MessagesFile: "compiler:Languages\German.isl"

[InstallDelete]
Type: files; Name: "{app}\TTS\Engines\kale\planner\node.exe"
Type: files; Name: "{app}\TTS\Engines\kale\planner\*.js"
Type: files; Name: "{app}\TTS\Engines\kale\planner\*.mjs"
Type: files; Name: "{app}\TTS\Engines\kale\planner\*.wasm"
Type: files; Name: "{app}\TTS\Engines\kale\planner\package.json"
Type: files; Name: "{app}\TTS\Engines\kale\planner\ready.flag"
Type: filesandordirs; Name: "{app}\TTS\Engines\kale\planner\phony"
Type: filesandordirs; Name: "{app}\TTS\Engines\kale\planner\nrmlz"
Type: filesandordirs; Name: "{app}\TTS\Engines\bluetts\_internal"
Type: filesandordirs; Name: "{app}\TTS\Engines\bluetts\Models"
Type: filesandordirs; Name: "{app}\TTS\Engines\IpaRuntime"
Type: filesandordirs; Name: "{app}\TTS\Shared\Other"
Type: files; Name: "{app}\TTS\Engines\kale\Kale.exe"
Type: files; Name: "{app}\TTS\Engines\kale\kale.pt"
Type: files; Name: "{app}\TTS\Engines\kale\kale.pt.rtshared"
Type: files; Name: "{app}\TTS\Engines\tinyvoca\TinyVoca.exe"
Type: files; Name: "{app}\TTS\Engines\tinyvoca\tiny6.pt"
Type: files; Name: "{app}\TTS\Engines\tinyvoca\tiny6.pt.rtshared"
Type: files; Name: "{app}\TTS\Engines\kale\torch*.dll"
Type: files; Name: "{app}\TTS\Engines\tinyvoca\torch*.dll"
Type: files; Name: "{app}\TTS\Engines\kale\c10.dll"
Type: files; Name: "{app}\TTS\Engines\tinyvoca\c10.dll"
Type: files; Name: "{app}\TTS\Engines\kale\fbgemm.dll"
Type: files; Name: "{app}\TTS\Engines\tinyvoca\fbgemm.dll"
Type: files; Name: "{app}\TTS\Engines\kale\asmjit.dll"
Type: files; Name: "{app}\TTS\Engines\tinyvoca\asmjit.dll"
Type: files; Name: "{app}\TTS\Engines\kale\libiomp*.dll"
Type: files; Name: "{app}\TTS\Engines\tinyvoca\libiomp*.dll"

[Files]
Source: "{#SourceFolder}\*"; DestDir: "{app}"; Excludes: "Charakterstimmen.json,Settings.xml,*.log,*.cache"; Flags: ignoreversion recursesubdirs createallsubdirs

[Run]
Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\Merge-Assignments.ps1"" -ModPath ""{app}"""; Flags: runhidden waituntilterminated
Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\Restore-Hardlinks.ps1"" -ModPath ""{app}"""; Flags: runhidden waituntilterminated

[Messages]
german.WelcomeLabel1=Willkommen bei Rogue Trader German TTS
german.WelcomeLabel2=Bitte beende das Spiel und sichere deinen vorhandenen Mod-Ordner vor der Installation.%n%nVorhandene Einstellungen bleiben erhalten. Die Stimmenzuordnung wird gesichert und aktualisiert.
german.FinishedHeadingLabel=Installation abgeschlossen
german.FinishedLabel=Starte das Spiel und prüfe die Mod im UnityModManager.
