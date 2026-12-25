; The installer for the modest edition of Azusa (her legs covered by tights in every clip), made with Inno Setup 6:
;   "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" installer.iss
; Build Azusa.exe first (build.ps1). The result is ..\Share-Azusa\Azusa-Modest-Setup.exe.
; It installs beside the normal edition: its own AppId, folder, Start menu and autostart entries.
;
; She is installed for the current user only, with no administrator rights: she writes her
; settings beside the program, so her folder has to be one the user may write to.

#define Version "1.2"

[Setup]
AppId={{B6DF612C-00B3-45AE-A1B2-E1354D688A1A}
AppName=Azusa Modest
AppVersion={#Version}
AppVerName=Azusa Modest {#Version}
AppPublisher=Azusa
DefaultDirName={localappdata}\Programs\Azusa Modest
DefaultGroupName=Azusa Modest
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
SetupIconFile=azusa.ico
UninstallDisplayIcon={app}\Azusa.exe
UninstallDisplayName=Azusa Modest
WizardStyle=modern
; The first and the last page show her, waving (drawn by tools\installer_art.py from her own clips).
DisableWelcomePage=no
WizardImageFile=installer\wizard.bmp
WizardSmallImageFile=installer\wizard-small.bmp
OutputDir=..\Share-Azusa
OutputBaseFilename=Azusa-Modest-Setup
; The clips are compressed already: packing them again only costs time.
Compression=lzma2/fast
SolidCompression=no
ShowLanguageDialog=auto

[Languages]
Name: "ar"; MessagesFile: "compiler:Languages\Arabic.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Messages]
ar.WelcomeLabel1=أهلاً! أنا أزوسا، بالنسخة المحتشمة
ar.WelcomeLabel2=سأعيش على سطح مكتبك: أجلس وأشتغل معك حين تكتب الكود، أشاهد معك الأفلام والمباريات، وأتفاعل مع ما يحدث على جهازك.%n%nلأفعل ذلك ألاحظ متى تنسخ وتلصق وتكتب، واسم النافذة التي أمامك، وانتهاء التنزيلات، ومتى يعمل Codex و Claude Code. لا أقرأ ما تكتبه أو تنسخه، ولا يخرج شيء من جهازك، ولكل ذلك مفتاح في إعداداتي.%n%nلا أحتاج صلاحيات المسؤول، وأُزال من «التطبيقات» متى شئت.%n%nاضغط «التالي» لأنتقل إلى جهازك.
en.WelcomeLabel1=Hi! I am Azusa, in the modest edition
en.WelcomeLabel2=I will live on your desktop: I sit and work beside you while you code, watch films and matches with you, and react to what happens on your computer.%n%nTo do so I notice when you copy, paste and type, the name of the window in front, finished downloads, and when Codex and Claude Code are at work. I never read what you type or copy, nothing leaves your computer, and each of these has a switch in my settings (in Arabic).%n%nI need no administrator rights, and you can remove me from Apps whenever you like.%n%nClick Next and I will move in.
ar.FinishedHeadingLabel=وصلتُ!
ar.FinishedLabel=صرتُ على جهازك. تجدني في قائمة «ابدأ» باسم Azusa Modest، وإعداداتي في القائمة التي تظهر بالنقر عليّ بالزر الأيمن.
en.FinishedHeadingLabel=I have moved in!
en.FinishedLabel=I am on your computer now. You will find me in the Start menu as Azusa Modest, and my settings in the menu that opens when you right-click me.

[CustomMessages]
ar.DesktopIcon=أيقونة على سطح المكتب
en.DesktopIcon=A desktop icon
ar.Startup=تشغيلها مع ويندوز
en.Startup=Start her with Windows
ar.Extras=إضافات:
en.Extras=Extras:
ar.Launch=تشغيل أزوسا الآن
en.Launch=Start Azusa now
ar.Guide=دليل أزوسا (النسخة المحتشمة)
en.Guide=Azusa Modest guide
ar.About=عن النسخة المحتشمة
en.About=About Azusa Modest

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; GroupDescription: "{cm:Extras}"
Name: "startup"; Description: "{cm:Startup}"; GroupDescription: "{cm:Extras}"; Flags: unchecked

[Files]
Source: "Azusa.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "layout.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "README.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "README-modest.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "assets\*.az"; DestDir: "{app}\assets"; Flags: ignoreversion nocompression

[Icons]
Name: "{autoprograms}\Azusa Modest"; Filename: "{app}\Azusa.exe"; WorkingDir: "{app}"
Name: "{autoprograms}\{cm:Guide}"; Filename: "{app}\README.txt"
Name: "{autoprograms}\{cm:About}"; Filename: "{app}\README-modest.txt"
Name: "{autodesktop}\Azusa Modest"; Filename: "{app}\Azusa.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
; The name is the one she uses herself (RunName in Shell.cs), so that her own menu shows and can undo what was chosen here.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "AzusaModest"; ValueData: """{app}\Azusa.exe"""; Tasks: startup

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
var code: Integer; folder: String;
begin
  folder := ExpandConstant('{app}');
  StringChangeEx(folder, '''', '''''', True);      // an apostrophe in the name of the user or the folder
  Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
    '-NoProfile -NonInteractive -Command "Get-Process Azusa -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq ''' + folder + '\Azusa.exe'' } | Stop-Process -Force"',
    '', SW_HIDE, ewWaitUntilTerminated, code);
  Sleep(400);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  if FileExists(ExpandConstant('{app}\Azusa.exe')) then CloseHer();
  Result := '';
end;

// Starting with Windows goes with her, also when it was turned on later, in her settings. Only the entry of this copy:
// one that starts another copy is left alone.
procedure ForgetAutostart();
var command: String;
begin
  if RegQueryStringValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', 'AzusaModest', command) then
    if CompareText(command, '"' + ExpandConstant('{app}') + '\Azusa.exe"') = 0 then
      RegDeleteValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', 'AzusaModest');
end;

procedure CurUninstallStepChanged(step: TUninstallStep);
begin
  if step = usUninstall then begin CloseHer(); ForgetAutostart(); end;
end;
