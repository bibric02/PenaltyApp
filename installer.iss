; Скрипт інсталятора для Inno Setup 6
[Setup]
AppName=Penalty Calculator
AppVersion=1.0
DefaultDirName={autopf}\PenaltyApp
DefaultGroupName=Penalty Calculator
OutputDir=dist
OutputBaseFilename=PenaltyApp-Setup
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=lowest
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\PenaltyApp.exe

[Files]
Source: "publish\desktop\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{group}\Penalty Calculator"; Filename: "{app}\PenaltyApp.exe"
Name: "{autodesktop}\Penalty Calculator"; Filename: "{app}\PenaltyApp.exe"

[Run]
Filename: "{app}\PenaltyApp.exe"; Description: "Run Penalty Calculator"; Flags: nowait postinstall skipifsilent
