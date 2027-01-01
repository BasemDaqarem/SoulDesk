# How we worked

For somebody who wants to continue in the same way, or wants to know why something is as it is. It is written from the notes
of the work, the reports of the reviews and the git log. "The owner" is the person whose project this is.

Contents: [the story](#the-story-in-short) · [decisions](#how-a-decision-was-made) · [people and
agents](#people-and-ai-agents) · [rules](#the-rules-in-detail) · [films](#how-films-were-made-and-chosen) ·
[performance](#how-performance-was-measured) · [mistakes](#mistakes-and-what-they-taught) · [open points](#known-open-points)

## The story in short

| Version | Date | What it brought |
|---|---|---|
| 1.0 | 16 December 2026 | 21 clips. She stands, walks, is carried and thrown, follows Codex and Claude Code, notices things on the computer. A first scripted trial |
| 1.1 | 17 to 20 December | 32 clips. A computed model of feelings and natures, little stories of her own, copy and paste, films, League of Legends, one settings window, an icon and a setup |
| 1.2 | 23 to 25 December | Moments of her own, short movements cut out of existing films, stories and answers for each feeling, three films for low feelings, throwing repaired |
| 1.3 | 25 December | Menu and settings in Arabic and English, a name given by the user, less processor time and memory. 35 clips, 103 stories |
| 1.4 | 26 December | Five more films, feelings that last 13 to 16 minutes, events that move her more, rough handling that shows, walking and bumping like a real hand expects, a setup that names her icon after her. 40 clips, 125 stories |
| 1.5 | 27 December | The notice from Claude Code is a box in the setup, ticked, and works from her first start |
| 1.6 | 27 December | Lifted, she stays in the air when she is moved sideways. The cut after she tucks her hair back comes before the puff. The four clips in which she sways on the spot rest together. A paste that came while she wrote the copy down is not lost |
| 1.7 | 28 December | A review of the whole program. Music is answered once and not after every pause in it. She talks more often about herself, her favourite stories leave room for the others, and closeness beyond 60 has to be earned. Memory goes back to the computer after a change of size. The League reader speaks only to the game. She says so when settings cannot be saved |
| 1.8 | 30 December | The film of her work runs on without a cut again. Her menu looks like her other windows and opens beside her. Her pictures in the settings are sharp on fine screens |
| 1.9 | 31 December | Ten films for a League of Legends match: she falls with the player and waits with an hourglass until they are alive again, laughs about a wasted Flash, draws a bow for kills, drinks a potion at the base, dances with ribbons on the way home, and holds a shield. A quiet match is no longer the sword alone. When Claude's allowance is used up she says so, sadly, and no longer sits at her laptop. |

The order was not planned. Most steps began with the owner living with her for a day and saying what felt wrong. The first
big one was: her mood hardly changes. A simulation agreed. Calm, content, happy and excited filled 85 percent of the time,
and bored and lonely were practically never seen. [The first design](design/2026-12-23-livelier-moods.md) came out of that.

## How a decision was made

1. **The owner decides what she is like.** What she feels, how long, what she may say, which clip answers what.
2. **Numbers come from a simulation**, not from a feeling. `AzusaTest.exe mood` runs the real `Mind.cs` through a scripted
   day. For the larger questions it was many invented lives of several days, for all seven natures.
3. **Two or three choices are shown with their numbers and side effects.** The owner picks, also something in between.
4. **It is built small**, with a check for the rule.
5. **A person tries it.** A simulation says how often she is sad. It does not say whether that is sweet or annoying.

Example: how long a feeling lasts.

| Step | Length of a feeling | Why it changed |
|---|---|---|
| first version | about 12 to 16 minutes | the owner found it too slow; there was little to see in between |
| 24 December | about 5 minutes | lively, but what the user did drowned in her own moments |
| proposal of a review | 20 to 40 minutes | more believable, but less variety |
| now | 13 to 16 minutes | the owner's choice between the two; the variety comes from stories, looks and stronger events |

Other decisions of the owner that explain the code:

- Rough handling shows in her mood. Stroking her head makes up for it. The gentle natures are hurt; they do not scold.
- The shy clip answers a long press alone. Short pieces of it may be part of her own stories, the whole clip may not.
- Six lines that a review wanted to change stay as they are. They are named in [AGENTS.md](../AGENTS.md), section 2.
- The small puff while she stands stays as her main waiting movement.
- The rule about the skirt was too strict at first: no frame in which it moves up. The owner meant abuse, not ordinary animation.
  Since 31 December 2026 it may swing with a movement, always over opaque tights.
- She speaks English only. Menu and settings are in two languages.

What the owner did not agree to was not built, even if it was a good idea on paper: for example a limit for being cross
without a cause.

## People and AI agents

| Who | Does | Does not |
|---|---|---|
| owner | decides what she is like, makes and chooses films, tries her, says yes to every upload | |
| leading agent | finds causes, writes code, joins the results, runs checks and trials, reports | upload or publish by itself |
| writing agents | one bounded piece each, in a copy, with a list of files they may write | install, commit or publish |
| reviewing agents | read one subject each and report with place, cause and effect | change code |
| checking agents | try to **disprove** each finding by running the real code on invented data | believe the report |

Agents were used for work that can be divided: films, reviews. A small correction needs none.

What an agent says is material. It is not a fact, and never a yes from the owner. The leading agent looks at a result before
using it.

### What the reviews found

| Review | Reviewers | Findings | Outcome |
|---|---|---|---|
| 1.3, first | 8 agents, reviewers and checkers | 40 | 35 confirmed |
| 1.3, second | 8 agents, reviewers and checkers | 35 | 31 confirmed |
| stronger events, after 1.3 | 2 | 7, then 8 | all corrected, each with a check |
| everything, 25 December | 4 and the leading one, then a separate check | 66 entries in the check | 49 true, 17 partly true, none simply false. Do now: 31, later: 28, leave: 7 |
| the corrections of that review | 5, and 2 checkers | 33 | 29 right and corrected, 4 refused |
| the new mood rules and the setup of 1.4 | 4 reviews in two rounds | 23, some of them twice | corrected, most with a check |
| the first build of 1.4, by reading only | 1 | 1 real fault in the setup, 3 small remarks | corrected; two more faults were found on the way |

Two things are worth copying from this:

- **The second agent earns its place with the remedies.** Nearly all findings of the large review had a true core, but
  several of its proposed corrections were wrong or incomplete. One could have deleted the last copy of a settings file. One
  would have cut a celebration short after half a second. One failed checks that already existed.
- **Corrections need a review as well.** One of them made her glad a few minutes after being pestered, more often than
  before.

## The rules in detail

Short form: [AGENTS.md](../AGENTS.md). Here is what stands behind it.

### Her character

- She is sweet and playful. She may be cross for a moment, but she does not blame and does not nag.
- No distortion. If a film changes her face, hair or build, it is not used. A little backdrop at the rim is better than a cut
  that damages her.
- Movement, words and feeling are chosen from the same feeling. No smile follows a sad story.
- There is always a visible reason. The mood panel says why she feels so and what helps, and does not blame the user for a
  mood she got by herself.
- Goodness cannot be farmed: the same nice thing again within minutes counts for less.

### Content

- [ACCEPTABLE-USE.md](../ACCEPTABLE-USE.md) stands above every wish.
- Her legs are always covered by opaque mauve tights. The skirt may swing with an ordinary movement, never for its own sake.
- Lines are read once with bad will: could it be misunderstood without the picture?

### Privacy

- Nothing leaves the computer, and what is turned off is not looked at. Dropping the answer is not enough: the watching
  itself stops. The few exceptions are listed in [PRIVACY.md](PRIVACY.md).
- No names, addresses, folders or window titles in commits, issues or searches.

### Files and the computer of the user

- Work on a branch, with a copy of the old state before the first change.
- Clips cannot be replaced. They are changed only in a copy, looked at, and then exchanged, with the old file kept.
- Nothing is deleted before somebody looked at what is in it.
- Only programs that the agent started are stopped. The mouse, the keyboard and pictures of the desktop are left alone.
- Trials run in temporary folders with invented settings.

### Honesty

- Say what was measured, what was only read, what was simulated, and what was not tried.
- Say which check was changed because the behaviour was decided to be different.
- A number from one seed or one scripted day is called that.

### Checks

- Find the cause first. Change as little as it needs.
- Every fault gets a check that fails before the correction.
- All checks after each change, the live trial on the finished program. See [TESTING.md](TESTING.md).
- Uploads, releases and making something public need the owner's yes each time.

## How films were made and chosen

The prompts are in [PROMPTING.md](PROMPTING.md), the way from a film to a clip in [CLIPS.md](CLIPS.md). This is the thinking
behind them.

1. **Look for what is missing.** For example, every standing clip smiled, so no low feeling could be shown standing. That was
   filmed first.
2. **Same picture at the beginning and the end.** The generator gets one still of her as first and as last frame, on flat
   green (`#00B140`), upright, 24 frames a second. A calm face was made as a still first: a sad film that begins with a smile
   also ends with one.
3. **Ask for small movements and no camera.** No wind, no steps unless wanted, nothing that leaves the picture.
4. **Compare before cutting.** Face, hair, build, colours, hands, clothes. A second film of the sword was refused because
   face and colours were not hers. Films that came back from the generator with bare legs were dyed or refused.
5. **Use the good part.** In the film of her tired on her feet (clip 35) the end was spoilt. The good part is used, and she returns
   to her stance through the beginning, played backwards. The clip of her cheering ends before the camera jumps closer.
6. **Cut, match, clean** (`tools/newclip.py`, `greencut.py`, `degreen.py`).
7. **Look at it on white, on black, and next to the standing clip**, as pictures, then moving. Measured values help to find
   places; the eye decides.
8. **Take short pieces out of it.** `Act.cs` lists 36 of them. They give variety without a new file. Both ends were chosen by
   looking, so that the fade to standing is clean. Stretches in which the skirt lifts are left out.

A look at 29 pieces showed that hair and face differ a little between older and newer films. As an answer to an event nobody
minds. As a small look in the middle of standing, her hair seems to change colour for two seconds. The films from 36 on have
the face and hair of the standing clip.

The tights are deep mauve. While a dyed film is checked they are petrol, because that colour shows every gap at once. The
checks compare the number of frames, size, outline, hands and flicker, and look for places without cover. After that every
doubtful place is looked at.

## How performance was measured

- **Same conditions, one after the other.** Same size, same clips, same time, no build running, both visible.
- Processor time of her process over a fixed live time, not the percentage in the task manager at one moment.
- Private memory while visible, and a minute after she is hidden.
- Counters inside the real class for "how often": steps a second, frames decoded on the second pass of a loop.
- Pictures before and after are compared pixel by pixel. Faster must not mean different.

| Measured | Before | After |
|---|---|---|
| processor time in 45 seconds live (1.3) | 18.6 s | 14.3 s |
| private memory, hidden for a minute (1.3) | 160 MB | 50 MB |
| steps a second while she is led slowly (1.4) | about 23,000 | 61 |
| time to decode a frame of the work clip at height 900 (1.4) | 17.8 ms | 5.3 ms |

An independent check compared 700 random pictures of the faster shrinking: 696 were the same, four differed by one or two
colour steps. All of these numbers come from one computer.

## Mistakes and what they taught

| What happened | Cause | Lesson |
|---|---|---|
| The first new mood was too slow | "more variety" was read as "longer feelings" | ask what the person sees, and show numbers before building |
| Throws no longer bounced off the wall | three ways to lose the speed at the moment of release: a quick sideways pull counted as walking, the pointer stops at the edge of the screen, a busy computer delivers the mouse late | "it used to work" can have several causes; look for all of them |
| A quick shake to and fro was taken for floating, not walking | the direction was judged too strictly | the live trial has to move like a real hand, not in straight lines |
| She stopped short of the edge of the screen | the empty rim of her window met it, about 70 pixels too early | measure at the figure, not at the window |
| Pestered, she was glad a few minutes later | "nothing merry after something bad" only lowered the chance; nothing else was left to choose | a rule that must hold is a ban, not a weight. Measure again after a correction |
| A report called the most frequent sentence 6 to 9 percent | the sentence contained a time, so every minute counted as a new one. Really it was 16 to 33 percent | look at the raw data behind a pleasing number |
| Checks passed although the behaviour was wrong | they looked at the clip, not at the feeling; at what was meant to be said, not at the bubble | check what the user sees |
| Settings could be lost | a file locked for a moment was taken for a new user, and written over | "cannot read" is not "is not there" |
| The first comparison of performance was worthless | one copy was hidden, the other ran during a build | write down the conditions first |
| A live trial stopped at once | a folder was missing in its preparation | a trial that ends quickly has not passed |
| An update ended her without saving | the setup did not find her window; later the window title changed with her name | a title that another program looks for stays the same |
| "Starts with Windows" in the setup and in her settings disagreed | two names for the same entry | one name, in one place, named in the comments of both |
| Removing one copy could take away the icons of another | the folder name of one was the beginning of the other's | compare the whole path. Earlier trials used folder names that did not resemble the real ones, so they could not show it |
| The first proposed remedy for that did not work | an icon file does not hold the full path the way it was assumed | try a remedy before writing it down as the answer |
| In a folder with Arabic letters no icon was recognised | `Chr` in Inno Setup makes nothing of a number above 255 | try with a user name that is not Latin |
| An Arabic name became "????" on an English Windows | text functions handed directly into each other go through the old code page, and `Pos` compares in it | in `installer.iss` every result goes into a variable first; `StringChangeEx` instead of `Pos` |
| A silent setup did not run silently | Git Bash turned `/VERYSILENT` into a path | start setups from PowerShell or Python |
| An upload stopped after more than an hour | the memory of the computer was full | free memory first; compare size and checksum afterwards |

The faults of the setup now have a check of their own: `tools/installer_check.py` builds small setups and really runs them,
in a plain folder and in one with Arabic letters.

## Known open points

**Not tried**

- A real League of Legends match with the present version. In the trial the events are invented.
- A real game that changes the resolution of the screen.
- Two screens. The computer it was made on has one, so this was only read in the code.
- Windows 10, and other computers in general.
- The full live trial on a second computer. On the first one: 427 checks for 1.3 and 547 for 1.4, none failed.

**Known and not corrected**

- Clips: small traces of green in 01 and 02, small colour faults at the shoes in 12, 15 and 19, a faint shadow in 23.
- Thrown towards a second screen, she bounces off the border between the two (`Glide` in `Input.cs`).
- A size chosen on a large screen is lost after a visit to a smaller one.
- A prompt that quotes `[Request interrupted by user` near its beginning makes her think that the work was stopped.
- With `#` or `%20` in her folder's path, the entry in Claude Code's settings is not removed. The same happens if another
  program writes that file again with letters in the form `\uXXXX`.
- The setup has no paid signature, so Windows may warn about an unknown publisher.
- The privacy page in the settings does not name everything: [PRIVACY.md](PRIVACY.md), last section.

More of them, with ideas for later, are in the [ROADMAP](ROADMAP.md).
