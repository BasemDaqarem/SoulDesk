# Privacy

What she looks at on the computer, why, what she keeps, and how to turn it off. Written from the code; the file and the
function are named with each point, so that everybody can check it.

**In short**

- Nothing leaves the computer. There is no telemetry, no update check and no account.
- The only connection in the program is to League of Legends on the same machine (`https://127.0.0.1:2999`, `Rift.cs`). She
  first asks Windows which program answers there, speaks only to one whose name begins with League or Riot (when Windows
  does not tell, she takes it for the game), and follows no answer that points elsewhere.
- What you type is not read. What you copy is not opened. Sound is not listened to. Window titles are not written down.
- Every kind of reaction has a switch. A few readings go on without one; they are listed
  [below](#what-goes-on-when-everything-is-off).

Whoever adds something she looks at also adds a switch, a line on the privacy page of the settings in both languages, and a
line here.

## What she looks at

The switches are in her settings (right-click her, "Settings…"). "Reacts to the computer" on the page Reactions is the main
switch for the four below it: copying, typing, devices and League.

### Copying, cutting and pasting

Code: `ClipWatch.cs`. Switch: "Copying, pasting and reading".

- **Clipboard.** Windows tells her that the clipboard changed. She asks whether it holds text, a picture, something else or
  nothing (`Holds`). She never opens it.
- **Keyboard.** A paste leaves no trace except the keys. So she uses a Windows keyboard hook, and Windows hands her every key
  press for it. `OnKey` compares the key with five (C, X, V, Insert, Delete) and passes every other one on at once. Only for
  these five does it ask whether Ctrl, Shift, Alt or the Windows key is down.
- **Why.** She writes with you when you copy, pastes with you, and looks into her mirror at a screenshot.
- **Kept.** In memory only: the times of the last copies, pastes and screenshots (of copies up to six, to notice many in a
  row); the clipboard's change number; how many there were. No key and no content. Nothing goes to the disk.
- **Turned off.** The hook and the listener are removed (`SetEvents` in `Behaviour.cs`).

A security program may point out such a hook in a program without a signature.

### Typing

Code: `Ambient.Keys`. Switch: "Typing".

- Windows says when the last input was, not what it was. New input while the pointer stands still and no mouse button is down
  counts as typing. Ten seconds of it, and she sits down to work beside you.
- For this she reads the time of the last input, the place of the pointer and the state of three mouse buttons. No key.
- **Kept.** The last values, in memory.
- **Turned off.** The pointer and the buttons are no longer read for this.

### Reading a document

Code: `Happenings.Reading`. Switch: "Copying, pasting and reading".

- Every two seconds she reads the program name and the title of the window in front. A PDF reader, Word or WordPad, or a
  title with ".pdf" or ".docx" in it, means that you read. After twenty seconds she takes her own book.
- **Kept.** Since when a document is in front. Not its name.

### Who has the whole screen

Code: `SenseScreen` in `Behaviour.cs`; `ScreenState`, `Foreground`, `FullScreenPlayer` and `Kind` in `Native.cs`. Switches:
"Full-screen video" and "Reacts to the computer".

- Windows says whether a program has the whole screen or gives a presentation. If so, she reads the program name and the
  title of the window in front, and sorts it: game, browser, video player, call, slides, other.
- With "Full-screen video" on she also looks at windows that are not in front but cover a whole screen, because a player
  often does not have the focus. She reads their program name and title until she finds a player.
- **Why.** She watches a film with you, cheers when a game starts, and gets out of the way of everything else.
- **Kept.** In memory: the last program name and its kind, and for some seconds the names of the programs just looked up
  (`Native.ProcessName`). Titles are used for the sorting and then dropped.
- **Turned off.** With both switches off, names and titles are no longer read for this. She still asks Windows whether the
  screen is taken, and whether one of her own windows is in front, so that "Hides in full screen" works.

### Sound

Code: `Ambient.Sample` and `ReadPeak`. Switches: "Dances to music" and "Full-screen video".

- She asks Windows how loud the output is right now: one number, about twice a second. She does not get the sound itself, and
  the microphone is not used.
- She also asks whether a program keeps the display on. Sound together with that means a video.
- **Kept.** The last number, and how many of the last looks had sound.
- **Turned off.** The loudness is measured as long as **one** of the two switches is on. With both off it is not.

### Charger, network, drives, sound output, downloads

Code: `Happenings.Look`, `Ambient.Sample`, `Ambient.DefaultOutput`. Switch: "Charger, network and devices".

| What | How | Kept in memory |
|---|---|---|
| charger and battery | the power state Windows reports | plugged in, full, low |
| internet | Windows' own answer to "connected?"; she makes no request | yes or no |
| drives | the list of drive letters | the last list |
| sound output | the identifier of the output, and whether it is headphones | the last identifier |
| finished downloads | a file in the Downloads folder gets its final name after ".crdownload", ".part" and the like | that it happened, not the name |

- She does not open downloaded files, and does not look at what is on a drive.
- **Turned off.** All of it stops except the power state. That one is still read, because "Lighter animation on battery"
  needs it; she no longer reacts to it.

### Claude Code and Codex

Code: `Agents.cs`. Switch: "Follows Claude Code and Codex".

- Both programs write session files on your disk: Codex under `.codex/sessions`, Claude Code under `.claude/projects` in your
  user folder, or where `CODEX_HOME` and `CLAUDE_CONFIG_DIR` point. She reads what is added to them.
- She looks for marks: a task started, ended, failed, ran into Claude's limit, was stopped, waits for permission; and
  which tool is in use (such as Edit or Bash).
- To find the marks, every new line has to pass through the program, and with it the text of your conversation. The first 400
  characters of a line are held until the line ends, the bytes in a buffer of 64 KB that the next reading writes over. The
  text is not evaluated, kept on the disk, logged or sent.
- Of a Codex file she reads the beginning (256 KB at most) and evaluates only its first line, to tell your session from side
  sessions.
- Of helpers in the background she reads only whether their small meta file says "finished", and the size and date of what
  they write. Their own session files are not opened.
- If a tool is silent for long, she asks Windows whether a program called "claude" is running.
- **Kept.** In memory: file paths, how far each was read, times, and which kind of tool was used last.
- **Turned off.** No session file is watched, listed or opened.

### Instant notice from Claude Code

Code: `ClaudeHook.cs`, `Happenings.Signal`. Switch: "Instant notice from Claude Code". The setup has a
box for it, which is ticked; without the setup it is off until you turn it on.

- It adds one entry to Claude Code's own `settings.json`: when Claude Code asks for permission, it runs `Azusa.exe signal
  waiting`. That writes the word "waiting" into `signals.txt` beside the program. She reads it and empties the file.
- With the box ticked she adds the entry at her first start, or at the first start after Claude Code came to this computer.
  Without a folder of Claude Code nothing is made. If you take the entry out of the file yourself, she does not put it back.
- Before the change a copy is made beside it: `settings.json.azusa-backup`. It stays while the entry is there. It holds the
  same as your settings, secrets included if you keep any in them.
- **Turned off.** The entry and the copy are removed. If another copy of her still has an entry there, the backup stays.
- Turning off "Follows Claude Code and Codex" does **not** remove the entry. Claude Code goes on writing the signal, and she
  ignores it. Turn the notice off first.

### League of Legends

Code: `Rift.cs`. Switch: "Match events" under League of Legends (the same as "League of Legends matches" on the page Focus).

- Every eight seconds she asks Windows whether the game's program is running. Only then does she connect: once a second, to
  the list of events the game itself offers on this computer (Riot's Live Client Data).
- She reads four pages: the events, your player name, the list of players with their names and teams (to know which side
  an event belongs to), and how your own player is: alive or dead, health, level, minions, items, and which two spells you
  took (to know whether Flash is on D or on F). Nothing is read from the memory of the game.
- **Kept.** The names and teams, and those numbers about your player, in memory, until the match is over.
- **Turned off.** She neither looks for the game nor connects to it.

### Two keys during a match

Code: `GameKeys.cs`. Switch: "Flash and Recall keys" (below "Match events", under League of Legends; on unless you turn it off).

- Only while a match runs, forty times a second, she asks Windows whether two keys are down: the one Flash is on (D or F;
  none if you did not take Flash) and B, the key that takes you home. There is no keyboard hook for this, so no other key
  ever reaches this code. A press counts only while the game is the program in front, and not together with Ctrl, Alt or
  Shift (she asks about those three to know).
- **Why.** Flash used and dead a few seconds later is her favourite joke, and on your way home she dances with her ribbons.
- **Kept.** In memory only: the time of the last press of each of the two, until the match is over. No key is written down.
- **Turned off.** Nothing asks about these keys. With "Match events" off, the same.

### Whether you are there

Code: `Native.IdleMs`, `WndProc` in `Azusa.cs`, `OnSessionSwitch` in `Behaviour.cs`. No switch.

- The time since the last input, whether the computer is locked, and whether the display is off. From this she knows when to
  greet you, sleep, suggest a break, or stop drawing.
- **Kept.** In memory. The settings file holds the day and the time of the last save.

## What goes on when everything is off

| Reading | Why it stays |
|---|---|
| time of the last input | to know whether you are there |
| locked, unlocked, display off | nothing is drawn when nobody can see it |
| whether a program has the whole screen | to make room for it |
| whether one of her own windows is in front | so that her menu does not count as a program |
| power state | fewer frames on battery |
| `signals.txt` | twice a second she looks whether something is in it |
| Claude Code's `settings.json` | read at the start and when the switch is used, to know whether her entry is there; not changed |
| the pointer over her own window, and the mouse button while you hold her | to be stroked, clicked and carried |

If `settings.txt` cannot be read at the start, she does not know what you had turned off. Then assistants, music, films and
everything under "Reacts to the computer" count as off until the next start (`Settings.Watch`), and nothing is saved.

**Pause is not a privacy switch.** While she is paused she does not move or answer, and window titles, sound, power and
typing are not read. But the clipboard listener and the keyboard hook stay in place, League is still asked, and Windows still
tells her about changes in the session files and the Downloads folder. When the pause ends, old news of the computer is
thrown away; what was added to the session files is read then. To stop the watching, use the switches or close her.

## Files she writes

Beside the program:

| File | What is in it |
|---|---|
| `settings.txt` | your choices, language, her name, place and size, nature, mood and bond, which of her stories and moments came lately, days together, the last day and time, the last special day she greeted, your birthday (day and month) if you gave it |
| `settings.txt.tmp` | the same for a moment, while it is being saved |
| `setup.txt` | language and name from the setup; taken over at the first start and deleted |
| `signals.txt` | the word "waiting", see above; deleted at each start |
| `azusa.log` | technical errors with date and time. The text of an error can name a file path, and with it your user folder. Look through it before you send it to anybody. Beyond about 200 KB it starts anew |

Elsewhere:

| Place | What |
|---|---|
| Claude Code's settings folder | the entry and `settings.json.azusa-backup`, only with the instant notice |
| registry, `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` | the value `SoulDesk`, only with "Starts with Windows" |
| registry, the entry of the setup in the list of apps | folder, language, her name and the name of her icon |
| Start menu | her icon and the guide |
| desktop | her icon, if you chose it in the setup |

No window title, key, clipboard content or conversation is in any of them.

**For developers only.** `AzusaTest.exe front` prints the name of the program in front, and `AzusaTest.exe lol` prints what
the game serves, player names included. With the environment variable `AZUSA_SNAP` set she saves pictures of herself and a
text file that contains the name of a full-screen program. Do not put such output into an issue without looking through it.

## Removing everything

1. Remove her in the Windows settings under Apps. She stands there under the name you gave her, with "(SoulDesk)" behind it.
2. The setup closes her, takes her entry out of Claude Code's settings, and deletes the files above, her icons and the entry
   for starting with Windows (`installer.iss`, `[UninstallRun]`, `[UninstallDelete]`, `CurUninstallStepChanged`).

What can stay behind:

- `settings.json.azusa-tmp` beside Claude Code's settings, if a change of that file once failed half-way. Delete it.
- `settings.json.azusa-backup`, if the settings file could not be read, or another copy of her still has an entry in it.
- The entry in Claude Code's settings, if her folder has `#` or `%20` in its path. Turn the notice off in her settings before
  you remove her, look into the file, and take the entry with `Azusa.exe` out by hand if it is still there.
- Files that you put into her folder yourself.

Without the setup (a folder you built or copied): turn off "Instant notice from Claude Code" and "Starts with Windows", close
her, and delete the folder.

To start afresh and keep her: close her and delete `settings.txt`.

## Where the settings page says less

The page "Privacy" in her settings (texts in `Shell.cs`, English in `Tongue.cs`) is right in the main things. These points
are missing there or shorter than the truth, and should be added:

1. Charger, battery, internet state, drives and the sound output are not named. They stand only beside their switch.
2. For typing, the pointer and the mouse buttons are not named. The page speaks of the time of the last input alone.
3. That she knows whether the computer is locked and the display is off.
4. League: the page says "what happens in it". The names and teams of the players are read as well.
5. Windows: besides the window in front, the page names only a video player that fills the screen. To find it, she reads the
   name and title of other windows that cover a screen.
6. Assistants: the page says that conversations "are not read". More exact: the text passes through the program while it
   looks for marks, and is not evaluated or kept.
7. Claude Code's `settings.json` is read at each start, also when the instant notice is off.
8. What is kept: the days and times, her memory of stories, and the entry for starting with Windows are not named.
9. That a pause does not stop the watching.
