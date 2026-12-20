
#define MyAppName "Rogue Trader German TTS"
#define MyAppVersion "0.9.6"
#define MyAppPublisher "Zuckerhutphilip"
#define SourceFolder "RogueTraderGermanTTS"

[Setup]
AppId=RogueTraderGermanTTS
AppName={#MyAppName}
AppVersion={#MyAppVersion}
VersionInfoVersion={#MyAppVersion}.0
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

OutputDir=Output
OutputBaseFilename=RogueTraderGermanTTS_{#MyAppVersion}_Setup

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

[Files]
Source: "{#SourceFolder}\*"; DestDir: "{app}"; Excludes: "Charakterstimmen.json,Settings.xml,*.log,*.pyc,*.cache"; Flags: ignoreversion recursesubdirs createallsubdirs

Source: "{#SourceFolder}\TTS\Charakterstimmen.json"; DestDir: "{app}\TTS"; Flags: onlyifdoesntexist uninsneveruninstall

[Messages]
german.WelcomeLabel1=Willkommen bei Rogue Trader German TTS
german.WelcomeLabel2=Dieser Assistent installiert die deutsche KI-Sprachausgabe für Warhammer 40,000: Rogue Trader.%n%nAlle benötigten Sprachmodelle und die native TTS-Engine sind enthalten.%n%nBitte beende das Spiel vor der Installation.
german.FinishedHeadingLabel=Installation erfolgreich abgeschlossen
german.FinishedLabel=Rogue Trader German TTS wurde installiert. Du kannst das Spiel jetzt wie gewohnt starten. Die deutsche Sprachausgabe wird automatisch aktiviert, sofern UnityModManager eingerichtet ist.

