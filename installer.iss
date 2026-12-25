; The installer, made with Inno Setup 6:
;   "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" installer.iss
; Build Azusa.exe first (build.ps1). The result is ..\Share-Azusa\<SetupFile>.exe.
;
; She is installed for the current user only, with no administrator rights: she writes her
; settings beside the program, so her folder has to be one the user may write to.
;
; For an installation without questions: /VERYSILENT, and /PETNAME="..." for the name she is to have.

; What the program is called here. The editions differ in these lines only.
#define App "Desktop Buddy"
#define AppAr "رفيقة المكتب"
#define Folder "Desktop Buddy"
#define SetupFile "Desktop-Buddy-Setup"
#define Id "{B6DF612C-00B3-45AE-A1B2-E1354D688A1A}"
; The name she uses herself for starting with Windows (RunName in Shell.cs).
#define RunName "AzusaModest"

#define Version "1.3"

[Setup]
AppId={{#Id}
AppName={#App}
AppVersion={#Version}
AppVerName={#App} {#Version}
AppPublisher=Azusa
DefaultDirName={localappdata}\Programs\{#Folder}
DefaultGroupName={#App}
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
SetupIconFile=azusa.ico
UninstallDisplayIcon={app}\Azusa.exe
UninstallDisplayName={#App}
WizardStyle=modern
; The first and the last page show her, waving (drawn by tools\installer_art.py from her own clips).
DisableWelcomePage=no
WizardImageFile=installer\wizard.bmp
WizardSmallImageFile=installer\wizard-small.bmp
OutputDir=..\Share-Azusa
OutputBaseFilename={#SetupFile}
; The clips are compressed already: packing them again only costs time.
Compression=lzma2/fast
SolidCompression=no
; Asked always: it is also the language of her menu and settings.
ShowLanguageDialog=yes

[Languages]
Name: "ar"; MessagesFile: "compiler:Languages\Arabic.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Messages]
ar.WelcomeLabel1=أهلاً! أنا رفيقة مكتبك
ar.WelcomeLabel2=سأعيش على سطح مكتبك: أجلس وأشتغل معك حين تكتب الكود، أشاهد معك الأفلام والمباريات، وأتفاعل مع ما يحدث على جهازك.%n%nلأفعل ذلك ألاحظ متى تنسخ وتلصق وتكتب، واسم النافذة التي أمامك، وانتهاء التنزيلات، ومتى يعمل Codex و Claude Code. لا أقرأ ما تكتبه أو تنسخه، ولا يخرج شيء من جهازك، ولكل ذلك مفتاح في إعداداتي.%n%nلا أحتاج صلاحيات المسؤول، وأُزال من «التطبيقات» متى شئت.%n%nاضغط «التالي» لأنتقل إلى جهازك.
en.WelcomeLabel1=Hi! I am your desktop buddy
en.WelcomeLabel2=I will live on your desktop: I sit and work beside you while you code, watch films and matches with you, and react to what happens on your computer.%n%nTo do so I notice when you copy, paste and type, the name of the window in front, finished downloads, and when Codex and Claude Code are at work. I never read what you type or copy, nothing leaves your computer, and each of these has a switch in my settings.%n%nI need no administrator rights, and you can remove me from Apps whenever you like.%n%nClick Next and I will move in.
ar.FinishedHeadingLabel=وصلتُ!
ar.FinishedLabel=صرتُ على جهازك. تجدني في قائمة «ابدأ» باسم {#App}، وإعداداتي في القائمة التي تظهر بالنقر عليّ بالزر الأيمن.
en.FinishedHeadingLabel=I have moved in!
en.FinishedLabel=I am on your computer now. You will find me in the Start menu as {#App}, and my settings in the menu that opens when you right-click me.

[CustomMessages]
ar.DesktopIcon=أيقونة على سطح المكتب
en.DesktopIcon=A desktop icon
ar.Startup=تشغيلها مع ويندوز
en.Startup=Start her with Windows
ar.Extras=إضافات:
en.Extras=Extras:
ar.Launch=شغّلها الآن
en.Launch=Start her now
ar.Guide=دليل {#AppAr}
en.Guide={#App} guide
ar.NameTitle=ماذا تحب أن تناديني؟
en.NameTitle=What would you like to call me?
ar.NameHint=اختر لي اسماً، أو اترك اسمي كما هو.
en.NameHint=Pick a name for me, or keep the one I have.
ar.NameMore=يمكنك تغييره متى شئت من إعداداتي، في صفحة «تعرّف عليها».
en.NameMore=You can change it whenever you like in my settings, on the page "Meet her".
ar.NameLabel=اسمي:
en.NameLabel=My name:
ar.HerName=أزوسا
en.HerName=Azusa

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; GroupDescription: "{cm:Extras}"
Name: "startup"; Description: "{cm:Startup}"; GroupDescription: "{cm:Extras}"; Flags: unchecked

[Files]
Source: "Azusa.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "layout.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "README.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "README-en.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "assets\*.az"; DestDir: "{app}\assets"; Flags: ignoreversion nocompression

[InstallDelete]
; What an earlier version put in the Start menu under another name or in another language.
Type: files; Name: "{autoprograms}\دليل {#AppAr}.lnk"
Type: files; Name: "{autoprograms}\{#App} guide.lnk"
#if RunName == "AzusaModest"
Type: files; Name: "{autoprograms}\Azusa Modest.lnk"
Type: files; Name: "{autoprograms}\دليل أزوسا (النسخة المحتشمة).lnk"
Type: files; Name: "{autoprograms}\Azusa Modest guide.lnk"
Type: files; Name: "{autoprograms}\عن النسخة المحتشمة.lnk"
Type: files; Name: "{autoprograms}\About Azusa Modest.lnk"
Type: files; Name: "{autodesktop}\Azusa Modest.lnk"
Type: files; Name: "{app}\README-modest.txt"
#endif

[Icons]
Name: "{autoprograms}\{#App}"; Filename: "{app}\Azusa.exe"; WorkingDir: "{app}"
Name: "{autoprograms}\{cm:Guide}"; Filename: "{app}\README.txt"; Languages: ar
Name: "{autoprograms}\{cm:Guide}"; Filename: "{app}\README-en.txt"; Languages: en
Name: "{autodesktop}\{#App}"; Filename: "{app}\Azusa.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
; The name is the one she uses herself (RunName in Shell.cs), so that her own menu shows and can undo what was chosen here.
#if RunName == "AzusaFable"
; Earlier installers wrote it as "Azusa", which her menu did not know: that one is taken away.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Azusa"; Flags: deletevalue dontcreatekey
#endif
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#RunName}"; ValueData: """{app}\Azusa.exe"""; Tasks: startup

[Run]
Filename: "{app}\Azusa.exe"; WorkingDir: "{app}"; Description: "{cm:Launch}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; The line she may have added to Claude Code's settings points at this folder: it goes with her.
Filename: "{app}\Azusa.exe"; Parameters: "unhook"; WorkingDir: "{app}"; Flags: runhidden; RunOnceId: "AzusaHookOff"

[UninstallDelete]
; What she wrote while she ran.
Type: files; Name: "{app}\settings.txt"
Type: files; Name: "{app}\settings.txt.tmp"
Type: files; Name: "{app}\setup.txt"
Type: files; Name: "{app}\signals.txt"
Type: files; Name: "{app}\azusa.log"
Type: files; Name: "{app}\checked.txt"
Type: dirifempty; Name: "{app}\assets"
Type: dirifempty; Name: "{app}"

[Code]
var NamePage: TInputQueryWizardPage;
    LanguageBefore: String;            // the language of the setup that installed her last ('' the first time)

procedure InitializeWizard();
begin
  RegQueryStringValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#Id}_is1', 'Inno Setup: Language', LanguageBefore);
  NamePage := CreateInputQueryPage(wpWelcome, CustomMessage('NameTitle'), CustomMessage('NameHint'), CustomMessage('NameMore'));
  NamePage.Add(CustomMessage('NameLabel'), False);
  NamePage.Edits[0].MaxLength := 20;              // LongestName in Tongue.cs
  NamePage.Values[0] := ExpandConstant('{param:PETNAME|{cm:HerName}}');
end;

// Somebody who has her already has named her, or can do so in her settings: not asked again.
function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := (PageID = NamePage.ID) and FileExists(AddBackslash(WizardDirValue()) + 'settings.txt');
end;

// Starting with Windows goes with her, also when it was turned on later, in her settings. Only the entry of this copy:
// one that starts another copy is left alone.
procedure ForgetAutostart();
var command: String;
begin
  if RegQueryStringValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#RunName}', command) then
    if CompareText(command, '"' + ExpandConstant('{app}') + '\Azusa.exe"') = 0 then
      RegDeleteValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#RunName}');
end;

// Has she a language already? Somebody who had her before there was a choice has none.
function LanguageKnown(): Boolean;
var old: TArrayOfString; i: Integer;
begin
  Result := False;
  if LoadStringsFromFile(ExpandConstant('{app}\settings.txt'), old) then
    for i := 0 to GetArrayLength(old) - 1 do if Pos('language=', old[i]) = 1 then Result := True;
end;

// The language chosen here and the name are handed to her in a small file: she takes them over at her first start (Tongue.Load).
procedure CurStepChanged(step: TSetupStep);
var lines: TArrayOfString; name: String; fresh: Boolean;
begin
  if step <> ssPostInstall then exit;
  if not WizardIsTaskSelected('startup') and not WizardSilent() then ForgetAutostart();
  fresh := not FileExists(ExpandConstant('{app}\settings.txt'));
  name := Trim(NamePage.Values[0]);
  if (CompareText(name, 'Azusa') = 0) or (name = 'أزوسا') then name := '';
  if not fresh and (ExpandConstant('{param:PETNAME|}') = '') then name := '';
  SetArrayLength(lines, 0);
  // One picked in her settings since stays, unless another one than last time is chosen here.
  if not LanguageKnown() or ((LanguageBefore <> '') and (LanguageBefore <> ActiveLanguage())) then begin SetArrayLength(lines, 1); lines[0] := 'language=' + ActiveLanguage(); end;
  if name <> '' then begin SetArrayLength(lines, GetArrayLength(lines) + 1); lines[GetArrayLength(lines) - 1] := 'name=' + name; end;
  if GetArrayLength(lines) > 0 then SaveStringsToUTF8File(ExpandConstant('{app}\setup.txt'), lines, False);
end;

// She is one program that stays on: before her files are replaced or removed she is asked to close (she writes down her
// place and her mood then), and ended if she does not.
// Only the copy in this folder: another copy elsewhere on the computer is left alone.
procedure CloseHer();
var code: Integer; folder: String;
begin
  folder := ExpandConstant('{app}');
  // PowerShell takes every kind of single quotation mark for the end of the text: each is doubled.
  StringChangeEx(folder, '''', '''''', True);
  StringChangeEx(folder, #$2018, #$2018#$2018, True); StringChangeEx(folder, #$2019, #$2019#$2019, True);
  StringChangeEx(folder, #$201A, #$201A#$201A, True); StringChangeEx(folder, #$201B, #$201B#$201B, True);
  // Her window has a hidden owner (she is not in the taskbar), so Windows names no main window for her: it is found by its
  // title and its process, also while she is hidden.
  Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
    '-NoProfile -NonInteractive -Command "Add-Type -Namespace W -Name U -MemberDefinition ''' +
    '[DllImport(\"user32.dll\")] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, IntPtr c, string t); ' +
    '[DllImport(\"user32.dll\")] public static extern int GetWindowThreadProcessId(IntPtr w, out int p); ' +
    '[DllImport(\"user32.dll\")] public static extern bool PostMessage(IntPtr w, int m, IntPtr a, IntPtr b);''; ' +
    '$z = [IntPtr]::Zero; Get-Process Azusa -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq ''' + folder + '\Azusa.exe'' } | ForEach-Object { ' +
    '$w = $z; $p = 0; while (($w = [W.U]::FindWindowEx($z, $w, $z, ''Azusa'')) -ne $z) { [void][W.U]::GetWindowThreadProcessId($w, [ref]$p); ' +
    'if ($p -eq $_.Id) { [void][W.U]::PostMessage($w, 16, $z, $z) } }; ' +
    'if (-not $_.WaitForExit(5000)) { $_.Kill() } }"',
    '', SW_HIDE, ewWaitUntilTerminated, code);
  Sleep(400);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  if FileExists(ExpandConstant('{app}\Azusa.exe')) then CloseHer();
  Result := '';
end;

// The box for starting with Windows shows what is true now, not what was chosen at the first installation: it may have been changed in her settings since.
var StartupShown: Boolean;
procedure CurPageChanged(PageID: Integer);
var command: String;
begin
  if (PageID <> wpSelectTasks) or StartupShown then exit;
  StartupShown := True;
  if not FileExists(AddBackslash(WizardDirValue()) + 'Azusa.exe') then exit;
  if RegQueryStringValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#RunName}', command) and
    (CompareText(command, '"' + AddBackslash(WizardDirValue()) + 'Azusa.exe"') = 0) then WizardSelectTasks('startup')
  else WizardSelectTasks('!startup');
end;

procedure CurUninstallStepChanged(step: TUninstallStep);
begin
  if step = usUninstall then begin CloseHer(); ForgetAutostart(); end;
end;
