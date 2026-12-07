#define MyAppName "BEAM TEXTILE ERP"
#define MyAppVersion "0.3.0"
#define MyAppPublisher "BEAM TEXTILE"
#define MyAppExeName "BeamTextileERP.Wpf.exe"

[Setup]
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DisableWelcomePage=no
DisableProgramGroupPage=yes
OutputDir=C:\Users\yamna\OneDrive\Desktop\ERP system\installer
OutputBaseFilename=BeamTextileERP-Setup
SetupIconFile=
Compression=lzma
SolidCompression=yes
PrivilegesRequired=lowest
UsePreviousAppDir=yes
CloseApplications=force
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\{#MyAppExeName}

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional icons:"

[Files]
Source: "C:\Users\yamna\OneDrive\Desktop\ERP system\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent
