# Testing

There are three kinds of checks:

| | What it checks | Shows her? | Time |
|---|---|---|---|
| `AzusaTest.exe test` | rules, tables, clips, readers, settings | no | one to two minutes |
| the live trial | the real window, moved and touched by a script | yes | about 17 minutes |
| `tools/installer_check.py` | the setup: install, update, rename, remove | no | not measured |

The times come from one computer. For what the parts of the program are, see [ARCHITECTURE.md](ARCHITECTURE.md).

## Build

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This builds `Azusa.exe` and `AzusaTest.exe` and runs `AzusaTest.exe test`. It needs:

- 64-bit Windows with .NET Framework 4.x (the compiler is part of it),
- the 50 clips in `assets\`. They are not in git; the [README](../README.md) says how to get them.

`build.ps1` stops with `Build failed`, `Test build failed` or `Checks failed`. If `Azusa.exe` is running from this folder, the
compiler cannot replace it: work in another copy, or close her with her menu.

## The commands of AzusaTest.exe

Run it from the folder that holds `assets\`, `layout.txt` and `src\`. The exit code is 1 when a check fails or a command ends
with an error.

**Always give a command from this list.** Without one, or with an unknown word, `AzusaTest.exe` starts her like `Azusa.exe`
does.

### Checks

| Command | What it does |
|---|---|
| `test` | all checks; stops at the first failure; the report also goes to `checked.txt` |
| `part 1` | clips, room at the edge of the screen, short movements, blending |
| `part 2` | moods |
| `part 3` | answers, stories, lines |
| `part 4` | hand and typing, assistants, events, copy and paste, League, settings, kept news, languages, decoder |
| `moods` | mood, answers, stories and lines; lists **every** failure |
| `pack [height]` | every frame of every clip comes back from its packed form pixel for pixel (height 741 if none is given) |

`test` and `part 4` read the source as well: they look for calls that could read the clipboard or the keys, and for Arabic
texts without English.

### Pictures and numbers for work on clips

Clip numbers above 50 are the short movements in `Act.cs`. [CLIPS.md](CLIPS.md) says how to use the results.

| Command | What it does |
|---|---|
| `render clip frame height out.png` | one frame on a dark background |
| `sheet clip height out.png` | twelve frames side by side; a short movement as it is played |
| `fade clip clip height out.png` | how the end of one clip passes into the beginning of another, on white and on dark |
| `still clip frame out.png` | one frame at full size on flat green, as a start or end picture for a new film |
| `loop clip` | where the clip could repeat without a jump, and its calmest frames |
| `icon azusa.ico` | writes the icon of the program |

### Her mood over a day

```
AzusaTest.exe mood [0-6|all] [productive|ignored|poked|gaming|failing|restart]
```

Runs the real `Mind.cs` through an invented day of 16 hours and prints feeling, levels and reason every half hour and at every
change. The number is the nature, in the order of `Mind.Personalities`. Without arguments: nature 0, `productive`.

### Looks at the real computer

These read what is really there. Their output can be private: look through it before you share it.

| Command | What it does |
|---|---|
| `clipwatch [seconds]` | installs the keyboard hook and tells what it makes of your copying and pasting (60 seconds). Shows only the kind |
| `front [seconds]` | the name of the program in front and what she takes it for, once a second (30 seconds) |
| `lol` | what League of Legends serves right now, player names included |
| `screen` | whether "a program keeps the display on" can be read |
| `hook check` | whether Claude Code's `settings.json` can be read and written back unchanged; changes nothing |
| `hook on`, `hook off` | **changes Claude Code's settings** |

Set `CLAUDE_CONFIG_DIR` to a test folder before you use `hook on` or `hook off`.

`Azusa.exe signal waiting` and `Azusa.exe unhook` are not checks. The hook and the uninstaller use them.

## Running parts side by side

The four parts do not depend on each other. This runs them at the same time:

```powershell
$runs = 1..4 | ForEach-Object {
    $p = Start-Process .\AzusaTest.exe -ArgumentList 'part', $_ -PassThru -NoNewWindow -RedirectStandardOutput "$env:TEMP\part$_.txt"
    $null = $p.Handle      # without this the exit code is lost
    $p
}
$runs | Wait-Process
$runs | ForEach-Object { $_.ExitCode }      # four times 0
Get-Content "$env:TEMP\part?.txt" | Select-String 'FAILED|PART'
```

The decoder check in part 4 plays in real time. If it fails on a busy computer, run part 4 alone before you look for a fault.

## The live trial

The trial (`Trial.cs`) starts the real program. A script takes her through all clips, taps, leading, carrying, throwing,
assistants, copy and paste, a match, films, sleep, stories and a locked computer, and checks each step.

What is real: the window, decoder, drawing, the code for the hand, the session files and `signals.txt`. What is invented: the
mouse, idle time, typing, clipboard, sound, charger, devices, screen state and the match. The mouse is not moved, no key is
pressed, and settings are not saved.

**Run it in a copy of the folder.** She deletes `signals.txt` beside her program at each start and writes `azusa.log` there.
Session files must not be the real ones. Use a new PowerShell window in the project folder, and close it afterwards, so that
the variables are gone:

```powershell
$repo = (Get-Location).Path
$copy = Join-Path $env:TEMP ('souldesk-trial-' + (Get-Date -Format yyyyMMdd-HHmmss))
New-Item -ItemType Directory "$copy\run", "$copy\claude\projects\trial", "$copy\codex" | Out-Null
Copy-Item "$repo\Azusa.exe", "$repo\layout.txt" $copy
cmd /c mklink /J "$copy\assets" "$repo\assets"        # a link: the clips are large

$env:AZUSA_TRIAL = "$copy\run"
$env:CLAUDE_CONFIG_DIR = "$copy\claude"
$env:CODEX_HOME = "$copy\codex"
Start-Process "$copy\Azusa.exe" -Wait

Get-Content "$copy\run\trial.txt" | Select-String 'FAIL|checks,'
cmd /c rmdir "$copy\assets"                           # takes away the link only
```

- **Remove the link first, and only with `rmdir` as above.** A recursive delete of the folder could follow the link and delete
  the real clips.
- She is visible while the trial runs, and in front of other windows. Clicks on her do nothing. Do not use her tray icon, and
  leave the computer unlocked.
- She may run beside a copy the user has open: a trial has its own lock. Two trials can run at once if each has its own copy.
- The result is `trial.txt`, one line for each check (`PASS` or `FAIL`), and a last line with the numbers. It is written at
  the end; if she is closed early, there is none. The exit code says nothing.
- **A trial that ends after seconds has not passed.** Usually `claude\projects\trial` is missing: then there is one line, and
  it is a failure.
- A failure names the state: clip, last words, place, time. The trial draws the same random numbers each time, but it runs in
  real time, so a busy computer can change an outcome. Run it again before you decide.

For work on one part, set `AZUSA_TRIAL_PART` as well: `carry`, `sweep` or `extra`; any other value runs the throws. Before you
offer the change, run the whole trial.

### Pictures without a screenshot

To see her windows, set one of these in the same kind of copy. She must not be running already.

- `AZUSA_PREFS` = a folder: the settings pages, the mood panel and the menu (as it opens, with a line under the pointer, and its two lists) in both languages, then she closes.
- `AZUSA_SNAP` = an existing folder: what the window and bubble show, every 1.5 seconds. It works together with the trial.
- `AZUSA_DEMO` = `1`: she goes through her interactions by herself and closes.

## The setup

```
python tools\installer_check.py <project folder> <empty working folder> [<tag of version 1.3>]
```

It needs Python on Windows, Inno Setup 6 in its usual folder for one user, a built `Azusa.exe`, and the tag `v1.3` in the
repository. It builds small setups without clips, really installs and removes them, and looks at the icons, the entry for
starting with Windows and her name: once in a folder with plain letters and once with Arabic letters. It never starts her. It
ends with `INSTALLER OK` or `FAILED: n`, and exit code 0 or 1.

- It puts icons beginning with `Zz` on your desktop and in the Start menu and removes them at the end.
- The small setups share one Start menu entry, "SoulDesk guide", with the real one. If SoulDesk is installed for your Windows
  user, use another user or a virtual machine.
- Start it from PowerShell. Never run a setup from Git Bash: it turns `/VERYSILENT` into a path.

## Writing a check

A check is a sentence that must be true, and `Check(bool, string)` in `Tests.cs`. The sentence is what you read when it fails,
so write what she promises, not what the code does. This one is from `Pulls`:

```csharp
// Typing: ten seconds of steady key beats, pauses under 2.5 s allowed, over once the keys stop.
var ambient = new Ambient();
long t = 100000;
for (; t < 109000; t += 300) ambient.Beat(t);
Check(!ambient.Typing, "nine seconds of typing is not enough yet");
for (; t < 111000; t += 300) ambient.Beat(t);
Check(ambient.Typing, "ten seconds of typing is noticed");
```

The pattern:

1. Take the part that decides, without a window.
2. Give it an invented time and invented events. Do not wait in real time if it can be avoided.
3. Check both sides of the limit: just before it nothing happens, just after it something does.

Ready-made means: `NewMind` (a mind with a clock you set), `Mind.Put` and `Mind.Settle` (a feeling to start from),
`ClipWatch.Pretend`, `FakeLeague`, the folder and the signal file that `Happenings` is given. Files go into a folder of their
own below the temp folder and are deleted in `finally`.

A correction of a fault: write the check first and see it fail, then correct the code and see it pass. For a rule about a
table (every line, every story, every clip), let the check go through the whole table, so that later entries are covered too.

A new group of checks is a function that ends with `Say("... ok")`. Add it in `Tests.Run` twice: under `test` and in one of
the parts.

A step of the live trial looks like this:

```csharp
said = null; trialThing = Happenings.Drive;
foreach (int w in Wait("the next event cuts the first one short", () => Fits(Mind.On.NewThing) && said == "drive", 2000)) yield return w;
```

`Wait` passes as soon as the condition is true, `Stay` only if it stays true for the whole time, `Expect` looks once. Use
`Fits` for answers that depend on her feeling: it accepts every clip in that cell of the table.

## What checks cannot tell

- **Whether it is sweet or annoying.** Have her on the screen for some hours.
- **Whether a film is good.** Checks notice empty frames, cut edges and missing poses. They do not see a changed face, a wrong
  hand, an uncovered leg or something other than tights under the skirt. Look at every new film frame by frame.
- **How a real hand feels.** The trial moves like one, but it is a script.
- **Real devices and programs.** Charger, headphones, films and matches are invented in the trial.
- **Other computers:** several screens, other scalings, Windows 10. A check that passes here says nothing about them.
- **Performance.** The decoder check only finds stalls. Measure as described in
  [HOW-WE-WORKED.md](HOW-WE-WORKED.md#how-performance-was-measured).

When you report a change, say what you measured, what you only read in the code, and what you did not try.
