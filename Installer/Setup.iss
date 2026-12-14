#define MyAppName "Rogue Trader German TTS"
#define MyAppVersion "0.9.3"
#define MyAppPublisher "Zuckerhutphilip"
#define SourceFolder "..\RogueTraderGermanTTS_Release_0.9.3\RogueTraderGermanTTS"

[Setup]
AppId=RogueTraderGermanTTS
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppVerName={#MyAppName} {#MyAppVersion}
DefaultDirName={localappdata}\..\LocalLow\Owlcat Games\Warhammer 40000 Rogue Trader\UnityModManager\RogueTraderGermanTTS
DisableDirPage=no
DisableProgramGroupPage=yes
DisableWelcomePage=no
UsePreviousAppDir=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=Output_0.9.3
OutputBaseFilename=RogueTraderGermanTTS_0.9.3_Setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
SetupLogging=yes
Uninstallable=yes
UninstallDisplayName={#MyAppName}
CreateUninstallRegKey=yes
UninstallFilesDir={localappdata}\RogueTraderGermanTTS\Uninstall
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "german"; MessagesFile: "compiler:Languages\German.isl"

[InstallDelete]
Type: filesandordirs; Name: "{app}\TTS\python"
Type: filesandordirs; Name: "{app}\TTS\__pycache__"
Type: files; Name: "{app}\TTS\textaufbereitung.py"
Type: files; Name: "{app}\TTS\tts_autostart.py"
Type: files; Name: "{app}\TTS\tts_server_v02.py"
Type: files; Name: "{app}\Licenses\Source\piper_tts-1.8.0.tar.gz"

[Files]
Source: "{#SourceFolder}\*"; DestDir: "{app}"; Excludes: "Charakterstimmen.json,Settings.xml,*.log,*.cache"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#SourceFolder}\TTS\Charakterstimmen.json"; DestDir: "{app}\TTS"; Flags: onlyifdoesntexist uninsneveruninstall

[Messages]
german.WelcomeLabel1=Willkommen bei Rogue Trader German TTS
german.WelcomeLabel2=Dieser Assistent installiert die deutsche KI-Sprachausgabe für Warhammer 40,000: Rogue Trader.%n%nAlle benötigten Sprachmodelle und die native TTS-Laufzeit sind enthalten. Python wird nicht mehr benötigt.%n%nUnityModManager muss bereits installiert sein.%n%nBitte beende das Spiel vor der Installation.
german.FinishedHeadingLabel=Installation erfolgreich abgeschlossen
german.FinishedLabel=Rogue Trader German TTS wurde installiert. Du kannst das Spiel jetzt wie gewohnt starten. Die native Sprachausgabe wird durch die Mod geladen.
