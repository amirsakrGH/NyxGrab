; Saved as UTF-8 with BOM so Inno Setup reads the Arabic messages correctly.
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
; SignPath only signs files whose version info names the product and version
VersionInfoVersion={#AppVersion}
VersionInfoProductName={#AppName}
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
; ffprobe.exe is ~110MB away from the nearly identical ffmpeg.exe; a dictionary larger than that stores it almost for free
LZMADictionarySize=131072
WizardStyle=modern
; Same name as App.xaml.cs: setup and uninstall ask the user to close NyxGrab (also when it sits in the tray)
AppMutex=NyxGrab-B6C4F2A1-7E3D-4C59-9A18-5D0E2F7A9B31

[Languages]
; the first entry is used when Windows' language is neither of these
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "arabic"; MessagesFile: "compiler:Languages\Arabic.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "..\dist\NyxGrab\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\NyxGrab.exe"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\NyxGrab.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\NyxGrab.exe"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
; the app's own updater runs setup with /SILENT /relaunch=1 and expects to be started again
Filename: "{app}\NyxGrab.exe"; Flags: nowait skipifnotsilent; Check: Relaunch

[CustomMessages]
arabic.DeleteUserData=هل تريد حذف إعدادات NyxGrab وسجل التحميلات والطابور المحفوظ أيضاً؟%n%nالملفات التي حمّلتها لن تُحذف.
english.DeleteUserData=Also delete NyxGrab's settings, download history and saved queue?%n%nThe files you downloaded will not be deleted.

[Code]
function Relaunch: Boolean;
begin
  Result := ExpandConstant('{param:relaunch|0}') = '1';
end;

// The app keeps its data in %LocalAppData%\NyxGrab (settings.json, history.db, logs, updated yt-dlp).
// Ask before deleting it; the default answer is No, and silent uninstalls never delete it.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  DataDir: String;
begin
  if CurUninstallStep <> usPostUninstall then Exit;
  DataDir := ExpandConstant('{localappdata}\{#AppName}');
  if UninstallSilent or not DirExists(DataDir) then Exit;
  if MsgBox(CustomMessage('DeleteUserData'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
    DelTree(DataDir, True, True, True);
end;
