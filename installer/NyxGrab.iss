; Per-user installer: no admin rights, installs to %LocalAppData%\Programs\NyxGrab.
; Build with scripts\publish.ps1 (needs dist\NyxGrab from `dotnet publish`).
#define AppName "NyxGrab"
; The version lives only in src\NyxGrab\NyxGrab.csproj; publish.ps1 passes it as /DAppVersion=...
#ifndef AppVersion
  #error AppVersion is not set: build with scripts\publish.ps1
#endif

[Setup]
AppId={{B6C4F2A1-7E3D-4C59-9A18-5D0E2F7A9B31}
AppName={#AppName}
AppVersion={#AppVersion}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
OutputDir=..\dist
OutputBaseFilename=NyxGrab-Setup-{#AppVersion}
SetupIconFile=..\src\NyxGrab\Resources\app.ico
UninstallDisplayIcon={app}\NyxGrab.exe
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "arabic"; MessagesFile: "compiler:Languages\Arabic.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "..\dist\NyxGrab\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\NyxGrab.exe"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\NyxGrab.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\NyxGrab.exe"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
