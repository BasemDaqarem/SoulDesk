; The installer for Azusa, made with Inno Setup 6:
;   "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" installer.iss
; Build Azusa.exe first (build.ps1). The result is ..\Share-Azusa\Azusa-Setup.exe.
;
; She is installed for the current user only, with no administrator rights: she writes her
; settings beside the program, so her folder has to be one the user may write to.

#define Version "1.1"

[Setup]
AppId={{6E0B2C54-7C1B-4E0F-9B55-A2D5A1F0C7E1}
AppName=Azusa
AppVersion={#Version}
AppVerName=Azusa {#Version}
DefaultDirName={localappdata}\Programs\Azusa
DefaultGroupName=Azusa
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
SetupIconFile=azusa.ico
UninstallDisplayIcon={app}\Azusa.exe
UninstallDisplayName=Azusa
WizardStyle=modern
OutputDir=..\Share-Azusa
OutputBaseFilename=Azusa-Setup
; The clips are compressed already: packing them again only costs time.
Compression=lzma2/fast
SolidCompression=no
ShowLanguageDialog=auto

[Languages]
Name: "ar"; MessagesFile: "compiler:Languages\Arabic.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
ar.DesktopIcon=أيقونة على سطح المكتب
en.DesktopIcon=A desktop icon
ar.Startup=تشغيلها مع ويندوز
en.Startup=Start her with Windows
ar.Extras=إضافات:
en.Extras=Extras:
ar.Launch=تشغيل أزوسا الآن
en.Launch=Start Azusa now
ar.Guide=دليل أزوسا
en.Guide=Azusa guide

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; GroupDescription: "{cm:Extras}"
Name: "startup"; Description: "{cm:Startup}"; GroupDescription: "{cm:Extras}"; Flags: unchecked

[Files]
Source: "Azusa.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "layout.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "README.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "assets\*.az"; DestDir: "{app}\assets"; Flags: ignoreversion nocompression

[Icons]
Name: "{autoprograms}\Azusa"; Filename: "{app}\Azusa.exe"; WorkingDir: "{app}"
Name: "{autoprograms}\{cm:Guide}"; Filename: "{app}\README.txt"
Name: "{autodesktop}\Azusa"; Filename: "{app}\Azusa.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Azusa"; ValueData: """{app}\Azusa.exe"""; Flags: uninsdeletevalue; Tasks: startup

[Run]
Filename: "{app}\Azusa.exe"; WorkingDir: "{app}"; Description: "{cm:Launch}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; The line she may have added to Claude Code's settings points at this folder: it goes with her.
Filename: "{app}\Azusa.exe"; Parameters: "unhook"; WorkingDir: "{app}"; Flags: runhidden; RunOnceId: "AzusaHookOff"

[UninstallDelete]
; What she wrote while she ran.
Type: files; Name: "{app}\settings.txt"
Type: files; Name: "{app}\settings.txt.tmp"
Type: files; Name: "{app}\signals.txt"
Type: files; Name: "{app}\azusa.log"
Type: files; Name: "{app}\checked.txt"
Type: dirifempty; Name: "{app}\assets"
Type: dirifempty; Name: "{app}"

[Code]
// She is one program that stays on: before her files are replaced or removed she is closed.
// Only the copy in this folder: another copy elsewhere on the computer is left alone.
procedure CloseHer();
var code: Integer;
begin
  Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
    '-NoProfile -NonInteractive -Command "Get-Process Azusa -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq ''' + ExpandConstant('{app}') + '\Azusa.exe'' } | Stop-Process -Force"',
    '', SW_HIDE, ewWaitUntilTerminated, code);
  Sleep(400);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  if FileExists(ExpandConstant('{app}\Azusa.exe')) then CloseHer();
  Result := '';
end;

function InitializeUninstall(): Boolean;
begin
  CloseHer();
  Result := True;
end;
