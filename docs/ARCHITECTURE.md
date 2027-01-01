# Architecture

SoulDesk is one Windows program, `Azusa.exe`, written in C# 5 on .NET Framework 4.x with WinForms. There is no project file
and no package: `build.ps1` compiles every file in `src/` with the compiler that ships with Windows. The same files are
compiled twice, once as `Azusa.exe` (a window, no console) and once as `AzusaTest.exe` (a console program for the checks).

Beside the program lie `assets\01.az` to `assets\50.az` (her clips) and `layout.txt` (where each frame stands in the window).

## Where to begin reading

1. `Azusa.Tick` in `Azusa.cs`: one step of everything. Most of the program hangs from this function.
2. `Think`, `Sense` and `React` in `Behaviour.cs`: how something that happened becomes a clip and a line.
3. `Next` in `Behaviour.cs`: what follows when a clip ends.
4. `Act.cs`: the names of the clips, and which part of each is played, repeated or left out.
5. `Mind.Feel` and the table `answers` in `Mind.cs`: what an event does to her feelings, and what she answers.

After that, read only the file you need. [MOODS.md](MOODS.md) goes deeper into feelings and stories, [CLIPS.md](CLIPS.md) into
clips.

## The files of src

`partial` marks the files that together form the class `Azusa`, her window.

| File | What it does |
|---|---|
| `About.cs` | name and version that Windows shows for the program |
| `Act.cs` | the clips by number and name; `pieces`, the short movements cut out of them; `Range`, `Loop`, `Swing`, `Skip`: which frames are played |
| `Agents.cs` | follows the session files of Codex and Claude Code: started, finished, failed, limit reached, waiting, stopped, helpers in the background |
| `Ambient.cs` | sound level, video running, charger and battery, typing rhythm, how long the user has been at work |
| `Azusa.cs` (partial) | the window: `Main`, start and end, `Tick`, the playhead, drawing, size and place, saving; snapshots and the demonstration |
| `Behaviour.cs` (partial) | what she decides: reactions, stories, how often she talks, films, copy and paste, being left alone, walking |
| `ClaudeHook.cs` | `Occasions` (birthday, New Year, Eid, Ramadan) and `ClaudeHook` (adds or removes her entry in Claude Code's settings) |
| `Clip.cs` | reads the `.az` files: `Clip`, the decoded `Frame`, its tight form `Packed`, reused memory (`FramePool`, `Scratch`), the scaler `Resampler` |
| `ClipWatch.cs` | notices copy, cut, paste and screenshots; never opens what was copied |
| `Events.cs` (partial) | the small part of the window that belongs to events: special days, the hook switch, the birthday window |
| `Happenings.cs` | drives, internet, downloads, sound output, a document in front, the signal of the hook; one queue for all of them |
| `Input.cs` (partial) | the mouse: taps, stroking, holding, leading, carrying, throwing |
| `Lines.cs` | everything she says, and `Pick`, which chooses a line in the colour of her feeling and avoids the last ones |
| `Mind.cs` | her inner state: levels, feelings, natures, moments of her own, the table of answers, the choice of stories |
| `Native.cs` | calls to Windows, and what kind of program is in front; `Surface`, the bitmap the window shows |
| `Player.cs` | `Player` (decodes frames in the background and keeps them) and `Pacer` (wakes the window when a frame is due) |
| `Menu.cs` | the menu under the right mouse button and at the tray icon (`PetMenu`), drawn by the program itself in the look of the settings window |
| `Prefs.cs` | the settings window and its building blocks (`Pref`, `PrefPage`), drawn by the program itself |
| `Rift.cs` | reads the event list of a running League of Legends match on the same computer |
| `Scenes.cs` | the little stories she tells by herself: steps, kinds, conditions |
| `Settings.cs` | `Settings` (a `key=value` file, saved safely) and `Log` (`azusa.log`) |
| `Shell.cs` (partial) | menu, tray icon, mood panel, the pages of the settings, starting with Windows |
| `Tests.cs` | the commands of `AzusaTest.exe` and all checks; `FakeLeague`, an invented match |
| `Tongue.cs` | Arabic and English texts of the windows, and her name |
| `Trial.cs` (partial) | the live trial: a script that takes the real window through its behaviour and checks it |
| `Ui.cs` | the speech bubble (`Bubble`), the mood panel (`MoodPanel`), shared colours (`Look`) |

## Threads and time

| Thread | Work |
|---|---|
| window thread | everything she decides and draws. Her state (`Azusa`, `Mind`) belongs to it |
| `decode` (`Player.Work`) | reads and scales frames; below normal priority |
| `pacer` (`Pacer.Run`) | waits on a high-resolution timer and posts `WM_TICK` to the window |
| `clipwatch` (`ClipWatch.Run`) | keyboard hook and clipboard listener, with a message loop of its own, so that no key press waits for the window |
| `rift` (`Rift.Run`) | asks the game: every second while it runs, otherwise every eight seconds whether it runs |
| callbacks of Windows | file watchers (`Agents.Mark`, `Happenings`) and `OnSessionSwitch` |

The other threads never touch her state. They leave a note: a queue under a lock (`Happenings.Post`), a set under a lock
(`Agents.pending`), `ClipWatch.news`, or one number (`sessionEvent`). The window thread collects the notes in `TakeEvents`.

`clock` is a `Stopwatch` in milliseconds and the time base of the window. `Mind` uses real time (`Mind.Clock`), so that a
night with the program closed counts too. There is no animation timer: `Tick` returns the time at which it wants to run again,
and the pacer wakes it then. Inside `Tick` slower work has its own rhythm:

| Every | What | Where |
|---|---|---|
| step | hand, taps that are complete, typing rhythm, playhead, drawing | `Tick`, `Think` |
| 450 ms | the senses: `Sense` (assistants, sound, screen, events) | `PollMs` |
| 1 s / 20 s | known session files / the list of session files | `Agents.Probe` |
| 2 s | feelings move on (`Mind.Advance`) | `Think` |
| 2 s | drives, connection, sound output, document in front | `Happenings.Take` |
| 5 min | settings and mood are saved | `nextSave` |

While she is hidden, or the computer is locked or its display is off, `Tick` runs every 450 ms and draws nothing.

## From an event to a reaction

```
Windows, files, game, clipboard
  -> Agents / Ambient / Happenings / Rift / ClipWatch      what happened, as a number
  -> Sense -> TakeEvents                                   collected; what the user turned off is dropped here
  -> HeldBack                                              nobody can see her now? kept for later
  -> HelperEvent (assistants) or React (everything else)   which row of her table, and which line
  -> Mind.TaskEvent / Mind.Answer                          the clip that suits her feeling
  -> Answer -> Play + Tell -> Say                          clip on the screen, words in the bubble
```

- `HeldBack` keeps news while she is in the user's hand, hidden, or the computer is locked. Of two news about the same thing
  only the newer one is told (`SameKind`).
- `Mind.answers` has a row for each kind of event (`Mind.On`) and a column for each group of feelings (`Mind.Side`). A cell is
  a small pool of clips; an empty cell means that a word is the whole answer.
- **The feeling is taken before the event changes it** (`Mind.Take`, `AnswerTone`). The clip and the words both go by it, so
  they agree.
- `Tell(key)` picks the line, and the table `feltBy` says which event `Mind` then feels. Taps, strokes and tasks are felt
  inside `Mind`.
- An answer can have a second half (`Mind.Then`, `follow`): it comes after the clip, unless something else begins first.
- When a clip ends, `Next` decides: the second half of an answer, an open question of an assistant, the match, the film, the
  laptop, the book, the next step of a story, or standing.

`Lead` settles what she stays with when several things go on at once: the user's choice first, otherwise the match, the film
on the whole screen, the assistant. A film in a window comes after these.

## From a clip to the screen

An `.az` file is a chain of frames, each a JPEG with the colours and a grey PNG with the transparency. `Clip` notes where each
frame begins when the program starts and reads it only when it is needed. The clips run at 24 frames a second (`Clip.Fps`).

1. `Playhead` turns the time into a frame number. It knows the four ways a clip can run: once through, a loop (`Act.Loop`),
   swinging between two frames (`Act.Swing`), and with a middle part left out (`Act.Skip`).
2. `Request` tells the `Player` the present frame and the next six (`Lookahead`), across loops and into the likely next clip.
3. The decoder thread calls `Clip.Read`: decode, multiply colour by transparency **before** scaling (so that no backdrop
   colour bleeds into an edge), place by `layout.txt`, scale, crop. The result is stored as `Packed`.
4. `Present` takes the newest ready frame (`Player.PaintLatest`). If none of the new clip is ready, the last picture stays. A
   change of clip is a cross-fade of 165 ms (`FadeMs`, `Blend`).
5. `Surface.Present` hands the bitmap to Windows (`UpdateLayeredWindow`). The window is transparent for each pixel, so the
   mouse reaches her only where she is drawn.

A short movement has a number above `Act.Files` and no file of its own. It is played from the file it was cut from
(`Act.Source`), and both share their frames in memory (`Player.Key`).

**Memory.** Frames are kept for the present window size. The budget is 128 MB (`CacheBytes`); the clip in use may take more,
up to 320 MB (`Player.Most`), because a loop that does not fit would be decoded again on every pass. Rarely used frames go
first (`Evict`). After a minute in which nobody can see her, all frames are given back (`Player.Forget`).

## What she does by herself

When nothing happens, `Next` begins a story: `Mind.Plan` picks one from `Scenes.All` that suits her feeling, nature, energy
and bond. `SceneStep` plays it step by step. Any other clip ends the story at once, and it is not taken up again. Between
stories she takes a short look now and then (`Glimpse`). `Chats` limits how often she adds a word of her own: gaps, and a
number an hour that depends on the pace setting. News is not limited in this way.

When the user is away, `LeftAlone` lets her become bored, fall asleep and wake up again.

## The mouse

`Input.cs` has one path: `Press`, `Drag`, `Release`. `Release` decides what a press was: a carry, a long press, or a tap. (Held
still for longer, she answers before the button comes up: `WatchPress`.) Taps are counted and answered when no further one
follows within 350 ms (`ResolveTaps`).

A drag along the ground leads her: she walks, and her stride follows the distance, not the clock (`LedFrame`), so her feet do
not slide. A steep drag lifts her. `Throw` measures the hand when it lets go; `Glide` moves her on, slows her and lets her
bounce off the edges. `Handled` measures shaking.

The limits of the screen are measured at the figure, not at her wider window (`Reach`, `SideRoom`, `Room`).

## Codex and Claude Code

`Agents` watches the folders in which both programs keep their session files (`.codex\sessions` and `.claude\projects` in the
user's profile, or below `CODEX_HOME` and `CLAUDE_CONFIG_DIR`). What was written before she started is history and is skipped.
Of each new line only marks are looked at: its kind, how the turn ended, and the name of the tool.

- Codex: `ReadCodex` looks for `task_started`, `task_complete`, `turn_aborted`, `error` and the two approval requests. Side
  threads that Codex opens for itself are left out (`Thread`).
- Claude Code: `ReadClaude` looks for prompts, tool requests, the end of a turn, errors and interruptions.
- Claude's limit: a failed request that Claude Code marks `"error":"rate_limit"` is not a failed task but `Limited`. The
  session and the helpers it was waiting for stop counting as busy at once, so she gets up from her laptop, and she says
  that the limit is reached, with a sad answer of its own (`Mind.On.Limit`, the lines "limit"). It is told once in ten
  minutes (`LimitTellMs`); a prompt that runs into it again only ends her work. What is written in the 20 seconds after
  it starts nothing (`LimitHushMs`). Codex is not covered: its error entry does not say what kind it is.
- Helpers in the background: when a turn ends while its helpers still work, she stays at her laptop. Their marker files and
  sizes are looked at, not their text (`Team`, `Live`, `Look`). There is one celebration for the whole job.
- A silent session stops counting as busy after a time (`StaleMs`, `CodexStaleMs`, `ToolMs`).

**The hook.** Without it, a tool request that stays unanswered for 25 seconds is taken for a question to the user
(`Agents.Infer`, `AskMs`). With "Instant notice from Claude Code" turned on (the setup's box, `ClaudeHook.Start`), `ClaudeHook.Set` adds one entry to Claude Code's
`settings.json`. Claude Code then runs `Azusa.exe signal waiting`, which writes a word into `signals.txt` and ends. The
running program reads it in `Happenings.ReadSignals`. The edit leaves all other entries as they are, checks that the new text
can be read back, and makes a copy of the old file. The uninstaller runs `Azusa.exe unhook`.

## League of Legends

While a match runs, the game serves a list of its events at `https://127.0.0.1:2999` on the same computer. `Rift` reads it and
posts what concerns the player into the queue of `Happenings`. If several things happen in one look, the most important one
counts (`Rank`). A match that was already running is joined quietly. During a match clicks pass through her to the game
(`clickThrough`).

`Rift` takes its connection as a function, so the checks and the trial use an invented match.

## Full screen, films, a locked computer

`SenseScreen` asks Windows whether a program has the whole screen, and `Native.Kind` what kind it is (from its name and window
title).

| What has the screen | What she does |
|---|---|
| a film (a video player, or a browser with a video running) | small seat in the corner (`EnterFilm`, `FilmSeat`), back to her place afterwards (`LeaveFilm`) |
| a game | cheers once (if she reacts to the computer), then hides |
| a League match she can read | stays, clicks pass through |
| a call, a presentation, anything else | hides (`StepAside`) |

Hiding and the seat beside films are settings (`quiet`, `film`). When the computer is locked or the display is off, nothing is
drawn. On unlocking the hello comes first, the kept news after it.

## Pause

`Paused` replaces the whole step. She stands still, answers nothing, and can only be moved. She still makes room for
full-screen programs. When the pause ends, its length is added to every running time (`Tick`), and old news of the computer is
dropped (`Happenings.Forget`).

Pause is not a privacy switch: see [PRIVACY.md](PRIVACY.md).

## Settings and files

`LoadState` reads the settings and `SaveState` writes them: when something is changed in the settings, soon after she was
moved, every five minutes, when the computer is locked, and at the end. `Settings.Save` writes a second file first and then
swaps the two. If the file cannot be read at the start, nothing is saved in that run and nothing is watched
(`Settings.Unread`, `Settings.Watch`).

| File beside the program | Use |
|---|---|
| `settings.txt` | choices, place, name, and her state: the entries `mood`, `life` (stories and moments), `hurt`, `days` |
| `setup.txt` | language and name from the setup; taken over once by `Tongue.Load`, then deleted |
| `signals.txt` | the note of the hook; deleted at each start |
| `azusa.log` | technical errors (`Log.Write`); begins anew after 200,000 bytes |
| `checked.txt` | the last report of `AzusaTest.exe test` |

She must be able to write into her folder, so the setup installs for one user, without administrator rights.

## Name and languages

- The windows are written with their Arabic text in the source. `Tongue.T("...")` returns it in the chosen language, with her
  name in it. The English texts are in the table `words` in `Tongue.cs`. A check fails if one is missing.
- What she says is English only (`Lines.cs`). `{name}` in a line becomes her name.
- `Tongue.Call` sets the name, `Tongue.Clean` makes it one short line. After a change of name or language, `Reworded` builds
  the menu and windows anew.
- The title of her window is always `Azusa`. The setup finds the running program by it.

## Conventions

- **C# 5**, because that is what the compiler of Windows knows. [AGENTS.md](../AGENTS.md) lists what is missing.
- One class for the window, split into `partial` files by subject. Helpers that need no window are classes of their own, so
  they can be checked alone.
- Dense lines. Comments say *why*. Names of durations in milliseconds end in `Ms`.
- Clips and events are `const int`, not `enum`: they index tables and files.
- Anything read from Windows, a file or a clock can be replaced from outside (`Mind.Clock`, `ClipWatch.Pretend`,
  `Agents.Alive`, the constructor of `Rift`).
- An error in one step is written to the log, and the next step goes on (`WndProc`).
- Only one copy runs at a time (a named mutex in `Main`). A trial has a mutex of its own.

## Environment variables

They are for development. With `AZUSA_TRIAL`, `AZUSA_PREFS` and `AZUSA_DEMO` the settings of the user are read but not saved.

| Variable | Meaning |
|---|---|
| `AZUSA_TRIAL` | a folder: run the live trial and write `trial.txt` there. See [TESTING.md](TESTING.md) |
| `AZUSA_TRIAL_PART` | only one part of the trial: `carry`, `sweep` or `extra`; any other value runs the throws |
| `AZUSA_PREFS` | a folder: draw the settings pages, the mood panel and the menu with its two lists in both languages as pictures into it, then close. `menu.txt` says whether Windows took the round corners, which the pictures cannot show |
| `AZUSA_SNAP` | an existing folder: every 1.5 seconds save what the window shows, and a line of state in `snap.txt`; 40 at most. Settings are saved as usual |
| `AZUSA_DEMO` | `1`: she runs through her interactions by herself, then closes. No mouse is moved |
| `CODEX_HOME`, `CLAUDE_CONFIG_DIR` | where Codex and Claude Code keep their files. They belong to those programs; the checks set them to test folders |

`snap.txt` can contain the name of the program in front. Look through it before you share it.

## Performance

She is on the screen all day, so every measure here has a reason. How they were measured is in
[HOW-WE-WORKED.md](HOW-WE-WORKED.md#how-performance-was-measured).

| Measure | Why |
|---|---|
| `Pacer` with a high-resolution timer | a normal timer has steps of about 15.6 ms; frames would last 31 and 47 ms in turn |
| `Tick` says when it is needed next | no work between two frames |
| while she is led, a step every 16 ms (`Led` in `Tick`) | her stride follows the hand; by the clock the next frame would always be overdue |
| decoding on a thread of its own, six frames ahead | the window never waits for a picture |
| Windows imaging codecs, own scaler limited to the part that has a figure | several times faster than GDI+ |
| `Packed` | nothing is lost, and about twice as many frames fit into the same memory |
| `FramePool`, one `Surface` for each size | large arrays that are thrown away are collected late and pile up |
| `Player.Step` | if a frame takes longer to prepare than to show, only every second to fourth is prepared, and movement goes on |
| `Player.MinStep = 2` on battery | half as many new frames; the user can turn it off |
| nothing drawn while unseen, frames given back after a minute | processor time and memory for what hides her |
| `Native.ProcessName` asks one process and remembers it briefly | listing all processes costs milliseconds each time |
| unchanged session files are not opened (`Agents.Poll`) | they are looked at every second |

If you change one of these, compare the pictures before and after. Faster must not mean different.
