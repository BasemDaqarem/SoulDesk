# Her mood, and how to extend it

This document explains how Azusa's feelings work and gives recipes for adding to them. The code is the last word: if a number
here and a number in `src/` differ, the code is right and this text needs a correction.

Read [ACCEPTABLE-USE.md](../ACCEPTABLE-USE.md) first. It binds every line, moment, story and reaction. Her legs are always
covered by opaque mauve tights. Her skirt may swing with an ordinary movement; no text or reaction draws attention to it.

**Contents**

- How it works: [principles](#principles), [the parts](#the-parts), [levels](#levels), [the eight feelings](#the-eight-feelings),
  [natures](#natures), [moments of her own](#moments-of-her-own), [the rhythm](#the-rhythm-13-to-16-minutes),
  [what happens turns her](#what-happens-turns-her), [need for company](#need-for-company-shares-instead-of-points),
  [rough handling](#rough-handling-and-making-up), [energy](#energy), [stories](#stories),
  [movements for a reaction](#choosing-the-movement-for-a-reaction), [lines](#lines), [what is saved](#what-is-saved)
- How to extend it: [before you start](#before-you-start), then
  [1 a line](#recipe-1-a-line-or-a-variant-for-a-feeling), [2 a moment of her own](#recipe-2-a-moment-of-her-own),
  [3 a story](#recipe-3-a-story), [4 a new event](#recipe-4-answer-a-new-event),
  [5 a whole new feeling](#recipe-5-a-whole-new-feeling), [6 a new nature](#recipe-6-a-new-nature)

## Principles

1. **Every feeling has a visible reason.** The mood panel says why she feels so (`Mind.Why`) and what helps (`Mind.Help`). The
   reason is what really happened, not something older or smaller.
2. **A person must be able to follow the change.** By herself she does not jump from sad to merry. She passes through calm.
3. **No blame.** A feeling that came by itself is nobody's fault, and she says so. The gentle natures never scold anybody.
4. **The user can always help, and never has to.** A stroke on the head always does something good. Every feeling also passes
   by itself.
5. **No repetition.** Lines, stories, moments and answers all remember what came last. The same nice thing again and again
   counts for less, so gladness cannot be farmed.
6. **Movement, words and feeling agree.** The feeling is taken once, before the event changes it. The clip and the line both
   use it.
7. **She does not nag.** Words that she adds by herself are rationed (`Chats` in `Behaviour.cs`).

## The parts

| File | What is in it |
|---|---|
| `src/Mind.cs` | levels, feelings, natures, moments, events, answers, choice of stories, saving. No window and no real clock, so it can be simulated |
| `src/Scenes.cs` | the catalogue of stories and their rest times |
| `src/Lines.cs` | everything she says, and how a line is chosen |
| `src/Behaviour.cs` | connects the computer with `Mind`: what is an event, which line goes with it, when she does something by herself |
| `src/Act.cs` | the numbers and names of the clips and short movements |
| `src/Tongue.cs` | the English text for every Arabic text of the windows |
| `src/Tests.cs` | the checks: `Moods`, `OwnLives`, `Answers`, `Stories`, `Words`, `Tongues` |

The way of an event:

```
something happens -> a clip is chosen by the feeling she has NOW (Mind.Answer, Tap, Stroke, TaskEvent, Welcome)
                  -> the event moves her levels (Mind.Feel) and may turn her feeling (Mind.Stir)
                  -> a line in the colour of the feeling she had BEFORE it (Azusa.Tell, Lines.Pick)
                  -> soon afterwards a story of a kind that fits what happened (Mind.Plan)
```

With an answer from the table, `Tell` is what calls `Feel`, through the table `feltBy`. For taps, strokes and tasks `Mind`
calls `Feel` itself. Either way the old feeling chooses the clip and colours the line.

## Levels

Six levels from 0 to 100. The panel shows all of them.

| Level | Meaning | How it moves by itself |
|---|---|---|
| `Joy` | the mood | a slow part that returns to the resting mood of her nature, and a quick part that is half gone in six minutes |
| `Energy` | how awake she is | see [Energy](#energy) |
| `Irk` | irritation | fades; how fast depends on the nature |
| `Company` | need for the user | grows slowly without a touch |
| `Boredom` | need for something to do | grows while nothing happens; work beside her takes it only to the middle |
| `Bond` | closeness | grows over days, at most three points a day (`Grow`); the days alone take it to 60 (`ByItself`), the rest comes from what the user does with her; days apart lower it |

Needs that stay unmet for long also lower the mood (`Unmet`). A good or bad day leaves a small trace for the next one: at most
six points, laid down after a real night's rest (`LayEcho`).

What events do to the levels stands in the table `effect`, one row for each event: quick joy, slow mood, irritation, company,
boredom, bond. `tiring` holds the cost in energy and `lasting` what is left for tomorrow.

## The eight feelings

`Mind.Band` lists them: calm, happy, excited, bored, lonely, sad, tired, cross. The panel calls the last one "Annoyed".

**The order of the numbers matters.** Everything from `Bored` on counts as a low feeling in several places. `Cross` is the
last one, and the loops run down from it.

What she feels is decided in `Mind.Look`, strongest reason first:

1. what a real event has just turned her to (`stirred`), for as long as it lasts;
2. being made really angry: irritation at or above the limit of her nature (`CrossAt`);
3. the moment of her own that holds her;
4. the feeling she is already in, until the next one is due;
5. with her own life switched off (`OwnLife = false`, used by checks), only the levels: `Enters` is the way into a feeling,
   `Stays` the way out, `Strength` decides between two.

The limits for happy, excited and sad move with the resting mood of the nature. Otherwise a cheerful one would be "happy" all
day and a moody one never.

**Calm has shades** (`Mind.Shade`): plain, drowsy, missing the user, restless, low, content. A shade changes the word in the
panel, the advice and sometimes the colour of her words. It is not a feeling of its own.

## Natures

The user chooses one of seven natures. In the code they are "personalities": dynamic, timid ("Shy" in the windows), cheerful,
caring, moody, diligent, sleepy. A nature is one row or one entry in each of these tables in `Mind.cs`:

| Table | What it says |
|---|---|
| `trait` | resting mood, how strongly good and bad things land, irritation and how long it lasts, tiring, how late her night is, how soon she is bored, taps she puts up with, how soon she dozes off alone, how much she blames a failure, the limit for cross, plain drowsiness |
| `want` | the share of her time she would spend in each feeling if it were up to her; a row adds up to 1 |
| `between` | how long a feeling of her own lasts |
| `glows`, `hurts`, `lifts` | how long a good or a bad event keeps her, and how high a good one takes her |
| `wavePeriod` | the length of the wave in her energy |
| `lean` | how much she leans to each kind of story |
| `Moment.Who` | how well each moment suits her |

The timid and the caring one are `Gentle`. They never scold: they have a column of their own in the table of answers, softer
looks when cross, and lines that end in `.gentle`.

## Moments of her own

In the first version her mood came only from what the user did. That was little, and mostly pleasant, so she was calm or happy
nearly all the time. Now she has moments of her own: a funny memory, a riddle she cannot solve, heavy eyes after lunch.

They are in `Mind.Moments`. Each has a key, a feeling, a name, a force, a lift of her energy, and how well it suits each
nature and each part of the day. The name is what the panel gives as the reason, so it says what happened and blames nobody.

`Choose` picks the next one by chance, with weights:

- the nature and the hour (the digits in the table);
- what she has had less of than her nature wants (`want` against `lately`) comes more easily;
- the same moment does not come twice within 90 minutes, and a feeling she had within the last hour hardly comes back (calm
  does not count here);
- never against a leap (`Leap`): merry and hurt, or high spirits and worn out, do not follow each other directly;
- no low moment for some minutes after good news, and nothing merry for eight minutes after something bad;
- no high spirits without strength, and no yawns while she is wide awake.

No moment begins during a match, while she rests, while the user is away, or within three minutes of something strong or a
hello.

Sometimes no moment comes, but the day itself speaks: long work has tired her, or nothing has happened for hours (`Native`).

`Take` then moves the levels towards the feeling: three quarters at once, the rest within minutes. The other levels step back,
so that they do not hide it.

## The rhythm: 13 to 16 minutes

Left to herself she stays in one feeling for 13 to 16 minutes. Then the next one takes over without a gap (`between`, `Live`).
The table says 12 to 15 or 13 to 16, and is counted up to the next whole minute, because she looks at herself once a minute.
The first turn after a start or a long rest comes sooner, after four to nine minutes.

Why this number:

- The first version had feelings of about this length, but there was little to see in between. The owner found it too slow.
- The next one changed about every five minutes. That was lively, but nobody could follow it, and what the user did was lost
  in it.
- A review proposed much longer feelings. That was easier to believe, but had less variety.
- 13 to 16 minutes is the owner's choice between the two. Variety now comes from stories, short looks and stronger events.

Small news and a few minutes away do not cut a feeling short. Real events do, and when they have run their course the next
feeling follows directly. The story behind these decisions is in [HOW-WE-WORKED.md](HOW-WE-WORKED.md) and in the
[first design](design/2026-12-23-livelier-moods.md). The design is older than the present numbers.

## What happens turns her

`Feel` is the only door for events. It moves the levels, and `Stir` turns her feeling at once when the event has an entry in
`turns`:

| Event | Turns her to | Basic length | Kind of the next story |
|---|---|---|---|
| tap, kill | happy | 2.5 to 4.5 min | |
| two taps | happy | 2.5 to 4.5 min | affectionate |
| light toss | happy | 2.5 to 4.5 min | playful |
| three taps, music | happy | 3 to 6 min | playful |
| stroke, welcome back | happy | 3 to 6 min | affectionate |
| task done, big moment in a match | happy | 3 to 6 min | high spirits |
| win | happy | 6 to 10 min | high spirits |
| special day | happy | 6 to 10 min | affectionate |
| death in a match | sad (*) | 2 to 3 min | |
| whole team wiped out | sad (*) | 3 to 6 min | |
| task failed | sad (*) | 3 to 6 min | blues |
| lost match | sad (*) | 5 to 9 min | blues |

(*) Cross instead, when she has had enough (`Fed`).

All other events move only the levels. Some of them still bring a story of their kind: a new day (affectionate), good news of
the computer and the start of a match (playful), bad news of the computer (blues), a video together (calm), too many taps
(sulky).

The nature makes the length shorter or longer, with two minutes as the least. Only an event that was repeated, and so counts
for less, can stay below that. A touch lasts longer when she had longed for the user.

Rules in `Stir` and `Feel`:

- **Gladness has two sizes.** When her mood is high enough as well (`ExcitedAt`) and she has the energy, happy becomes excited.
  Out of a low feeling only a win or a special day does that.
- **Cross, she wants no games.** Taps and play do not change it. A stroke makes her calm first, not merry.
- **Something bad a moment ago:** within a minute and a half a touch comforts her. Only the next one makes her glad.
- **The same thing again counts for less** (`damp`, `novelty`), from about the third time within minutes. All touches count
  together.
- **What the user does to her does not wear off by repetition.** Bad luck, such as failed tasks, does.

`Turn` decides what an event does to a moment that holds her. A stroke or a welcome back always ends a low one.

A story that fits the event comes soon after the answer, if it suits the feeling (`Brings`, `BroughtCount`). A merry kind is
not brought forward while she is sad, cross, tired or lonely.

## In a match of League of Legends

The match comes before her feelings: what she does there is decided by the match, and her feeling colours the words (and the
answer to a kill between two bows). `Rift.cs` tells what happened, `React` and `Next` in `Behaviour.cs` choose.

| it happens | she | words |
|---|---|---|
| the player dies | falls with them (`Defeat`), then waits on the ground with her hourglass (`Hourglass`) until the game says they are alive; then she gets up | `died`, then `revived` |
| ... within five seconds after Flash | claps and laughs (`Flashed`), and stays on her feet | `died_flash` |
| ... every third death | tut-tut (`Tut`), on her feet | `died_funny` |
| a kill | the bow (`Bow`) for the first and then in turns with the answer of her mood; not more often than every three minutes | `kill` |
| a double kill | always the bow; a second one while it is drawn gets a word | `double` |
| three or more, an ace | the big celebration, as before | `streak`, `ace` |
| health fills up at the base | drinks a potion (`Potion`) | `healed` |
| the key for home | her ribbons (`Ribbons`) | `recall` |
| a finished item | a small gladness, after the potion if she is drinking | `item` |
| level 6, 11, 16, fifty minions, a close call | a word, at most one in 45 seconds | `level6`, `farm`, `survived` |
| nothing | the sword, a rest, then one of: watching anxiously, the shield, a cheer, rarely the ribbons; then the sword again | |

While she lies on the ground nothing makes her jump up: a kill or an objective gets a word from there. She never blames:
the jokes about Flash laugh with the player. A game that does not say who is dead (an older one) gets the fall and no waiting.

Outside a match `EmptyHand` and `Tense` are stories of hers (`high_hand`, `play_hand`, `calm_tense`), never while she is
sad, lonely, tired or cross.

## Need for company: shares instead of points

A touch once took fixed points away. The need was nearly always at zero, and she never missed anybody. Now each thing done
together takes a **share** of what is there (`eased`):

| | Share of the need |
|---|---|
| stroke | 15% |
| three taps (play) | 12% |
| win, special day | 10% |
| two taps | 7% |
| a video together | 6% |
| tap, light toss | 5% |
| welcome back | from about 8% after some minutes to about half after hours (`Eased`) |

A share shrinks when the same thing is repeated within minutes. So a pat always helps a little and never fills her up.

- With the user there but no touch, she longs after an hour or so. Working side by side is slower.
- The more she longs, the gladder a touch makes her.
- She does not miss somebody she hardly knows: the need makes her lonely only from a bond of 15 on. A lonely moment of her own
  is different. It needs nobody in particular.
- In a match she fights beside the player and is neither lonely nor bored.

## Rough handling and making up

Rough handling is: too many taps, being shaken, a hard throw, or a second bump or rush shortly after the first. One bump alone
does not end a good moment. Only the moody nature takes even that to heart.

- It shows at once and ends what she was feeling by herself. She is cross, sad or low.
- For four minutes that is what is on her mind (`Sore`): the panel does not say instead that she misses a pat or is bored.
- For eight minutes nothing merry comes to her by herself (`Hurt`), and no merry story is told while she is sore. Real good
  news still gladdens her.
- **A stroke makes up for it for good.** It lowers the irritation and removes the offence. She does not become cross again
  over the same thing.
- A restart does not make it undone (the entry `hurt`).

She shows that it was too much. She does not reproach the user for it afterwards.

## Energy

- Being awake costs energy, and long work takes it down the furthest. Rest gives it back, a short nap only a little. A few
  minutes away give next to nothing (`drain`, `tiredTo`).
- The night weighs on her, most at about half past three. How late her night is depends on the nature.
- **The wave** (`Wave`) lifts and lowers her energy by up to 20 points, in 46 to 64 minutes by nature. No period divides a
  day, so she is not tired at the same hour every day. When she is low already, the wave takes less.
- Very long work tires her more and more slowly, so a long day does not end at the floor.

## Stories

When nothing happens she tells little stories: two to four movements that belong together, with one line at most. There are
nine kinds (`Mind.Family`): calm, playful, affectionate, restless, tired, sulky, focused, blues, high spirits.

**Choice** (`Mind.Plan`): first the kind, by how well it fits her feeling and nature (`Rank`, `Chances`), then a story of that
kind that was not told today, or one of those told longest ago. Kinds that fit at least half as well as the best one are in
the draw. The kind just told counts for less.

**Conditions** of a story (`CanTell`, `Scene.Suits`):

- `only`, `never`: natures. `minBond`, `minEnergy`: how close and how awake she must be.
- `.In(...)`, `.NotIn(...)`: feelings in which it is told, or is not.
- Built in: nothing with a merry or smiling clip while she is cross, sad or tired, and nothing gloomy while she is happy or
  excited (`Scenes.Merry`, `Scenes.Gloomy`).
- A story with a walk needs room beside her. It never opens with the clip that was just on.

**Rest:** a story rests 20 minutes, or 15 when nothing else is left, and a quarter longer each time it was told today
(`Scenes.Again`), so that the favourites leave room for the others. Some clips have a rest of their own (`Scenes.Rest`), so
that the joke, the heart or the mirror stay special.

If her feeling turns to the opposite, the story stops after the step on screen (`Jars`). After a low story she does not go
back to the pose with a smile: she stays seated or stands with a calm face (`AfterLow`).

Between two stories she gives short looks that suit her feeling (`looks`, `ownLooks`). At her laptop there are none: the film
of her work runs on without a cut, and her feeling is in her words. A jump to another frame of the same film showed two
heads for a moment and another face after it.

## Choosing the movement for a reaction

The table `answers` in `Mind.cs` has a row for each kind of thing that happens (`Mind.On`) and a column for each group of
feelings (`Mind.Side`):

| Side | Feelings |
|---|---|
| `Good` | happy, excited |
| `Calm` | calm |
| `Low` | sad, lonely, and calm with the shade "low" |
| `Worn` | tired, bored, and calm with the shade "drowsy" |
| `Cross` | cross |
| the sixth column | cross, for the gentle natures |

A cell is a small pool of clips. `Pick` prefers what fits her and what she did not just do. Of two clips the last one is not
given again. An empty cell means: a word is enough.

The row `Limit` (Claude's limit is reached) is the same in every column: she is sad about it whatever her mood, and cross
with nobody.

Some answers have rules of their own: `Tap` (nature, part of the figure, patience), `Stroke` and `Welcome` (a second half,
`Then`), and `TaskEvent` (every third and fifth task, relief after a failure).

To give an answer more variety, add a clip to a cell. The checks insist on this:

- No party when she is low, worn out or cross.
- The gentle ones neither scold nor pout.
- The clip `Shy` and its smile answer the long press alone, never a tap or a stroke.
- Every answer to a tap has words (`Azusa.TapLine` in `Behaviour.cs`).

## Lines

`Lines.cs` holds one dictionary. The key is the occasion. With a suffix it is the same occasion in the colour of a feeling:

| Suffix | Used when she is |
|---|---|
| none | anything; the plain lines |
| `.up` | happy or excited |
| `.low` | sad, or calm with the shade "low" |
| `.lonely` | lonely |
| `.sleepy` | tired, or calm with the shade "drowsy" |
| `.bored` | bored |
| `.cross` | cross |
| `.gentle` | cross, with a gentle nature; for some rough or urgent occasions a gentle nature always uses it (see `Tell`) |

**Fallback** (`Lines.Pick`): the lines in the colour of her feeling; for lonely, if there are none, those for low; otherwise
the plain ones. A missing suffix is therefore no error.

**Mixing:** plain lines are mixed in now and then where they fit as well: for up, for bored with two exceptions, and for the
occasions in `plainFits`. Two exceptions: cross, nothing is ever mixed in, if there are cross lines; and nothing is mixed into
`rushed`, because nobody calls "slow down" who enjoys the speed.

**No repetition:** the last lines of a set are barred: one of two or three lines, two of four, five of eight (`Barred`).

Lines of her stories begin with `self_`. When she is cross by herself she uses `sulk_own` ("It's not you. I'm only grumpy.").

These lines stay exactly as they are: `held.sleepy`, the second and third of `stroke.cross`, `stroke.lonely`,
`tap_pat.lonely`, and "Not like that!" in `annoyed`. New lines beside them are welcome.

## What is saved

In `settings.txt`, about every five minutes, soon after she was moved, when the screen is locked, when a setting changes, and
when she is closed:

| Entry | Content |
|---|---|
| `personality` | the number of the nature |
| `mood` | the levels, what is left of yesterday and for tomorrow, and the time |
| `life` | the moment that holds her, when the next one is due, the shares of her feelings, the moments of the last 90 minutes, the stories told, and a check sum |
| `hurt` | what was rough and how long ago, and when she last left each feeling |

- The time the program was closed counts as rest.
- A damaged entry is ignored as a whole. It never leads to half a mood.
- Moments and stories are saved by key and name. An unknown one is passed over, so you can add and remove them freely. A
  renamed one is only forgotten.
- Use only letters, digits and `_` in keys and names. Space, comma, colon and `=` have a meaning in the entry.

## Before you start

- Work in a copy of the folder or on a branch. The clips must be reachable as `assets\`. See [TESTING.md](TESTING.md).
- C# 5 only. Save the files as UTF-8.
- The program is written with its Arabic texts. Every Arabic text needs its English one in `Tongue.cs`. If you do not write
  Arabic, ask for help in your pull request. Do not leave English in its place.
- **A key may stand only once** in `Lines.cs` and in `Tongue.cs`. A second one compiles, but the program stops with
  `TypeInitializationException` when it first needs the table.
- Close her before you build, if she runs from the same folder.

The commands of the recipes:

| Command | What for |
|---|---|
| `powershell -ExecutionPolicy Bypass -File .\build.ps1` | builds both programs and runs all checks |
| `.\AzusaTest.exe moods` | mood, answers, stories, lines; takes seconds and lists every failure |
| `.\AzusaTest.exe part 4` | among others, that every Arabic text has its English one |
| `.\AzusaTest.exe mood all productive` | an invented day of every nature: feelings, levels, reasons, minutes in each feeling |
| `.\AzusaTest.exe test` | everything, once more, before you hand it in |

`moods` prints every `FAILED: ...`; `test` and `part` stop at the first one. All three then end with exit code 1.

**Build and run `mood all productive` once before you change anything**, and keep the output to compare with it. The invented day
always draws the same numbers. So it can look nearly the same after your change, and a new moment need not come up in it.

`mood` also knows `ignored`, `poked`, `gaming`, `failing` and `restart` in place of `productive`. The console may not be able
to show the Arabic reason. The key before it, such as `sad.own` or `up.done`, is enough.

Some checks count over many invented days. A new moment or story changes the draw, so such a check can fail narrowly although
your line is right. Find out why first. Do not loosen the check to get rid of it.

The recipes 1, 2 and 3 were followed word for word in a copy of the project, and all checks named there passed. For 4, 5 and 6
the example was built and passed `moods` and `part 4`, but it was not tried on the screen.

## Recipe 1: a line, or a variant for a feeling

1. Find the occasion in `src/Lines.cs`.
2. Add a line to a set, or a new set with a suffix from the [table](#lines):

   ```csharp
   { "music.lonely", new[] { "This song... stay and listen?", "Listening together is nicer.", "This one is better with two." } },
   { "speakers.low", new[] { "The room has a song again.", "Out loud it feels less empty." } },
   ```

   The first one is an existing set with a third line. The second one is new. Nothing else is needed: `Pick` finds it.
3. A wholly new occasion also needs code that says it: `Tell("key")`, or the `line` of a reaction (recipe 4).

A good line is short, true for what is on screen, and would not hurt anybody who reads it. A low line may accept help. It does
not ask for it. A cross line is grumpy, not mean.

**Checks:** build, then `moods`. `Words` and `Moods` enforce:

- at most 45 characters, with the longest possible name in place of `{name}`; only plain characters, ♡ (`\u2661`) and ♪
  (`\u266A`);
- no word from the list `banned`; no Arabic;
- a sentence belongs to one occasion: the same words may not stand under another key. (Two suffixes of one occasion may share
  them, but it is better if they do not.)
- at least two lines in every suffix, and at least six for the frequent occasions;
- a known suffix, and a plain set for it to fall back to;
- a `.cross` line has no ♪ and does not contain "Yay" or "Great".

## Recipe 2: a moment of her own

1. Add a row to `Mind.Moments` in `src/Mind.cs`, in the block of its feeling:

   ```csharp
   new Moment("new_pen", Band.Happy, "جرّبت قلماً جديداً", 1, 0, "2122231", "2221"),
   ```

   In this order:
   - the key, for the code and the saved entry;
   - the feeling;
   - the name, in Arabic, at most 30 characters: what happened, without blame;
   - the force: 1 is usual, the present ones go from .8 to 1.1; at 0 and calm she is simply calm, above 0 she is a little
     content;
   - the lift of her energy: 0 for most, more for the exciting ones;
   - seven digits, how well it suits each nature: dynamic, timid, cheerful, caring, moody, diligent, sleepy. 0 is never, 2 is
     good;
   - four digits for the hours: morning (from 5), afternoon (from 12), evening (from 17), night (from 22).
2. Add the English name in `src/Tongue.cs`, beside the other moments, as a phrase without a subject:

   ```csharp
   { "جرّبت قلماً جديداً", "has tried out a new pen" },
   ```

It needs no line and no clip. The feeling brings its own looks, stories and words.

**Checks:** build, `moods`, `part 4`, then `mood all productive`. They enforce:

- key and name are used once; seven and four digits; the length of the name;
- at least five moments for every feeling and every nature;
- the moment really leads to its feeling with every nature, within six minutes, and is the reason in the panel;
- there is an English name, and it fits the panel;
- over invented days: every feeling comes by, the low ones do not prevail, feelings last 13 to 16 minutes, no leaps.

In the output of `mood`, compare the last line of each day (`minutes:`) with the one from before your change. Equal numbers are
no fault: see [above](#before-you-start).

## Recipe 3: a story

1. Add a row to `Scenes.All` in `src/Scenes.cs`, in the block of its kind:

   ```csharp
   new Scene("calm_letter", "تفكّر في رسالة", F, 0, 0, 0, 0, C(Act.Aside, 1200), C(Act.Puzzled, 1000), C(Act.Pleased, 0, "self_letter")),
   ```

   In this order: name, title for the panel, kind (`F` calm, `P` playful, `A` near you, `R` restless, `T` tired, `S` sulky,
   `W` focused, `B` blues, `X` high spirits), only these natures, never these natures, least bond, least energy, then the
   steps.
   - `C(clip, pause, line)` plays a clip once. The pause (ms) is how long she stands after it.
   - `H(clip, hold, pause, line)` stays in it for `hold` ms, at most 24 seconds (`Scenes.MaxHoldMs`) and on the shelf (`Perch`)
     at most five. It works only for clips that can be held (`Act.CanHold`).
   - `Walk` in place of a clip is a walk to the side that has room.
   - `.In(Lonely)` or `.NotIn(Low)` after it limits the feelings.
2. Add its line to `src/Lines.cs`. The key begins with `self_`:

   ```csharp
   { "self_letter", new[] { "Now I know how to begin it.", "The first line is always the hardest." } },
   ```

3. Add the English title to `src/Tongue.cs`:

   ```csharp
   { "تفكّر في رسالة", "Thinks about a letter" },
   ```

Tell it to yourself in one sentence first: "she looks aside, is puzzled, and has it". If the sentence does not work, the story
does not either. Take the meaning of the clips from their comments in `src/Act.cs`, and look at them:
`.\AzusaTest.exe sheet 41 240 out.png` draws one as a strip.

**Checks:** build, `moods`, `part 4`. `Stories` enforces:

- two to four steps, no clip twice in a row, one line and one walk at most, no longer than 40 seconds (50 for low stories and
  those with a seat), pauses of at most four seconds;
- only clips that mean nothing else (the list `allowed`). A new movement must be added to that list on purpose;
- sitting down comes last; after the stool or the ledge she stands a moment;
- nothing merry or smiling in a tired, sulky or blue story, and no gloom in a playful one;
- a laugh only after her joke, open arms never first, a heart only from a bond of 20 on;
- the gentle natures do not glare: a story with `Pout`, `Huff` or `Folded` is barred for them (`Gentle` as "never");
- every `self_` line is used in a story, and every line named in a story exists;
- every nature in every state still has enough to tell, without telling the same thing soon again.

The number of stories also stands in `README.txt`. Then see it once on the screen: a check knows that a story keeps the
rules, not that it is beautiful. No command plays one chosen story. She tells it by herself when it suits her, so look at its
clips one by one first (`sheet`), and at their transitions (`fade`, see [TESTING.md](TESTING.md)).

## Recipe 4: answer a new event

The example is a kitchen timer that the user would have set in her menu. It does not exist. It only shows the places. If your
event means that she looks at something new on the computer, it also needs a switch and a line in [PRIVACY.md](PRIVACY.md).

1. **`src/Happenings.cs`:** a number for the news. Numbers from `GameStart` on belong to the match and are dropped when match
   events are off, so take a free one below it. Report it with `happenings.Post(Happenings.TimerDone)`.

   ```csharp
   Asked = 7, TimerDone = 8,
   ```

2. **`src/Mind.cs`, `Ev`:** a number at the end, a larger `Count`, and an Arabic name at the end of `Names`:

   ```csharp
   Rushed = 34, TimerDone = 35, Count = 36;
   ```

3. **`src/Mind.cs`, `effect`:** a row at the end: joy, mood, irritation, company, boredom, bond. Take a similar event as a
   measure. Leave company at 0. A share for it belongs in `eased`, and only for something done together.

   ```csharp
   { 5, .5, 0, 0, -8, 0 }
   ```

4. **`src/Mind.cs`, `static Mind()`:** add it to the call of `Turns(...)` if it should turn her feeling, and to `Brings(...)`
   if a story should follow. `tiring` and `lasting` only if it costs energy or colours tomorrow. Most small things need none
   of this.

   ```csharp
   Turns(Band.Happy, 3, 6, Ev.TaskDone, Ev.TapPlay, Ev.Stroke, Ev.Music, Ev.Back, Ev.Big, Ev.TimerDone);
   ```

5. **`src/Lines.cs`:** at least two plain lines, and variants where the plain ones do not suit a feeling:

   ```csharp
   { "timer", new[] { "Ding! Time is up.", "The timer rang!", "Time! How did it go?" } },
   { "timer.low", new[] { "Time is up. That went by gently.", "Ding... all done." } },
   ```

6. **`src/Behaviour.cs`, `feltBy`:** connects the line with the event. Without it she says it and feels nothing.

   ```csharp
   { "timer", Mind.Ev.TimerDone },
   ```

7. **`src/Behaviour.cs`, `React`:** one more branch. `on` names the row in the table of answers, so her feeling chooses the
   clip:

   ```csharp
   else if (events && thing == Happenings.TimerDone) { on = Mind.On.GoodNews; line = "timer"; }
   ```

   If no row fits, add one to `Mind.On` (number, `Count`, `English`) and to `answers`, with all six cells. In `TakeEvents` the
   switch for it must drop the event when the user has turned it off.
8. **`src/Tongue.cs`:** the English name of the event, for "What moved her last".
9. **`src/Tests.cs`:** a check. If it makes her glad, add it to the list `lifting` in `OwnLives`. It is then tried with every
   nature and out of several feelings.

A tap, a stroke or a task calls `Feel` in `Mind`. Do not give such a line an entry in `feltBy` as well, or she feels it twice.

**Checks:** build, `moods`, `part 4`, `test`. They enforce that names and numbers match, that all levels stay between 0 and
100, that there is an English name, and the rules for the table of answers. A missing row in `effect` ends in
`IndexOutOfRangeException`. That she really answers on the screen is a matter for the live trial: see
[TESTING.md](TESTING.md).

## Recipe 5: a whole new feeling

Think twice. A moment, a shade of calm or a few lines often do what you want. A new feeling is right only if it looks
different, has reasons of its own, and the user can do something about it.

The example is "worried", a low feeling that only moments of her own bring. That is the simplest kind, because no level
belongs to it.

In `src/Mind.cs`:

1. **`Band`:** a number, a name, an English word and a tone. A low feeling goes between `Tired` and `Cross`, so `Cross` moves
   up by one. A merry one has to stand before `Bored`. Use the names, never the numbers.

   ```csharp
   Sad = 5, Tired = 6, Worried = 7, Cross = 8;
   ```

   In `Tone`, begin with an existing colour, here `"low"`. For a new suffix, add it to the list of known ones at the end of
   `Tests.Moods` too.
2. **`want`:** a column at the same place for every nature. Take the share from another feeling. Each row adds up to 1.
3. **`lately`** and **`leftAt`:** their length is written as 8. Make it 9, or `Band.Names.Length`.
4. **`Moments`:** at least five for every nature (recipe 2).
5. **`Enters`, `Stays`:** when it begins and when it ends. With a level behind it the way out lies a little past the way in,
   so that the word does not flicker. For a feeling without a level both are:

   ```csharp
   case Band.Worried: return Held && Moments[moment].Band == Band.Worried;      // no level of its own: only a moment brings it
   ```

6. **`Strength`:** a value from 0 to 1. Without a level: `v = 1`.
7. **`Take`:** where a moment moves the levels. **Without a case it acts like a calm one**, and she looks content while she is
   worried:

   ```csharp
   case Band.Worried: rest[Joy] = SadAt + 5 - at; break;
   ```

8. **`Leap`:** to which side it belongs. **`Turn`:** if it is low, add it to `low`, so that a stroke ends it.
9. **`WhyKey`, `Why`, `Help`:** a key, a reason and an advice. Without them the panel says that she needs nothing.
10. **`Taking`:** its column in the table of answers. Without it she answers as if she were calm.
11. **`ownLooks`:** an entry at its place, with short looks or `null` for those of its group.
12. **`Chances`:** which kind of story may be told. Here the blues, so it goes beside `Band.Sad` in `glumNow`.

Elsewhere:

13. **`src/Scenes.cs`:** `Low` or `Glad`, so that nothing merry or nothing gloomy is told in it.
14. **`src/Behaviour.cs`:** `Upright`, if she should stand in a way of her own.
15. **`src/Shell.cs`, `DrawState`:** the array `pose` has one clip for each feeling, for her picture on the first page of the
    settings. Without an entry for the new last number that page fails.
16. **`src/Tongue.cs`:** the name, the reason and all moments. The settings and `README.txt` also say "eight feelings".
17. **`src/Tests.cs`:** the 8 in the check of the names, the array `bands` in `MoodDay`, the lists of clips allowed for low
    looks. Add checks of your own for what is new.

The saved entries `life` and `hurt` hold a list with one number for each feeling. After your change the old ones do not fit
and are ignored once. Her levels and her bond (`mood`) stay.

**Checks:** build, `moods`, `part 4`, `mood all productive`, `mood all ignored`, `test`. They find missing entries in the
tables (3, 4, 11, and 2 if a column is missing) and a moment that does not lead to its feeling (5). **They do not find** a
missing 6, 7, 8, 9, 10, 12 or 13. We left each of these out on purpose, and `moods` still passed. No check draws that page of
the settings either, so 15 is not found. Go through them one by one.

## Recipe 6: a new nature

Add it at the end. The saved nature is a number, so an order that changes would give everybody another one. The tables are all
in `src/Mind.cs` unless said otherwise.

1. **`Personalities`:** the Arabic name, after a `|`. Then a constant:

   ```csharp
   Diligent = 5, Sleepy = 6, Dreamy = 7;
   ```

2. **One more row** in `trait`, `want` (adds up to 1), `between` and `lean` (nine kinds). **One more value** in `glows`,
   `hurts`, `lifts` and `wavePeriod` (minutes; a number that does not divide 1440).

   ```csharp
   { 54, 0.95, 1.10, 0.60, 3.0, 1.00, .5, 4.5, 4, 1.10, 0.50, 62, 2 }       // trait: the columns are the constants TBase to TDrowsy
   ```

3. **`Moments`:** one more digit in the first group of every row. At least five moments for every feeling must not be 0.
4. **`Gentle`:** if she never scolds. Then also `Gentle` in `src/Scenes.cs`, and the places in `src/Tests.cs` and
   `src/Trial.cs` that name the timid and the caring one.
5. **`Tap`:** a case only if her single tap has a pool of its own. Otherwise she uses the common one.
6. **`src/Scenes.cs`:** `never` or `only`, where a story does not suit her.
7. **`src/Shell.cs`, `natures`:** one sentence about her for the settings. No check notices a missing one.
8. **`src/Tongue.cs`:** her name and that sentence. The settings and the README files also say "seven".

A nature should differ by what she does, not by one number. Start from the row that is nearest and change what makes her
herself.

**Checks:** build, `moods`, `part 4`, `mood 7 productive` and `mood all productive`, `test`. Nearly everything is tried with
every nature, so a missing row ends in `IndexOutOfRangeException`. They also enforce that every feeling comes by, that the low
ones stay the smaller part, that taps do not keep her glad, and that a day with some touches leaves her need in the middle.
Look at the page with the natures in the settings as well: we did not try whether an eighth button fits there (`AZUSA_PREFS`
draws the pages, see [ARCHITECTURE.md](ARCHITECTURE.md#environment-variables)).
