; The installer, made with Inno Setup 6:
;   "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" installer.iss
; Build Azusa.exe first (build.ps1). The result is <OutFolder>\<SetupFile>.exe.
;
; She is installed for the current user only, with no administrator rights: she writes her
; settings beside the program, so her folder has to be one the user may write to.
;
; The name she is given here is also the name of her icon on the desktop and in the Start menu, and what the list of apps
; in the Windows settings shows. A name another icon has already gets a number.
;
; For an installation without questions: /VERYSILENT, and /PETNAME="..." for the name she is to have.

; What the program is called here. A fork that is to live beside this one on a computer changes these lines (its own Id above all).
#define App "SoulDesk"
#define Folder "SoulDesk"
#define SetupFile "SoulDesk-Setup"
; Where the setup is written; another folder: ISCC /DOutFolder=...
#ifndef OutFolder
#define OutFolder "out"
#endif
; What the program was called up to 1.3, and her icon with it.
#define OldApp "Desktop Buddy"
#define OldAppAr "رفيقة المكتب"
#define Id "{B6DF612C-00B3-45AE-A1B2-E1354D688A1A}"
; The name she uses herself for starting with Windows (RunName in Shell.cs).
#define RunName "SoulDesk"

#define Version "1.5"

[Setup]
AppId={{#Id}
AppName={#App}
AppVersion={#Version}
AppVerName={#App} {#Version}
AppPublisher=SoulDesk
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
UninstallDisplayName={code:Listed}
; Every setup brings all of its files: what an earlier one noted (icons under an earlier name among it) is no longer needed.
UninstallLogMode=overwrite
WizardStyle=modern
; The first and the last page show her, waving (drawn by tools\installer_art.py from her own clips).
DisableWelcomePage=no
WizardImageFile=installer\wizard.bmp
WizardSmallImageFile=installer\wizard-small.bmp
OutputDir={#OutFolder}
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
en.WelcomeLabel1=Hi! I am your desktop companion
en.WelcomeLabel2=I will live on your desktop: I sit and work beside you while you code, watch films and matches with you, and react to what happens on your computer.%n%nTo do so I notice when you copy, paste and type, the name of the window in front, finished downloads, and when Codex and Claude Code are at work. I never read what you type or copy, nothing leaves your computer, and each of these has a switch in my settings.%n%nI need no administrator rights, and you can remove me from Apps whenever you like.%n%nClick Next and I will move in.
ar.FinishedHeadingLabel=وصلتُ!
en.FinishedHeadingLabel=I have moved in!

[CustomMessages]
ar.DesktopIcon=أيقونة على سطح المكتب
en.DesktopIcon=A desktop icon
ar.Startup=تشغيلها مع ويندوز
en.Startup=Start her with Windows
ar.Notice=إشعار فوري حين يطلب Claude Code موافقتك (يضيف سطراً إلى إعدادات Claude Code)
en.Notice=Tell me at once when Claude Code asks for permission (adds one line to Claude Code's settings)
ar.Extras=إضافات:
en.Extras=Extras:
ar.Launch=شغّلها الآن
en.Launch=Start her now
ar.Guide=دليل {#App}
en.Guide={#App} guide
ar.NameTitle=ماذا تحب أن تناديني؟
en.NameTitle=What would you like to call me?
ar.NameHint=اختر لي اسماً تحبه: سيُكتب أيضاً تحت أيقونتي على سطح المكتب.
en.NameHint=Pick a name you like: it will also be written under my icon on the desktop.
ar.NameMore=مثلاً: لولو، سكّر، ميمي، غيمة.
en.NameMore=For example: Luna, Mochi, Coco, Cloud.
ar.NameMissing=لم تختر لي اسماً بعد! اكتب أي اسم تحبه.
en.NameMissing=I have no name yet! Type any name you like.
; For an installation without questions and without a name.
ar.NoName=رفيقة
en.NoName=Buddy
ar.Moved=صرتُ على جهازك. تجدني في قائمة «ابدأ» باسم «%1»، وإعداداتي في القائمة التي تظهر بالنقر عليّ بالزر الأيمن.
en.Moved=I am on your computer now. You will find me in the Start menu as "%1", and my settings in the menu that opens when you right-click me.
ar.NameLabel=اسمي:
en.NameLabel=My name:
ar.HerName=أزوسا
en.HerName=Azusa

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; GroupDescription: "{cm:Extras}"
; She adds the line herself at her first start (ClaudeHook.Start), and only if Claude Code is there.
Name: "claude"; Description: "{cm:Notice}"; GroupDescription: "{cm:Extras}"
Name: "startup"; Description: "{cm:Startup}"; GroupDescription: "{cm:Extras}"; Flags: unchecked

[Files]
Source: "Azusa.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "layout.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "README.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "ACCEPTABLE-USE.md"; DestDir: "{app}"; DestName: "ACCEPTABLE-USE.txt"; Flags: ignoreversion
Source: "assets\*.az"; DestDir: "{app}\assets"; Flags: ignoreversion nocompression

[InstallDelete]
; What an earlier version put in the Start menu under another name or in another language.
Type: files; Name: "{autoprograms}\دليل {#App}.lnk"
Type: files; Name: "{autoprograms}\دليل {#OldAppAr}.lnk"
Type: files; Name: "{autoprograms}\{#OldApp} guide.lnk"
Type: files; Name: "{autoprograms}\{#App} guide.lnk"
; Up to 1.3 there were two guides. Now README.txt is the English one.
Type: files; Name: "{app}\README-en.txt"

[Icons]
; The two with her name are taken away in the code below, which looks first whether they are hers.
Name: "{autoprograms}\{code:IconName}"; Filename: "{app}\Azusa.exe"; WorkingDir: "{app}"; Flags: uninsneveruninstall
Name: "{autoprograms}\{cm:Guide}"; Filename: "{app}\README.txt"
Name: "{autodesktop}\{code:IconName}"; Filename: "{app}\Azusa.exe"; WorkingDir: "{app}"; Tasks: desktopicon; Flags: uninsneveruninstall

[Registry]
; The name is the one she uses herself (RunName in Shell.cs), so that her own menu shows and can undo what was chosen here.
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
Type: files; Name: "{app}\assets\*.az"
Type: dirifempty; Name: "{app}\assets"
Type: dirifempty; Name: "{app}"

[Code]
var NamePage: TInputQueryWizardPage;
    LanguageBefore: String;            // the language of the setup that installed her last ('' the first time)
    IconBefore, IconNow: String;       // what her icon was called then ('': up to version 1.3), and what it is called now
    NameFilled: Boolean;

function IsDefaultName(name: String): Boolean;
begin
  Result := (CompareText(name, 'Azusa') = 0) or (name = 'أزوسا');
end;

// For all that handles a name: the result of one text function is put into a variable before the next one takes it. Handed on
// directly, as in Copy(Trim(name), 1, 20), it goes through the old code page of the computer, and every letter that is missing
// there comes out as "?": an Arabic name on an English Windows.

// What a file in her folder says for this word ('': nothing): settings.txt is what she wrote herself, setup.txt what an earlier
// setup left for her and she has not taken over yet.
function Says(name, word: String): String;
var text: AnsiString; lines: TStringList; i: Integer; line: String;
begin
  Result := '';
  if not LoadStringFromFile(AddBackslash(WizardDirValue()) + name, text) then exit;
  lines := TStringList.Create;
  try
    lines.Text := UTF8Decode(text);
    for i := 0 to lines.Count - 1 do begin
      line := lines[i];
      if (line <> '') and (Ord(line[1]) = $FEFF) then Delete(line, 1, 1);
      if Copy(line, 1, Length(word) + 1) = word + '=' then begin Result := Copy(line, Length(word) + 2, Length(line)); Result := Trim(Result); end;
    end;
  finally lines.Free; end;
end;

// The name she has already ('' when she has none of her own).
function PresentName(): String;
begin
  Result := Says('settings.txt', 'name');
end;

// As long as she can take it (LongestName in Tongue.cs), and no half of a letter at the end.
function Short(name: String): String;
begin
  name := Trim(name);
  Result := Copy(name, 1, 20);
  if Result <> '' then if (Ord(Result[Length(Result)]) >= $D800) and (Ord(Result[Length(Result)]) <= $DBFF) then Delete(Result, Length(Result), 1);
  Result := Trim(Result);
end;

// What stands in the field at first: the name she has; for somebody new it is empty, so that a name is really chosen.
procedure FillName();
var given: String;
begin
  if NameFilled then exit;
  NameFilled := True;
  given := Short(ExpandConstant('{param:PETNAME|}'));
  if given = '' then given := Short(Says('setup.txt', 'name'));
  if (given = '') and FileExists(AddBackslash(WizardDirValue()) + 'settings.txt') then begin
    given := PresentName();
    if given = '' then given := CustomMessage('HerName');
  end;
  if given = '' then given := GetPreviousData('PetName', '');
  if (given = '') and WizardSilent() then given := CustomMessage('NoName');
  NamePage.Values[0] := given;
end;

// Her name as the name of a file.
function AsFile(name: String): String;
var i: Integer; upper, bad: String;
begin
  // Replaced one kind after another and not looked up letter by letter: Pos goes by the old code page of the computer, where a
  // letter that is missing in it (an Arabic one on an English Windows) counts as "?".
  bad := '\/:*?"<>|';
  for i := 1 to Length(bad) do StringChangeEx(name, Copy(bad, i, 1), ' ', True);
  for i := 1 to 31 do StringChangeEx(name, Chr(i), ' ', True);
  while (name <> '') and ((name[Length(name)] = '.') or (name[Length(name)] = ' ')) do Delete(name, Length(name), 1);
  name := Trim(name);
  upper := Uppercase(name); i := Pos('.', upper); if i > 0 then upper := Copy(upper, 1, i - 1); upper := Trim(upper);
  if (name = '') or (upper = 'CON') or (upper = 'PRN') or (upper = 'AUX') or (upper = 'NUL') or
    ((Length(upper) = 4) and ((Copy(upper, 1, 3) = 'COM') or (Copy(upper, 1, 3) = 'LPT'))) then name := '{#App}';
  Result := name;
end;

// Is this icon one of hers, of the copy in this folder? The file of an icon holds the folder she runs in as its length followed
// by its letters, two bytes each. With the length it is this folder and not one whose name only begins the same: "SoulDesk"
// is not "SoulDesk Classic". Bytes are compared, not letters: Chr makes nothing of a number above 255, so an Arabic letter
// in the folder would never be found.
var Waited: Integer;
function Hers(icon: String): Boolean;
var bytes: AnsiString; text, folder, wanted: String; i: Integer;
begin
  Result := False;
  // Windows may be reading it just now, to draw it: then it is waited for, two seconds in all.
  while not LoadStringFromFile(icon, bytes) do begin
    Waited := Waited + 1; if (Waited > 20) or not FileExists(icon) then exit;
    Sleep(100);
  end;
  folder := RemoveBackslash(ExpandConstant('{app}'));
  wanted := Chr(Length(folder) and 255) + Chr(Length(folder) shr 8);
  for i := 1 to Length(folder) do wanted := wanted + Chr(Ord(folder[i]) and 255) + Chr(Ord(folder[i]) shr 8);
  text := '';
  for i := 1 to Length(bytes) do text := text + Chr(Ord(bytes[i]));
  text := Lowercase(text);
  Result := (StringChangeEx(text, Lowercase(wanted), '', False) > 0) and (StringChangeEx(text, 'azusa.exe', '', False) > 0);
end;

function OnDesktop(name: String): String;
begin
  Result := ExpandConstant('{autodesktop}\') + name + '.lnk';
end;

function InStart(name: String): String;
begin
  Result := ExpandConstant('{autoprograms}\') + name + '.lnk';
end;

// Is the file of this icon the one that was made just now? The old name may differ from the new one in small and capital letters only.
function JustMade(icon: String): Boolean;
var found: TFindRec;
begin
  Result := False;
  if FindFirst(icon, found) then begin Result := found.Name = IconNow + '.lnk'; FindClose(found); end;
end;

procedure TakeAway(icon: String);
var i: Integer;
begin
  if not FileExists(icon) then exit;
  if not Hers(icon) then exit;
  for i := 1 to 20 do begin if DeleteFile(icon) then exit; Sleep(100); end;
end;

// By the icon of something else, or of a fork beside her.
function Taken(name: String): Boolean;
begin
  Result := (FileExists(OnDesktop(name)) and not Hers(OnDesktop(name))) or (FileExists(InStart(name)) and not Hers(InStart(name)));
end;

// Once everything is in its place the icons of the last installation go. Not before: an update that fails leaves them as they were.
procedure DropOldIcons();
var name: String;
begin
  name := IconBefore; if name = '' then name := '{#OldApp}';
  if not JustMade(OnDesktop(name)) then TakeAway(OnDesktop(name));
  if not JustMade(InStart(name)) then TakeAway(InStart(name));
  if not WizardIsTaskSelected('desktopicon') then TakeAway(OnDesktop(IconNow));
end;

// She goes: so do all icons that would start her, whatever they are called.
procedure DropAllIcons(folder: String);
var found: TFindRec;
begin
  if FindFirst(folder + '\*.lnk', found) then
    // An icon is a few thousand bytes: something far larger is none of hers.
    try repeat if (found.SizeHigh = 0) and (found.SizeLow < 65536) then TakeAway(folder + '\' + found.Name); until not FindNext(found); finally FindClose(found); end;
end;

// A name that nobody else's icon has.
procedure ChooseIcon();
var name: String; n: Integer;
begin
  name := AsFile(NamePage.Values[0]); IconNow := name; n := 2;
  while Taken(IconNow) do begin IconNow := name + ' ' + IntToStr(n); n := n + 1; end;
end;

function IconName(unused: String): String;
begin
  if IconNow <> '' then Result := IconNow else Result := '{#App}';
end;

function Listed(unused: String): String;
begin
  Result := IconName('') + ' ({#App})';
end;

procedure RegisterPreviousData(key: Integer);
begin
  SetPreviousData(key, 'IconName', IconNow);
  SetPreviousData(key, 'PetName', NamePage.Values[0]);
end;

procedure InitializeWizard();
begin
  RegQueryStringValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#Id}_is1', 'Inno Setup: Language', LanguageBefore);
  IconBefore := GetPreviousData('IconName', '');
  NamePage := CreateInputQueryPage(wpWelcome, CustomMessage('NameTitle'), CustomMessage('NameHint'), CustomMessage('NameMore'));
  NamePage.Add(CustomMessage('NameLabel'), False);
  NamePage.Edits[0].MaxLength := 20;              // LongestName in Tongue.cs
end;

function NextButtonClick(PageID: Integer): Boolean;
begin
  Result := True;
  if PageID <> NamePage.ID then exit;
  FillName();
  NamePage.Values[0] := Short(NamePage.Values[0]);
  if NamePage.Values[0] = '' then begin
    Result := False;
    MsgBox(CustomMessage('NameMissing'), mbInformation, MB_OK);
    WizardForm.ActiveControl := NamePage.Edits[0];
  end;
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
  if step = ssInstall then ChooseIcon();
  if step <> ssPostInstall then exit;
  DropOldIcons();
  if not WizardIsTaskSelected('startup') and not WizardSilent() then ForgetAutostart();
  fresh := not FileExists(ExpandConstant('{app}\settings.txt'));
  name := Trim(NamePage.Values[0]);
  // Only a new name is handed over; the one she comes with only to somebody who had given her another.
  if fresh then begin if IsDefaultName(name) then name := ''; end
  else if (name = PresentName()) or (IsDefaultName(name) and ((PresentName() = '') or IsDefaultName(PresentName()))) then name := '';
  SetArrayLength(lines, 0);
  // One picked in her settings since stays, unless another one than last time is chosen here.
  if not LanguageKnown() or (Says('setup.txt', 'language') <> '') or ((LanguageBefore <> '') and (LanguageBefore <> ActiveLanguage())) then begin SetArrayLength(lines, 1); lines[0] := 'language=' + ActiveLanguage(); end;
  if name <> '' then begin SetArrayLength(lines, GetArrayLength(lines) + 1); lines[GetArrayLength(lines) - 1] := 'name=' + name; end;
  // The notice from Claude Code: an update without questions leaves it as it is.
  if fresh or not WizardSilent() then begin
    SetArrayLength(lines, GetArrayLength(lines) + 1);
    if WizardIsTaskSelected('claude') then lines[GetArrayLength(lines) - 1] := 'claude=1' else lines[GetArrayLength(lines) - 1] := 'claude=0';
  end;
  if GetArrayLength(lines) > 0 then SaveStringsToUTF8File(ExpandConstant('{app}\setup.txt'), lines, False)
  else DeleteFile(ExpandConstant('{app}\setup.txt'));         // one that still waits there says something else than what was chosen now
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
  FillName();
  if FileExists(ExpandConstant('{app}\Azusa.exe')) then CloseHer();
  Result := '';
end;

// The boxes for starting with Windows and for the notice from Claude Code show what is true now, not what was chosen at the first installation: it may have been changed in her settings since.
var StartupShown: Boolean;
procedure CurPageChanged(PageID: Integer);
var command: String;
begin
  if PageID = NamePage.ID then FillName();
  if PageID = wpFinished then WizardForm.FinishedLabel.Caption := FmtMessage(CustomMessage('Moved'), [IconNow]);
  if (PageID <> wpSelectTasks) or StartupShown then exit;
  StartupShown := True;
  if not FileExists(AddBackslash(WizardDirValue()) + 'Azusa.exe') then exit;
  if RegQueryStringValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#RunName}', command) and
    (CompareText(command, '"' + AddBackslash(WizardDirValue()) + 'Azusa.exe"') = 0) then WizardSelectTasks('startup')
  else WizardSelectTasks('!startup');
  if Says('settings.txt', 'claude') = '0' then WizardSelectTasks('!claude') else if Says('settings.txt', 'claude') <> '' then WizardSelectTasks('claude');
end;

procedure CurUninstallStepChanged(step: TUninstallStep);
begin
  if step = usUninstall then begin CloseHer(); ForgetAutostart(); DropAllIcons(ExpandConstant('{autodesktop}')); DropAllIcons(ExpandConstant('{autoprograms}')); end;
end;
