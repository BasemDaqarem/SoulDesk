# Roadmap

What is there, what could come next, and what is known to be unfinished. Ideas are not promises. Whoever wants to build one
opens an issue first and says what changes for the person who has her on the screen.
[ACCEPTABLE-USE.md](../ACCEPTABLE-USE.md) holds for every idea on this page.

Signs: **done**, **partly** (something of it exists, the rest is open), **open**.

## Present state

Counted in the code of version 1.4:

| What | Number | Where |
|---|---|---|
| film clips | 40 | `Act.Files` in `Act.cs`, `layout.txt` |
| short movements cut out of them | 33 | `pieces` in `Act.cs` |
| stories she tells by herself | 125, in nine kinds | `Scenes.All` in `Scenes.cs`, `Mind.Family` |
| feelings | 8 | `Mind.Band` |
| natures | 7 | `Mind.Personalities` |
| small moments of her own | 59 | `Mind.Moments` |
| lines | 1626 under 528 keys (counted by `AzusaTest.exe`) | `Lines.cs` |

She also walks, is carried and thrown by the mouse, answers differently in each feeling, follows Codex and Claude Code,
reacts to the computer, to films and to League of Legends, and has menu and settings in Arabic and English.

## Ideas in code only

These need no new film.

| # | Idea | State | What it means |
|---|---|---|---|
| 1 | Quiet control | partly | "Activity" has three steps for how often she does something by herself, and she can be told not to act by herself. Open: a finer slider, and a mode that lets only the assistants through |
| 2 | Finer results from Claude Code | partly | End, failure and helpers in the background are read from the session files. Open: more hook entries, `Stop` for an immediate celebration, `PostToolUse` to tell passed tests from failed ones, `SubagentStop` to count helpers |
| 3 | Pomodoro timer | partly | A break is suggested after 30, 50, 75 or 100 minutes of steady work. Open: a timer started from the menu; she works beside you, celebrates, and says when to go on |
| 4 | Reminders | open | "Remind me in 20 minutes" from the menu: she waves and says the text at that time |
| 5 | A hot computer | open | High processor load for a minute: she complains. It falls: she is relieved. Needs a switch and a line in [PRIVACY.md](PRIVACY.md) |
| 6 | Volume | open | Muted, or turned up a lot: a short remark |
| 7 | Several screens | partly | She can be dragged from one to another, and her place is kept. Open: walking and flying across the border, a size for each screen, different scaling |
| 8 | Click-through | partly | In a League match clicks go through her. Open: a switch for it at any time, and a shortcut to get her back |
| 9 | Voice | open | English lines spoken by the voice that comes with Windows, off by default |
| 10 | Settings window | **done** | Nine pages with every option |
| 11 | Quiet hours | open | No talk and no movement of her own between two hours you choose |
| 12 | Memory of the day | partly | The mood panel shows what is left of yesterday. Open: a summary in the evening, with finished tasks, hours of work and pats |

## Ideas that need films

Read [PROMPTING.md](PROMPTING.md) before you write a prompt, and [CLIPS.md](CLIPS.md) before you cut a film. In every scene
her legs are covered by opaque mauve tights, and her skirt hangs still and stays down. That holds for falling, walking fast
and sitting too. If the generator lifts the skirt, the film is refused.

| # | Idea | State | Films |
|---|---|---|---|
| 1 | Falling: let go in the air, she drops and lands at the bottom of the screen | open | A1, A2 |
| 2 | Her head and eyes follow the pointer | open | B1 to B4 |
| 3 | She turns round when the walking direction changes, instead of a cut | open | A3 |
| 4 | Sitting as a state: she sits down, stays, stands up | partly: a stool for low feelings and a shelf for calm ones and for waiting; no film of sitting down and standing up | C1 to C3 |
| 5 | Sitting on the edge of a window or the taskbar | open | C1 to C3, and code that finds windows |
| 6 | A movement of her own for "waiting for your answer" | partly: she waves, then sits and waits | D1 |
| 7 | Answers of their own for events that borrow a general clip | partly: see the list | D2 to D7 |
| 8 | Special days | partly: greetings for New Year, Ramadan, both Eids and a birthday, with general clips | E1 to E3 |
| 9 | Hiding and peeking from the side of the screen | open | F1 |
| 10 | A quick walk when she is pulled along quickly | open | A4 |

### Rules for all films

- The same character, clothes and hair as in the pictures in [reference](reference).
- Upright, 24 frames a second, the whole body in the picture with room on every side. The clips are 768 x 1152.
- Flat green background without a gradient. Not white or cream: her sleeves are cream, and a cream background cost them holes
  in clip 15.
- No shadow on floor or wall, steady light, fixed camera.
- The same size and the same line for her feet in every film.
- Begin and end in the standing pose, so that the fade is soft. A loop has the same first and last frame.
- Nothing leaves the picture, and nothing moves so fast that her hands blur.

The lengths below are what she needs of a film. The ready prompts in [the library](prompts/README.md) ask for longer films.

### A. Movement

| Sign | Film | Length | Notes |
|---|---|---|---|
| A1 | falling | 1 to 2 s, loop | Upright, feet together below her, arms a little out for balance, surprised face. Her hair may lift a little. **The skirt stays down**; if needed she holds it with both hands |
| A2 | landing | 2 to 3 s | Lands on both feet, bends her knees a little, straightens to the standing pose. No deep crouch |
| A3 | turning | 1 s each way | From walking right to walking left, and back |
| A4 | walking quickly right and left | 2 s, loop | Short steps, no run: a run throws the skirt about. The same line for her feet as in walking |

### B. Following the pointer

| Sign | Film | Length | Notes |
|---|---|---|---|
| B1 | looks right | 1.5 s | From the standing pose, then holds the look. Her feet do not move |
| B2 | looks left | 1.5 s | the same |
| B3 | looks up | 1.5 s | the same |
| B4 | looks down | 1.5 s | the same |

### C. Sitting

| Sign | Film | Length | Notes |
|---|---|---|---|
| C1 | sits down | 2 s | From standing to sitting on an edge, knees together, the skirt over them |
| C2 | sits | 4 to 6 s, loop | Breathing, her feet swing slightly, her knees stay where they are |
| C3 | stands up | 2 s | From sitting to the standing pose |

### D. Answers to events

| Sign | Film | Length | For | State |
|---|---|---|---|---|
| D1 | taps on the screen and points | 3 s | an assistant waits for your answer | open |
| D2 | looks at her phone, sad | 3 s | the internet is gone | open |
| D3 | puts headphones on and nods | 4 s, loop | headphones, music | open |
| D4 | yawns and stretches, standing | 3 s | late hours, breaks | partly: clip 35, her eyes fall shut while she stands |
| D5 | dizzy | 3 s | after shaking | open: a general clip is used |
| D6 | cross, turns her face away | 3 s | too many clicks | partly: clip 37, arms folded, her face turned away; used in her own stories and looks, not as the answer to clicks |
| D7 | tired, then refreshed | 2 x 3 s | low battery, charger connected | open |

### E. Special days

| Sign | Film | Length |
|---|---|---|
| E1 | a cake with a candle | 4 s |
| E2 | a Ramadan lantern | 4 s |
| E3 | an Eid greeting with balloons or a present | 4 s |

### F. Others

| Sign | Film | Length | Notes |
|---|---|---|---|
| F1 | peeks in from the side | 3 s | Her upper half comes in from the side and goes back. Filmed in one direction and mirrored |

Suggested order: A1 and A2, then B1 to B4, C1 to C3, D1, and the rest as you like.

### Scenes for her feelings

[prompts/moods.md](prompts/moods.md) holds sixteen more scenes. Three of them were filmed: standing with a calm face
(clip 33), waiting for somebody (34), tired on her feet (35). Clips 36 to 40 came later and cover others in
their own way: small low looks (36), arms folded (37), sad (38), small glad looks (39), clapping for joy (40).

Still missing for the small looks between two things she does: a glance to the right and one to the left, and a puzzled look,
all with the face and hair of the standing clip.

## Further ideas

- Climbing up the side of the screen or holding on to a window. Many films, and code for collisions. The rule about the skirt
  makes this hard.
- Clothes for a season or a time of day, as modest as the present ones. Every clip would have to be made again.
- A second companion, and the two do something together.
- Weather. It needs an internet connection, and the program has none. It would have to be off by default, ask first, and be
  named in [PRIVACY.md](PRIVACY.md).

## Open points in what exists

Found in reviews and still in the code. All are rare or small.

| Point | Where |
|---|---|
| Thrown towards a second screen she bounces off the border between the two | `Glide` in `Input.cs` |
| A size chosen on a large screen is lost on a smaller one; dragged to a lower screen, her feet can hang below its edge | `Refit`, `Keep`, `SaveState` in `Azusa.cs` |
| A program that writes the clipboard twice makes one copy count as two | `Look` in `ClipWatch.cs` |
| An old, large session file that appears as a new one is read from the beginning: a short stop, and a late celebration | `Probe` in `Agents.cs` |
| A prompt that quotes `[Request interrupted by user` near its beginning counts as an interruption | `ReadClaude` in `Agents.cs` |
| A failed change of Claude Code's settings leaves `settings.json.azusa-tmp` behind | `Set` in `ClaudeHook.cs` |
| Some seconds of silence from the game count as the end of a match | `Poll` in `Rift.cs` |
| Touched within three seconds before the display goes off, she goes on drawing | `Tick` in `Azusa.cs` |
| With a second task running, "done while you were away" can come late | `missed` in `Behaviour.cs` |
| 29 February cannot be chosen as a birthday the first time in most years, and is greeted only in leap years | `AskBirthday` in `Events.cs`, `Occasions` in `ClaudeHook.cs` |
| The privacy page in the settings is shorter than [PRIVACY.md](PRIVACY.md) | `Shell.cs`, `Tongue.cs` |
| The setup has no paid signature, so Windows may warn | `installer.iss` |

What was never tried on a real computer stands in [HOW-WE-WORKED.md](HOW-WE-WORKED.md#known-open-points).
