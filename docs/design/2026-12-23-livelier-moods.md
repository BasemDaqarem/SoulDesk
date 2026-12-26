# Livelier moods: design

> This is the first design, kept as it was written. Numbers, times and file names in it have changed since.
> The present state is described in [docs/MOODS.md](../MOODS.md).

Date: 2026-12-23. Branch: `livelier-moods` (from `main` at 4cc8528). `main` stays as it is, so the owner can go back at any time.

## Why

The owner's words: her mood should change more; even over long hours it stays nearly the same; the first two bars of the
personality panel (mood and energy) are always above half; nothing suitable happens that would turn her mood; choose
reactions and video scenarios for every mood so that the user does not get bored. The owner left the choices to us.

Simulated days agree: the mood bar has a median of 60 (5th percentile 44), energy a median of 92. Calm, content, happy
and excited fill 85% of the time. Bored and lonely are practically never seen, sad and cross under 1%. A two-hour sitting
shows about 70 stories from only 12 titles. Most reactions are one fixed clip whatever she feels.

## Goals

1. Both bars really travel: each is below 50 for 35-50% of the time the user is there, and each visits below 35 and above 70 on an ordinary day.
2. Every feeling is seen in ordinary use, whoever the user is and whatever the personality.
3. Every feeling looks different: its own stories, its own answers to events and touches, its own way of resting.
4. Personalities are told apart by which moods they fall into, how long they stay, and what they do there.
5. The user can always see why (the panel's reason line) and can always help (stroke, play, rest).

Revised on 2026-12-24 by the owner: a change of feeling every 12-16 minutes was still too slow. More interaction and more turning is wanted, so
all times became shorter (Part 1, "Pace"), what the user does turns her at once (Part 1, "What happens turns her"), and every change must have a
reason that can be followed, as with a person. The kinds of stories, clips and answers stay as they were.

Not goals: more talking; asking the user for attention; new clips that do not exist yet (they are only written as prompts).

## Boundaries (kept from earlier work)

- No distortion of the character. Lines in English, panel in Arabic. Lines are never suggestive and never blame the user for a mood she got by herself.
- The shy clip answers a long press anywhere; no reaction is tied to a particular body zone beyond the present head/body/legs answers. No frames in which the skirt lifts.
- The keyboard is watched for copy, cut and paste only. Nothing new is read, stored or sent.
- She does not nag: no extra bubbles for moods beyond the present rationing (`Chats`). News keeps its priority. While she works beside the user, a mood shows in her words, in short looks between, and in her answers; she stays at her laptop.
- The gentle ones (timid, caring) never scold the user. (Asking for the charger when the battery is almost empty is a plea, not a reproach.)

## Part 1: a life of her own (Mind.cs)

Moods came only from the user's events, and those are few and mostly pleasant. She gets small moments of her own.

**Moments.** About every 7-14 minutes of time awake with the user there (random, by personality), one moment of her own happens. Each is
an entry in a table: name (Arabic, for the panel), what it does at once to the levels, a pull that lasts 5-12 minutes, for a low one at most 10 (the resting point
of that level is moved, so the bar goes there and stays a while instead of springing back; half of the way takes two minutes), and the weights by personality and time of day.
There are 59, at least five for every feeling and everybody: happy, excited, bored, lonely, sad, tired, cross, and calm/content. Examples: a funny memory, a tune in
her head, a new idea, an old photograph, a sad story she read, a word that stuck in her mind, hair that will not behave, a riddle she cannot solve,
a bad night's sleep, heavy eyes after lunch, a second wind, everything seen already, wants company.

**Choice.** Weighted random. Weights: personality; time of day; feelings she has not had for long count for more, the feeling she is in or just left
counts for little; never the same moment twice within 90 minutes. No moment within three minutes of a strong real event or a hello, during a match,
or while a feeling is younger than two minutes; no low moment within five to nine minutes of good news, and nothing merry of her own within eight minutes of bad news.
The low feelings have a share together as well as each: what tired her leaves less room for a sad song. Real events stay stronger than moments: a finished task or a stroke turns a moment's low mood.

**Energy.** A wave of its own (period 46-64 minutes, by personality, amplitude about 20, phase by day and personality) on top of work, rest and night, and
ordinary presence costs more than now. A long day no longer ends at the floor: the lower it is, the slower it falls. The hidden gain from her own
sitting and coffee at every short pause of the user goes. A film watched without a touch is watching, not rest.

**Needs.** Small events and typing lower boredom only a little; only things done together (touch, play, music, a film) really meet it.
Company falls with touch, not with presence alone; in a match they are together, so she is not lonely there.

**What happens turns her** (`Stir`). A stroke, a game, a tap, music, a finished task, a welcome back or a win makes her glad at once, a failed task or a lost
match sad (cross once she has had enough of it), whatever she felt before. It lasts 2 to 10 minutes by event and personality, then she goes back to her own life.
Cross, she wants no games: what soothes her makes her calm first. Stroked within a minute and a half of something bad she is comforted (calm), and glad only the next time.
The same thing again within minutes counts for less each time and soon moves only her levels, so gladness cannot be farmed.

**No leaps.** Without an event she never goes straight from a low feeling to a merry one or back: she passes through calm. High spirits come out of gladness, not out of a low feeling (only a win may do that).
A story begun in one feeling is not told on in its opposite: the clip on screen plays out, the next step is left away.

**Pace.** A feeling lasts at least two minutes unless something happens, and does not give way to the one it replaced within three. It wears within about twelve minutes.

**Order of feelings.** A feeling no longer wins only by its rank: each has a strength (how far past its threshold it is, 0 to 1), the strongest
wins, rank decides near-ties, and cross keeps its precedence above a clear threshold.

**Personalities.** The table is spread by about 30% and gains the weights for the moments.

**Proportions.** One lost match is brought nearer to the other bad events; stroking counts less when repeated within minutes; irritation is damped by repetition
for things that are not the user's doing; one threshold for cross is used everywhere (by personality).

**Switch for the checks.** `Mind.OwnLife` (default on; the existing checks of single events run with it off, new checks with it on). Same seed and clock: same day.
Large steps and small steps of time must give the same result, as now.

**Saving.** The `mood` entry in settings.txt keeps format 3 unchanged, so the version on `main` can still read it after going back.
New state (moment, wave, story memory) goes into a separate entry `life`, ignored when missing or damaged.

**Targets**, for each simulated user type averaged over personalities:
without events from the user a change every 5-8 minutes on average; median visit to a feeling 4-8 minutes, 95th percentile at most 25, longest about 45;
at least six different feelings in a two-hour sitting (median). An event that does not suit her feeling turns it within a minute in at least 70% of cases.
No feeling under 90 seconds unless a real event ends it, hardly any going back and forth within three minutes, and no change between low and excited without an event.
Mean distance between personalities at least .25 with no pair under .10: half the sum of
the differences in the shares of the eight feelings, for the same user, averaged over the users (the shades of calm are not counted).
The five low feelings (bored, lonely, sad, tired, cross) together: at most 40% of the time on the average day of a user type, and no more than about 45% for the moody and the sleepy one.
Every feeling is seen in ordinary use. (The first version of this design asked for a change every 12-30 minutes and gave a share for each feeling.)

## Part 2: short movements and mood-keeping cuts (Act.cs, Azusa.cs)

Three new files were added on 2026-12-24, filmed for the low feelings: 33 (standing with a calm face, a true loop that can be held), 34 (looking out for
somebody who does not come; lonely only) and 35 (eyes fall shut, head sinks; tired only). The end of the film for 35 was spoilt, so after frame 178 she returns to her
stance through the film's own beginning, played backwards. After a low story she often stands in 33 instead of staying on the stool.

Clip numbers from 36 on (Act.Files + n) are pieces of the files: each has a source file and a first and last frame, and for some a part that swings or is held.
No new asset files; frame numbers of the first 32 files do not change (33-35 came later).

- Looks between: glance (1: 54-113), hair tuck (1: 110-190), head tilt (1: 318-370), pleased blink (6: 0-36), warm smile (7: 0-28), startled blush (20: 0-24),
  bashful smile (20: 196-219), wink (21: 0-20), looks aside (25: 0-44), chuckle (29: 0-41), short forms of 16, 18, 22 and 30.
- Low moods that stay low: sulk without the smile (5: 90-184), pout (6: 104-150), sigh on the stool (9: 61-118), tearful pout on the stool (9: 0-60),
  tired stare on the stool (9: 150-239, held by swinging; the seat on the shelf smiles in every frame and is no resting pose for a low mood), coffee without the broad smile (13: 0-196), thinking at the laptop (2: 860-975), amused reading (27: 550-700).
- Low moods have their own way of resting: after a story she stays seated for a while (on the stool) instead of standing with a smile.
- The standing clip does not always begin at the same frame. The puff with the wind (205-301) is her main waiting movement and stays, in every feeling: cross or sad, it is a huff.
- The sorry clip starts at frame 48 and the scolding one at 104: before that she still smiles.

Exact frames are decided by looking at them, both ends included.

## Part 3: stories (Scenes.cs, Mind.Plan)

- Two new kinds: the blues (sad) and high spirits (excited). At least six stories for every kind, built from the clips and the short movements, with the present story rules kept
  (seated clips last or followed by a pause, a laugh after her joke, nothing merry when low, no story in which she droops on the stool while she is happy or excited, no standing smile between two angry faces, and the gentle ones do not glare).
- Choice: kinds within half of the best fit, drawn at random by fit squared, less for the kind just told; merry kinds never while cross, sad or worn out.
  Inside a kind: not told today first, then the longest ago. A story rests 20 minutes, or less when nothing else is left. Reading, looking around and coffee get a rest time.
- Affectionate stories need less closeness: 20, 30 and 40 in place of 40, 50 and 60.
- Story memory survives a restart (`life` entry).
- Targets for a two-hour sitting at the lively pace: at least 22 different stories (now 11-12), under 15% told again within 10 minutes (now 46-80%).

## Part 4: answers by feeling (Behaviour.cs, Mind.cs, Lines.cs)

| What happens | Good mood | Calm | Sad or lonely | Tired or bored | Cross |
|---|---|---|---|---|---|
| Task finished (every third: her victory dance, every fifth: the dance; not when low, worn out or cross) | cheer, victory, dance | celebrate, glad | warm or bashful smile, glad | glad short, pleased blink | pleased blink, turns away; never a party |
| Task failed | sorry | sorry | sulk without smile | sigh | scold (gentle: sulk) |
| Two taps | heart; right after a heart the dance | the same | warm smile, pat | warm smile | pout (gentle: shy) |
| Three taps | laugh, butterfly, dance | joke, butterfly, laugh | chuckle: it cheers her up | wink | scold (gentle: sorry) |
| One tap | playful pool | by personality | glance, shy, warm smile | glance, looks aside | scold or pout (gentle: shy) |
| Stroke | pat, heart | pat | pat, then warm smile | pat, eyes closed | pout, then pat: it softens |
| Music | dance | dance, sway | sway | head tilt | a word only |
| Good news on the device | glad, heart | glad, heart | warm smile | pleased blink | turns away (gentle: glance) |
| Bad news on the device | sorry | sorry | sulk | sigh | pout (gentle: sulk) |
| Something new on the device | curious | curious | short curious | looks aside | turns away (gentle: glance) |
| Match: kill, streak, win | dance, cheer, victory | same | glad, cheer | glad | cheer: a match wins her over |
| Match: death, loss | sorry | sorry | sulk | sigh | scold at the enemy |
| Welcome back | open sway | wave | glad | small wave | turns away (gentle: glance), then a small wave |

The battery almost empty: she asks for the charger with a mild scold, and without one (as bad news on the device) when low or worn out.
Each cell is a small pool, chosen with `Pick`, never the same twice in a row where there are two. The word and the clip must agree: the feeling is taken once, before the event is felt, for both.
Lines: a toned set is mixed with the plain set where the plain lines fit, never when she is cross; at least two lines in every tone; new toned lines for the frequent keys; tones for bored.
"I'm bored" is said only when she is, at most once in fifty minutes. Sets of two or three lines no longer run in a fixed cycle.

## Part 5: video scenarios (now docs/prompts/moods.md)

One file in the style of `PROMPT-new-reactions.txt`, ready to paste into the video tool: at least two scenes for every feeling, first those that no existing clip can supply
(a standing loop without a smile, lonely, standing tired, plainly sad, truly cross, standing bored), each saying where it will be used and how the file is to be named.

## Checks

`build.ps1` ends in ALL OK; the full trial passes; simulated days meet the targets above, with the numbers before and after in the final report. A check that pins the
old balance may be changed only where this document asks for it, and each change is listed.
