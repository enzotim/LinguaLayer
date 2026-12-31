[Setup]
AppId={{0EE9D9C8-9A25-46AE-96EA-C1612F4730C4}
AppName=LinguaLayer
AppVersion=0.4.1
VersionInfoVersion=0.4.1.0
AppPublisher=LinguaLayer contributors
AppPublisherURL=https://github.com/enzotim/LinguaLayer
AppSupportURL=https://github.com/enzotim/LinguaLayer/issues
AppUpdatesURL=https://github.com/enzotim/LinguaLayer/releases
DefaultDirName={localappdata}\Programs\LinguaLayer
PrivilegesRequired=lowest
MinVersion=10.0.22000
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
DisableProgramGroupPage=yes
DisableDirPage=yes
UsePreviousAppDir=no
WizardStyle=modern
WizardSizePercent=110
SetupIconFile=LinguaLayer.ico
UninstallDisplayIcon={app}\LinguaLayer.exe
OutputDir=dist
OutputBaseFilename=LinguaLayer-0.4.1-Setup-x64
Compression=lzma2
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "zh"; MessagesFile: "ChineseSimplified.isl"
Name: "ja"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "ko"; MessagesFile: "compiler:Languages\Korean.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "ar"; MessagesFile: "compiler:Languages\Arabic.isl"
Name: "pt"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "pl"; MessagesFile: "compiler:Languages\Polish.isl"
Name: "uk"; MessagesFile: "compiler:Languages\Ukrainian.isl"
Name: "nl"; MessagesFile: "compiler:Languages\Dutch.isl"
[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
[Files]
Source: "payload\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs
[Icons]
Name: "{userprograms}\LinguaLayer"; Filename: "{app}\LinguaLayer.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\LinguaLayer"; Filename: "{app}\LinguaLayer.exe"; WorkingDir: "{app}"; Tasks: desktopicon
[Run]
Filename: "{app}\LinguaLayer.exe"; Parameters: "--choose"; Description: "{cm:LaunchProgram,LinguaLayer}"; Flags: nowait postinstall skipifsilent
[UninstallDelete]
Type: files; Name: "{app}\language-report.tsv"
Type: dirifempty; Name: "{app}\runtime\Scripts\Lib"
Type: dirifempty; Name: "{app}\runtime\Scripts"
Type: dirifempty; Name: "{app}\runtime"
