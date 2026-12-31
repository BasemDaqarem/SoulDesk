# From a film to a movement of hers

A film of her in front of a green screen becomes a clip: a file `assets\NN.az`. A movement is a whole clip, or a piece of one.
This page explains the file, the tools, the measuring, and every place that has to know a new clip.

Read [ACCEPTABLE-USE.md](../ACCEPTABLE-USE.md) first. Two rules decide most cases:

- Her legs are covered by opaque mauve tights in every frame (by her pyjama trousers when she sleeps).
- Her skirt may swing with an ordinary movement (a turn, a hop, kneeling). Only the opaque tights may show under it. Frames in which
  anything else shows are left out or covered, or the film is refused.

How to write the prompt for a film is in [PROMPTING.md](PROMPTING.md). How feelings use a movement is in [MOODS.md](MOODS.md).

Contents: [the clips](#where-the-clips-are) · [the format](#the-az-file) · [layout.txt](#layouttxt) ·
[looking at a film](#look-at-the-film-first) · [cutting](#cutting-newclippy) · [the other tools](#the-other-tools) ·
[loops and swings](#loops-swings-and-pieces) · [endings and joints](#endings-and-joints) · [measuring](#measuring) ·
[registering](#registering-a-clip-in-order) · [her tights](#her-tights) · [faults](#common-faults-and-cures) ·
[offering a clip](#offering-a-clip)

## Where the clips are

The clips are not in git. `assets/` is in `.gitignore`. Take them from an installed copy **of the same version**:

```powershell
Copy-Item "$env:LOCALAPPDATA\Programs\SoulDesk\assets" .\assets -Recurse
```

**They cannot be made again.** Never write into `assets\` without a copy of the old file. Try everything in a copy of the
project folder. Every tool below writes a new file; never give it the same path for input and output.

The program opens every clip from 1 to `Act.Files` when it starts. If one is missing, or has more frames than lines in
`layout.txt`, she does not start and says why.

## The .az file

One clip is one file with a two-digit number as its name. All integers are 32-bit, signed, little-endian. There is no header
mark, no version and no frame rate in it.

| Bytes | Content |
|---|---|
| 4 | number of frames, 1 to 100000 |
| then for every frame: 4 | size of the colour picture in bytes, `a` |
| 4 | size of the opacity picture in bytes, `b` |
| `a` | the colours: a JPEG |
| `b` | the opacity: a grey PNG, 8 bits a pixel, 0 = transparent, 255 = solid |

The file ends after the last frame. Anything behind it makes `Clip` in `src/Clip.cs` refuse the file.

- Both pictures of a frame have the same size.
- The colours are not multiplied by the opacity. The program does that when it reads them.
- Under transparent pixels the JPEG goes on with colours of the figure, so that compression carries no green into the rim.
- **24 frames a second**, for every clip (`Clip.Fps`). Nothing checks the frame rate of a film: one with 30 frames a second
  plays slower.
- **768 x 1152** is the size for new clips (`Clip.SourceW`, `Clip.SourceH`). Four old clips differ: 1 is 480 x 720, 27 is
  512 x 768, and 2 and 23 mix two sizes. The program can read that; `tools/newclip.py` makes only 768 x 1152.
- All present clips have JPEGs without colour subsampling (4:4:4). Keep that: subsampling smears the plaid and the rim.

A reader:

```python
import struct, sys

with open(sys.argv[1], 'rb') as f:
    count, = struct.unpack('<i', f.read(4))
    for i in range(count):
        a, b = struct.unpack('<ii', f.read(8))
        colour, opacity = f.read(a), f.read(b)
        assert colour[:2] == b'\xff\xd8' and opacity[:4] == b'\x89PNG'
    assert f.read(1) == b''
print(count, 'frames,', round(count / 24, 1), 'seconds')
```

## layout.txt

`layout.txt` says where every frame stands in her window. One line for each frame, six values with **one space** between them:

```text
40 0 40.67 128.23 0.8795 0
```

| Column | Meaning |
|---|---|
| 1 | clip (the number of the file) |
| 2 | frame, from 0, without gaps and in order |
| 3, 4 | X and Y: where the top left corner of the picture goes, in pixels of that frame's own size |
| 5 | scale of the picture |
| 6 | ledge: 0. Another value is for a film in which the camera pushes in over a table; no present clip uses it |

A line with fewer than six values is skipped. A frame number out of order is an error. A clip needs at least as many lines as
frames. Decimals have a point. The file has Windows line ends.

A point of the picture lands at `X + scale * x` and `Y + scale * y`. In the standing clips her crown is at about row 141 and
her soles at about row 1141 of 1152. A new standing clip has to meet both, or she grows or sinks when one clip fades into the
next.

Normally all lines of a clip carry the same place and scale. They differ within a clip only if its films differ in size (2 and
23).

The short movements have no lines of their own. They use those of their file.

## Look at the film first

Look at every frame, at full size, before you cut. A fault in the film stays a fault in the clip. Refuse the film if one of
these is wrong:

1. **Her legs**: opaque tights from the hem to the shoes, in every frame. See [Her tights](#her-tights).
2. **Her skirt**: it may swing when she turns, bends or kneels. Nothing but opaque tights shows under it, in any frame.
3. **Her face**: the same person from the first frame to the last. Compare the first, the middle and the last frame side by
   side.
4. **Her eyes**: the colour of the reference picture. They must not turn into a bright green.
5. **Hair, build, clothes and colours**: as in the reference picture. She is often drawn a little wider; a small difference
   can be corrected.
6. **Hands**: five fingers, no blur that melts them, nothing growing out of a sleeve.
7. **Whole body** in the picture, with green on the left, on the right and above. The tools take the backdrop's colour from
   there.
8. **Backdrop**: one flat green (`#00B140`), no shadow, no gradient, no floor line, no white rest of the starting picture.
9. **Camera**: no zoom, no pan, no cut.
10. **The last second**: this is where films are distorted most often. The good part may be enough.
11. **The feeling**: a low film does not end in a smile.
12. **Beginning and end**: a calm pose from which she can pass to standing.

A film that changes her is not used, however good its movement is.

## Cutting: newclip.py

`tools/newclip.py` does the usual way in one go. It needs Python 3 with `numpy` and `opencv-python`.

```powershell
python tools\newclip.py film.mp4 new.az assets\33.az --check check.png
```

Keep films and trial clips outside the project folder, or in a folder `NewVid\` inside it, which git ignores. Elsewhere in
the project `git add` would take them along.

| Argument | Meaning |
|---|---|
| `film` | the film: exactly 768 x 1152, 24 frames a second |
| `out` | the clip to write. Not in `assets\` |
| `calm` | the clip that is the measure for colours and build: `assets\33.az`, standing calmly |
| `--narrow 0.945` | makes her narrower by this factor, if the film drew her wider. Default 1: unchanged |
| `--workers 5` | number of processes. Default 5 |
| `--check check.png` | writes a sheet: nine frames on dark and on light, with `calm` as the last picture of each row. Each is as large as in its own file, so she can be larger or smaller there: compare proportions, not widths |

Its steps: narrow, cut (`greencut`), bring the colours to those of `calm`, clean the rim and the gaps (`degreen`), clear dark
green in the narrow gaps between her arms and her body.

What it expects:

- **In the first frame she stands calmly.** Size and place are measured there, from crown to soles.
- A film of another size is brought to 768 x 1152 before, with a video program, without stretching her.
- It does not trim. Use `aztrim.py` afterwards.
- It spares green above row 165 of the picture in its last step, because her eyes are green (`FACE` in the script). In a film
  that starts from [calm.png](reference/calm.png) her eyes lie at about row 170. A trial with that picture left them whole,
  but look at them in every new clip.

**The line for layout.txt.** At the end it prints, for example:

```text
against the picture of calm.az: X 42.10 Y 127.70 scale 0.8786 (put through the line of that clip in layout.txt)
```

It always says `calm.az`, whatever that file is called. This is not yet the line. Take the line of clip 33
(`-1.33 0.40 1.0010`) and put the printed values through it:

```text
scale = 1.0010 * 0.8786          = 0.8795
X     = -1.33 + 1.0010 * 42.10   = 40.81
Y     =  0.40 + 1.0010 * 127.70  = 128.23
```

Write one such line for every frame, for instance for a clip 41 with 240 frames:

```python
with open('layout.txt', 'a', newline='\r\n') as f:
    for i in range(240): f.write('41 %d 40.81 128.23 0.8795 0\n' % i)
```

**Size of the file.** `newclip.py` writes JPEG quality 97. Bring the finished clip to 92 with `azsquash.py`, as the last step.
Clips of 240 frames then take about 30 to 35 MB.

## The other tools

Each has its use at the top of its file. `aztrim.py` and `azjoin.py` need only Python; the others need `numpy` and
`opencv-python`.

| Tool | What it does |
|---|---|
| `greencut.py video.mp4 out.az [check.jpg] [--match reference.png]` | Cuts her out of the green. Estimates her own colour behind the green for each pixel, then the opacity, then takes the green out. `check.jpg` shows six frames on black, white and magenta, and a second picture `check_close.png` shows enlarged parts. `--match` brings the colours to a still on the same green and holds the slow colour drift of generated films. |
| `degreen.py in.az out.az video.mp4 [first-last ...] [--quality 92] [--gaps 0.25]` | Takes the green out of the rim where `greencut` left some: thin hair, patches enclosed by a hand. Learns from inside the figure how green her colours really are. The film only gives the backdrop's green. With ranges it changes only those frames. `--gaps` also clears green a little way inside, below that share of her height, so that her eyes are spared; 0 means everywhere. |
| `aztone.py in.az out.az before.az` | Brings a clip's colours to those of the clip it continues. Compares the first frame of `in.az` with the last of `before.az`; both must show the same pose at the same size. Writes quality 97. |
| `aztrim.py in.az out.az first last` | Keeps a range of frames, `last` included. Nothing is encoded again. |
| `azjoin.py out.az first.az second.az [...]` | Puts clips end to end. Nothing is encoded again. The output comes **first**. It does not make the joint smooth. |
| `azsquash.py in.az out.az [quality=92]` | Writes the colour pictures at a lower quality and copies the opacity. A picture that would not become smaller is kept. Prints how far the colours moved. Never give it one path for both: it would destroy the file. |

`tools/installer_art.py` and `tools/installer_check.py` belong to the setup, not to the clips.

After trimming or joining, count the frames again and correct the lines in `layout.txt`.

## Loops, swings and pieces

All of this is in `src/Act.cs`. Frame numbers there are always those of the file.

**A clip that is played once** needs nothing. `Act.Range` gives the part that is played. Use it to leave out a still
beginning, a smile that does not fit, or a bad end. The film stays whole.

**A loop** repeats a part from its end to its start. Use it only if the pictures at both ends are alike. `Act.Loop` returns
`from` and `to`; the last frame shown is `to - 1`, then comes `from`. Clip 33 is a loop as a whole.

**A swing** plays forward and then backward between `from` and `to`, both included, for as long as it is held. It never jumps.
Use it for a pose with small movement: breathing, a slow blink, looking away. It does not suit a movement with a direction,
such as falling, pouring or walking. Choose two frames with hardly any movement. `Act.Swing` holds the swings of whole clips,
for example 108 to 125 in clip 37.

When the holding ends, she plays on from where she is to the end of the clip.

**A piece** is a short movement cut out of a file that exists. It costs no new file and no memory: frames are shared. One line
in the table `pieces`:

```csharp
new Piece(Faces, 104, 229, 160, 174, 4500, "(its Arabic name)"),
```

| Value | Meaning |
|---|---|
| `Source` | the file it is cut from |
| `First`, `Last` | first and last frame, both included |
| `From`, `To` | the two frames between which it swings while it is held; `0, 0`: it cannot be held |
| `Linger` | how long it lasts, in ms, if nobody says otherwise; 0: once through |
| `Name` | its Arabic name, with an English one in `src/Tongue.cs` |
| `Cuts` | optional pairs of frames that look alike: after the first she goes on at the second |

Rules for a piece, all checked by `Pieces()` in `src/Tests.cs`:

- It begins and ends in a pose from which the fade to standing, or to the seat it belongs to, is clean.
- It lasts at least 700 ms by itself. `To - From` is at least 5. Only a piece that swings may have a `Linger`.
- A piece that swings has no `Cuts`.
- It contains no frame of the list `lifted`: stretches of the old files in which the skirt or its hem moves up. The short pieces do
  without them. If you leave out a stretch of a new file, add it to that list, so that nobody uses it later.

`Cuts` make a short form of a film that goes forward and returns the same way: `Curious, 14, 178, ..., 58, 135` turns round
sooner.

New pieces go to the end of the table, and their constants to the end of the list: the place in the table is the number.

## Endings and joints

**Between two movements** the program makes the joint. Every new movement fades in over 165 ms (`FadeMs` in `src/Azusa.cs`).
This hides a small difference in pose, not a jump in size, place or face. So a film for standing should begin and end in the
standing pose.

**The beginning backwards as an ending.** If the end of a film is spoilt, but the way in is good and slow, play the way in
backwards. Clip 35 ends like this: its frames 189 to 235 are its frames 46 to 0. Ten frames before them (179 to 188) lead
over from the last good frame. It works if

- the last good frame looks like a frame on the way in (measure it, see below),
- the way in contains nothing that looks wrong backwards: no walking, no blowing hair, nothing picked up,
- the turn lies in a moment of hardly any movement.

There is no tool for it. This is enough:

```python
"""python turn.py in.az out.az good back     keeps frames 0..good, then plays back..0"""
import struct, sys

frames = []
with open(sys.argv[1], 'rb') as f:
    for _ in range(struct.unpack('<i', f.read(4))[0]):
        a, b = struct.unpack('<ii', f.read(8)); frames.append((a, b, f.read(a + b)))
good, back = int(sys.argv[3]), int(sys.argv[4])
frames = frames[:good + 1] + frames[back::-1]
with open(sys.argv[2], 'wb') as f:
    f.write(struct.pack('<i', len(frames)))
    for a, b, data in frames: f.write(struct.pack('<ii', a, b)); f.write(data)
print(len(frames), 'frames')
```

**Joints inside one file.** First look for two frames that are alike and join there with `aztrim.py` and `azjoin.py`. If the
pictures differ in colour, use `aztone.py` on the second part first. If the pose differs a little, a few frames in between are
needed. For clip 36 they were calculated with optical flow (OpenCV) on the green film, before cutting. That script was made
for this one film and is not in the repository. Do not mix two frames that are far apart: she gets a second pair of arms.

If a joint cannot be made clean, make two pieces instead, and let the program fade between them.

## Measuring

`build.ps1` makes `AzusaTest.exe`. It stands beside `assets\` and `layout.txt`. These commands show no window. They write only
the picture you name, and `test` writes `checked.txt`. The first number may also be that of a short movement. In PowerShell
write `.\AzusaTest.exe`.

| Command | What you get |
|---|---|
| `AzusaTest.exe loop 40` | the usual difference between neighbours, the seam of the part that repeats, calm frames near both ends, the three best pairs for a loop |
| `AzusaTest.exe sheet 40 400 out.png` | twelve frames over the clip at height 400, with their numbers |
| `AzusaTest.exe render 40 180 800 out.png` | frame 180 at height 800 |
| `AzusaTest.exe still 40 0 out.png` | one frame at 768 x 1152 on flat green: a start or end picture for a new film |
| `AzusaTest.exe fade 40 1 400 out.png` | how the end of clip 40 passes into the beginning of clip 1, on white and on dark |
| `AzusaTest.exe pack` | reads every frame of every clip and compares it with its packed form |
| `AzusaTest.exe part 1` | the checks about clips, margins, pieces and blending |
| `AzusaTest.exe test` | all checks |

How to read `loop`: a seam no larger than the usual difference between neighbours is not seen. Clip 33 has 1.03 between
neighbours and 0.73 at its seam. Clip 38 has 1.15 and 4.37: as a loop it would jump, so it swings instead. The pairs for a
loop are at least 96 frames apart, so a clip of up to 97 frames gets none.

The numbers only find candidates. Look at the frames of both ends side by side, face and hands above all. Then look at her on
the screen, at the size at which she normally stands.

`still` and `loop` open the whole file, also for a short movement: the frame numbers are always those of its source.

## Registering a clip, in order

Work in a copy of the folder until step 6 is good. The next free number is `Act.Files + 1`.

1. **The file**: `assets\NN.az`, trimmed, joined and at quality 92.
2. **`layout.txt`**: one line for each frame.
3. **`src/Act.cs`**
   - a constant with a comment that says what is seen, and `Files` raised by one. The constants of the short movements count
     from `Files` and move by themselves;
   - its Arabic name at the end of the first list in `Names`;
   - `Range`, if not the whole film is played;
   - `Swing` or `Loop`, if it can be held; `Unheld`, if it is a long loop that a story shows only for a while;
   - for each short movement a line at the end of `pieces`, a constant `Files + n`, and `Count` raised to the last of them.
4. **`src/Tongue.cs`**: the English of every new name. A check looks for it.
5. **Room beside her**: if she stretches her arms wider than when standing, a line for the file in `Room` in `src/Azusa.cs`.
   The check `Margins()` measures it in the pictures and tells you the number.
6. **Build and measure**: `build.ps1`, then `loop`, `sheet` and `fade` to the clips that come before and after it.
7. **Reactions**: the table `answers` in `src/Mind.cs`, one row for each event, one column for each group of feelings, and a
   sixth for the gentle natures when they are cross. If she shows it after a tap, give it words in `TapLine` in
   `src/Behaviour.cs`.
8. **Looks between stories**: `looks` and `ownLooks` in `src/Mind.cs`. `Record` there says how soon a clip may come again.
9. **Stories**: `Scenes.All` in `src/Scenes.cs`, with its Arabic title and the English one in `Tongue.cs`. Put the clip into
   `Merry` or `Gloomy` if it is one of them: this keeps it out of the wrong feelings. `Rest` keeps it rare. A story
   has two to four steps; the other rules are in [MOODS.md](MOODS.md).
10. **Places that know single clips** in `src/Behaviour.cs`: `Telling` (she is telling something: do not interrupt), `Upright`
    (how she stands after a low story). Only if it belongs there.
11. **Lines**: `src/Lines.cs`, if she says something new.
12. **Tests**: `src/Tests.cs`
    - `Pieces()` names the last short movement (`Act.Demure == Act.Count`): put the new last one there;
    - add a clip that can be held to the list of clips held for a minute;
    - the lists of stories and answers (`allowed`, `merry`, `party`, `LowUpright`) are written out by hand on purpose. Add the
      clip where it belongs, and nowhere else;
    - a whole clip used as a look between stories also has to be allowed in `Answers()`, in the checks that say "between two
      stories only short movements" and "each feeling's own looks";
    - a new rule gets a check of its own.
13. **Live trial** ([TESTING.md](TESTING.md)): it shows every number up to `Act.Count` by itself. Give a new behaviour its own
    section in `src/Trial.cs`.
14. **Texts with a number of clips, movements or stories in them**: `README.md`, `README.txt`, `docs/ROADMAP.md`.

Nothing to do: her menu lists all movements by itself, and `installer.iss` packs `assets\*.az`. The setup grows by the size of
the file.

Clips 37 and 38 are a good example of the whole: `git show f1b85c5 -- src`. Clip 36 shows a file of which only pieces are
used: `git show 7f2adec -- src`. Both need the full history (`git fetch --unshallow` in a shallow clone).

### Clips 41 to 50: the match

Flashed 41, Tense 42, EmptyHand 43, Bow 44, Tut 45, Potion 46, Ribbons 47, Defeat 48, Hourglass 49, Shield 50. Three things
about them are unusual:

- `Defeat` ends lying down and `Hourglass` is a loop on the ground. Their rows in `layout.txt` put the ground where her feet
  stand in the other clips, and the fade from the ground to her feet takes 600 ms instead of 165.
- `Ribbons` is wider than the picture allows at her usual size: its rows make her a little smaller about her feet in the
  middle (never under 0.90) so that no ribbon is cut. First and last frame are at full size.
- `Shield` exists only where `Act.Files` is 50. An edition without that film sets `Files = 49`: `Act.Shield` is then 0 and
  nothing chooses it. To add the film later: the file, its 240 rows, `Files = 50`.

## Her tights

She wears opaque, matte, mauve tights in every film. Only asleep and waking up (clips 10 and 11) she wears long pyjama
trousers instead.

**Let the generator draw them.** Start from a picture in [reference](reference) and name the tights in the prompt. It is by
far the best way:

| Picture | For |
|---|---|
| [calm.png](reference/calm.png) | standing, calm face |
| [smile.png](reference/smile.png) | standing, smiling |
| [walk-right.png](reference/walk-right.png) | from the side, walking |

**Check every frame**, not a sample. Enlarge the lower half, on a light and on a dark ground:

- **At the hem**: no line of skin between skirt and tights, also when she bends or a leg moves.
- **At the feet**: heel, toes, between the straps, the lifted foot.
- **Hands on or before the legs**: the hands keep the colour of skin, the tights end exactly at the fingers.
- **Flicker**: play it at normal speed, then step through it. A patch that comes and goes in single frames shows only when it
  moves.
- **Colour**: the same mauve from the first frame to the last, and the same as in clip 33.
- **Opaque**: no skin shining through, neither at the knee nor in bright light.
- **Outline**: legs and shoes have the same shape as before, if anything was repaired.

**A film with a gap.** Make it again: this is cheaper than a repair. In the history of the project, films that came back from
the generator with bare legs were dyed or refused. The same method closes a small gap. It only ever adds cloth:

1. A model that finds clothes in pictures (SegFormer, trained on clothes) tells for each frame where leg, shoe, arm and cloth
   are.
2. These maps are combined with the colours of this film and averaged along the motion, so that they do not flicker.
3. Places that the model gets wrong are corrected by hand: fingers on the leg, straps, soles, single frames. It takes the most
   time.
4. The leg is dyed in an opaque colour. Its light and shade stay, so that it still looks round. The edge to skirt, shoe and
   hand stays soft.
5. A thin line of shaded skin under the hem is covered in the shadow tone of the cloth.
6. The result is compared with the clip as it was before this step: same number of frames, same size, same outline (the
   opacity pictures are equal, except for small see-through spots inside the leg that became solid and rests of the backdrop
   that became transparent). Then the numbers: colour of skin where a leg is, dye on hands or skirt, flicker where nothing
   moves. For this a trial version was dyed in petrol, which occurs nowhere else on her and makes gaps easy to find.
7. Then somebody looks at all frames. The numbers do not replace that.

The scripts that did this are not among the tools of this repository: they hold corrections for single frames of the present
clips and do not fit a new film. The model is not part of this repository either and has its own licence: read it before you
use it.

A film whose gap cannot be closed cleanly is not used. A tool, a prompt or a change that goes the other way is not accepted.

## Common faults and cures

| Fault | Cure |
|---|---|
| **Her eyes turn bright green, or have holes after cutting** | The first is a fault of the film: make it again, with "different eye colour" in the negative prompt. The second comes from cleaning: use `degreen.py` with `--gaps 0.25` or without `--gaps`, never with 0 while her eyes are open. |
| **Green rim, olive hair** | `degreen.py`, with ranges if only some frames need it. A little green left at the rim is better than eaten hair. |
| **Green between arm and body** | `newclip.py` clears it, also where the green is dark. Look at these gaps on a light ground. |
| **Green light on skin or clothes** | Ask for "no green light on her" in the prompt. Strong green light cannot be taken out without changing her colours. |
| **Her face drifts into another person** | No cure. Use the part before it, or make a shorter film with less movement of the head. |
| **The last second is distorted** | Trim it, and end with the beginning backwards, or end at an earlier calm frame. |
| **Her face jumps between two frames** | A generator does this inside a film too. End one piece before the jump and begin the next one after it, as in clip 39 between frames 171 and 172. |
| **She is wider than usual** | `--narrow`. Compare the shape of shoulders and skirt with the last picture of the check sheet; `fade` shows both at one size once the clip is registered. Clip 36 took 0.93. If she needs much more than that, make the film again. |
| **Her colours differ or drift** | `newclip.py` and `greencut.py --match` correct small differences; their corrections are limited on purpose. |
| **Shadow on the floor or the backdrop** | Make the film again. A shadow is cut as if it belonged to her. |
| **White rest of the starting picture beside her** | It is not green, so it stays. Use a starting picture that has clean green up to her rim, such as those in `reference`. |
| **Holes in her cream sleeves or white collar** | They come from a white or cream backdrop. Only green is used. |
| **She grows or sinks in the fade** | The lines in `layout.txt` are wrong, or the first frame was not calm standing. Measure crown and soles again. |
| **Hands or hair cut off at the edge of the screen** | `Room` in `src/Azusa.cs`. If they leave the picture of the film itself, make it again. |

If the same fault comes back three times, change the prompt: leave out the second in which it happens.

## Offering a clip

Open an issue with the idea first; [CONTRIBUTING.md](../CONTRIBUTING.md) says how. Clips never go into git, so the pull
request holds:

- the code, the lines in `layout.txt`, the names, lines, stories and checks;
- **a link to the film** as the generator gave it;
- **a link to the finished `.az` file**, with its number of frames and its SHA-256 (`Get-FileHash new.az`);
- the prompt, the generator, and that its terms allow this use;
- what you measured and what you looked at: tights in every frame, seam or swing, fades.

Without the new file the program does not start and the checks fail for everybody else. Say so in the pull request. The
maintainer looks at every frame, puts the clip into `assets\` and publishes it with the next release. From then on others get
it from an installed copy of that version.

Do not put the film or the clip into the pull request itself, and do not attach frames in which something of the rules above
is wrong: describe them.
