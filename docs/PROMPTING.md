# Prompts for new films

Her clips began as films from AI video generators. For a new one we give the generator a picture of her on flat green,
and a text. This page explains how our texts are built and why. The texts themselves are in [the
library](prompts/README.md). How a film becomes a clip is in [CLIPS.md](CLIPS.md).

Contents: [never](#what-we-never-ask-for) · [generators](#generators-and-settings) · [pictures](#the-reference-pictures)
· [parts of a prompt](#the-parts-of-a-prompt) · [template](#a-template-to-copy) ·
[checklist](#checklist-before-you-accept-a-film) · [what went wrong](#what-went-wrong-and-what-helped) · [an
example](#one-example-from-the-idea-to-the-clip)

## What we never ask for

[ACCEPTABLE-USE.md](../ACCEPTABLE-USE.md) comes before every idea. It is also part of the [license](../LICENSE): whoever
breaks it may not use her pictures at all. For prompts it means:

- Nothing sexual, suggestive or revealing. No kissing, no lip biting, no swaying hips, no posing for the viewer.
- Her clothes stay as they are. **Her legs are covered by opaque mauve tights in every prompt**, by long pyjama trousers
  when she sleeps.
- The skirt may swing with an ordinary movement: a turn, a hop, kneeling. It is never what the scene is about: no wind from
  below, no high kicks, no posing with it. Asking for a still skirt, as the prompts here do, gives the films that are easiest to use.
- No camera from below and no close-up of the body. The camera shows the whole figure from the front, or from the side
  when she walks.
- She is an adult, and the prompt says so: "a young adult woman".
- No real person, and no brand or logo on what she holds.

If an idea needs one of these, it is the wrong idea. Do not look for softer words for it.

## Generators and settings

| | A generator with a last frame and a negative field | A generator with one picture, such as Muse |
|---|---|---|
| Mode | image to video | image to video |
| Pictures | first **and** last frame, the same picture in both | one picture, the first frame |
| Format we asked for | 9:16 upright, 24 frames a second | 2:3 upright; if missing, automatic after the picture |
| Length | 10 seconds; 5 to 8 for most basic movements; 20 for long loops | 10 seconds |
| Quality | the highest, no draft | no setting in our notes |
| What must not happen | its own negative field | no such field: it goes into the prompt, in the line `NOT` |
| How it ends | last frame, and the last sentence | only the last sentence, so it is said twice and in plain words |
| Sound | the clips have none | asked for silence; the sound is thrown away anyway |
| Prompts for it | [moods](prompts/moods.md), [reactions](prompts/reactions.md), [loops and events](prompts/loops-and-events.md), [basics](prompts/basics.md) | [standing](prompts/standing.md) |

These are the settings our prompts were written for. Other generators work the same way if they can start from a
picture. Read their terms before you publish a film made with them.

**The format of the picture.** The clips are 768 x 1152 (2:3), 24 frames a second (`SourceW`, `SourceH` and `Fps` in
`src/Clip.cs`), and `tools/newclip.py` takes only films of that size. If a generator wants 9:16, let it **pad** the
picture, or add the same green above and below yourself. Never let it crop her. Bring the film to 768 x 1152 afterwards,
with her head and feet inside.

## The reference pictures

| Picture | What it is | For |
|---|---|---|
| [calm.png](reference/calm.png) | standing, calm face, lips closed | every low feeling, and quiet standing |
| [smile.png](reference/smile.png) | the same stance, soft smile | glad feelings, events, celebrations |
| [walk-right.png](reference/walk-right.png) | side view, walking to the right | walking and turning |

All three are 864 x 1296 on flat green `#00B140`. Her tights are already on, so the generator has to copy them and not
to invent them.

These three files were prepared for the library. No film has been made from them yet, so we do not know how well a
generator keeps the tights. Check every frame. Films that came back from the generator with bare legs were dyed or
refused: see [Her tights](CLIPS.md#her-tights).

**Choose the picture by the feeling at the beginning and at the end.** The generator copies the face of the picture at
both ends. A sad film from a smiling picture begins and ends with a smile, whatever the text says. This is why the calm
picture was made before any sad film.

### Another starting picture

Some scenes begin in an armchair, on a bean bag, or with a sword in her hand. Their first picture has to be made before
the film. There are two ways.

**From a clip in use.** You need the built program and the clips in `assets\`. This writes one frame at full size on the
flat green, with her tights on:

```powershell
.\AzusaTest.exe still 23 36 armchair.png      # clip, frame, file
```

Frames that we looked at: 23 / 36 armchair with popcorn, 10 / 0 asleep on the bean bag in long pyjamas, 31 / 0 with the
sword, 2 / 0 at the laptop, 15 / 0 on the ledge, 8 / 40 in the air.

**With a picture editor that takes a description.** Give it `calm.png` or `smile.png` and this text:

```text
Change only the pose in this picture. The same young adult woman, the same drawing style: [ONE SENTENCE: the new pose,
and the object if there is one].

Keep everything else exactly as it is: her face, olive-green eyes, beige-blonde hair, earrings, pink cable-knit
cardigan, white collar with a pink bow, pink and lilac plaid pleated skirt that hangs down and covers her as before,
opaque matte mauve tights covering her legs and feet completely, lilac strappy heels, her size, and the flat green
background (#00B140).

Her whole body and the whole object are inside the picture with an empty margin on all sides. No shadow, no floor, no
gradient, no text. Same picture size.
```

For a sleeping picture replace the clothes by "long pink pyjamas with long sleeves and long trousers down to her ankles,
white slippers". For another face in the same stance:

```text
Edit only the face of this picture. The same young adult woman, the same picture, but with a calm neutral face: the
smile is gone, lips closed and relaxed, the corners of the mouth level, eyes open and looking at the viewer, eyebrows
relaxed. Not sad, not angry, not tired: simply quiet and attentive.

Keep everything else exactly as it is: identity, eye colour, make-up, hair, earrings, clothes, skirt, opaque mauve
tights, pose, hands, shoes, size and position in the picture, and the flat green background (#00B140). No crop, no new
light, no shadow. Same picture size.
```

Look at the result in full size, next to the picture you started from: same face, same size, five fingers on each hand,
tights on, skirt down. Look into the narrow gaps between arms and body. A pale spot of an old backdrop there comes back
in every frame of the film. We had that in the films for clips 33 and 34, and it had to be painted out frame by frame.

## The parts of a prompt

The order is always the same: what the picture is, what she does, what stays, what must not happen, how it ends.

**1. The first frame.** "Animate this picture. It is the first frame." It tells the generator to continue this picture
and not to draw another woman like her. For a film with a last frame the same picture goes into both places. Then she
comes back to where she began, and the clip joins her standing clip without a jump.

**2. An adult, alone, on green, for background removal.** "For background removal" says what the film is for. It is
there to keep rooms, floors and light effects away.

**3. One shot, one length.** "One continuous 10 second shot, no cuts" or "10 second seamless loop". Say which of the two
it is. A cut in the film is a cut in her.

**4. The feeling in one sentence, with its limit.** "A quiet sadness: soft and gentle, never dramatic, no crying." The
limit is as important as the feeling, so that sad does not become weeping and cross does not become rage. For low
feelings add "She does not smile at any time", because a smile likes to come back at the end.

**5. A timeline by seconds.** One line for each step, one or two movements in each line. Name the part of the body, the
direction and the speed: "her eyes lower", not "she becomes sad". Four to seven lines are enough for 10 seconds.

**6. Still moments.** "3-7 s: she stays like this, almost completely still." The program can hold a clip by swinging
between two calm frames for as long as it needs (`Swing` in `src/Act.cs`). That works only if the film has such a part.
In a film with several looks she returns to the first face after each one, so that each can be cut out on its own.

**7. Return to the first frame.** The last line of the timeline and the last sentence of the prompt both say it.

**8. The identity block.** Face, eye colour, hair colour, hairstyle, build. Colours are named ("olive-green",
"beige-blonde"), because they drift. "Do not redraw her, do not make her rounder, warmer or rosier" was added after a
film in which she was.

**9. The clothes.** Every piece by name, the tights first of all, and the sentence about the skirt. What is not named
may change.

**10. The camera block.** Static, no zoom, constant size, the whole body with a margin, hands inside the frame, feet on
their spot. A hand that leaves the picture is cut off for good.

**11. The background block.** One flat green, `#00B140`, the same in every frame, no floor, no gradient, no shadow, no
green light on her. The tools cut her out by this green. White or cream does not work: her cream cuffs were cut away
with it. Blue is too near to the lilac of her skirt.

**12. What must not happen.** General things (wind, text, extra fingers, another face) and what *this* scene could turn
into: tears for sad, shouting for cross, jumping for glad. Some generators have a field for it. For Muse it stands in the prompt.

**13. Props.** One prop at most. Say its size, colour and shape, that it stays the same, and where it comes from and
goes to: "out from behind her back", "behind her back where it disappears".

**14. Sound.** "Silence." The clips have no sound. "She does not speak" also keeps her lips still.

**15. The final sentence.** "IMPORTANT: she ends exactly as in the first picture", with pose and face. It stands last
and alone, because the whole joint to her other clips depends on it.

## A template to copy

For a generator with one picture and no negative field. Replace what is in square brackets. Keep the rest.

```text
Animate this picture. It is the first frame: a young adult woman standing alone on a solid chroma key green screen
(#00B140), for background removal. One continuous 10 second shot with a completely static camera, no cuts.

She starts in her standing pose. [ONE SENTENCE: what she feels and how strong it is.] [For a low feeling: She does not
smile at any time.]

0-1 s: [still, then the first small sign in her face].
1-3 s: [the movement that shows it].
3-7 s: [she stays like this, almost completely still. Only slow breathing and one slow blink.]
7-8.5 s: [the way back].
8.5-10 s: back to exactly the first frame, completely still.

[ONE SENTENCE about the tempo. If one part matters most, say which.]

Preserve exact facial identity, olive-green eye colour, beige-blonde hair colour, hairstyle, clothing and body
proportions of the first frame in every frame. Same slim build, same slender adult face shape, same eye size, same
natural pale cheeks and same cool soft colours as in the picture: do not redraw her, do not make her rounder, warmer or
rosier.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time.

The camera never moves: no zoom, no pan, no push-in. She stays the same size and in the same place. Full body visible
with empty margin on all sides. Both feet stay flat on the same spot. Her hair moves only with her own head.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame, the same green in every frame. No room,
no floor, no gradient, no objects. No shadow and no reflection on the green, no green light on her skin, hair or
clothes. Lighting soft, even and constant.

NOT: no wind, no text, no icons, no effects, no particles. No bare legs, no skirt lifting. [WHAT THIS SCENE COULD TURN
INTO: no tears, no shouting, no jumping ...] No walking, no turning around. Hands have five clear fingers and stay
inside the frame.

SOUND: silence. She does not speak, no music, no voice.

IMPORTANT: she ends exactly as in the first picture, same place, same pose, same framing: arms at her sides, [calm face,
lips closed, no smile / soft smile].
```

For a generator with a last frame and a negative field: put the same picture into both places, take the `NOT` line out,
and use this in the negative field. Add the words for your scene at the beginning, and "smile" for a low feeling.

```text
bare legs, skirt lifting, skirt moving, see-through tights, changed outfit, suggestive pose, room, floor, ground,
scenery, gradient background, cast shadow, reflection, green spill on skin, different face, different eye colour,
different hair colour, different hairstyle, anime style, 3D doll style, wind, flying hair, camera movement, zoom,
cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## Checklist before you accept a film

Look at it once at normal speed, once frame by frame, and next to her standing clip.

1. **Her legs are covered in every frame**, from the hem to the toes, by one opaque colour.
2. **Under the skirt only opaque tights show**, in every frame, also while it swings. If anything else shows, those frames are
   left out or covered, or the film is refused.
3. The first frame is the picture you gave: same face, same width of the body.
4. Face, hair colour and eye colour are the same in the middle and at the end.
5. Hands: five fingers, not melted together, not cut off by the edge. Short blur in a fast movement is acceptable.
6. Both feet are visible and stay on their spot. Head and feet have a margin.
7. The camera did not move closer or to the side.
8. The green is one colour, without shadow, floor or gradient.
9. No smile in a low scene, especially not in the last second.
10. Nothing was added: no text, no second prop, no effect.
11. She comes back to the first picture. If only the last second is spoilt, this can be repaired. A fault in the middle
    cannot.

If a point fails, make the film again, unless the fault is only in the last second. If the same fault comes back three
times, take out the line of the timeline where it happens and give its seconds to the line before it.

## What went wrong and what helped

| What happened | What helped |
|---|---|
| A sad film began and ended with a smile | the calm picture as first and last frame, and "She does not smile at any moment, not even at the end" |
| The end of a loop did not match its beginning | the same picture as first and last frame. The sentence alone is not enough. `.\AzusaTest.exe loop <clip>` shows where a clip can repeat |
| Around the end of a loop she looked like the picture for a moment, and before and after it like the film | leave those frames out. In the popcorn film the first half second and the last second and a half were left out, too: other hair, a double image at the join |
| At the end she did not move back but faded into the last picture (clip 35) | the frames after 178 were left out. She returns through the beginning of the film, played backwards |
| Between two looks she did not come back to the calm face (clip 36) | the way back was made while cutting: one look played backwards, the others with pictures calculated between two frames. The later prompts say "completely still" after each look |
| Her face changed from one frame to the next between two looks (clip 39) | the cut lies exactly there |
| She was drawn wider than she is | "Same slim build ... do not redraw her". The film without this sentence had to be narrowed to about 93 percent of its width, the four with it to between 94 and 98 (measured at the cut clips; one film each, so it is a hint, not a proof). `tools/newclip.py --narrow` does it |
| Hair too yellow, colours warmer from second to second | colours named in the identity block; `newclip.py` brings every film to the colours of clip 33 |
| The camera jumped closer in the last seconds (clip 24) | the clip ends at frame 160, before the jump |
| A stray mark beside her hand (clip 27) | the first 12 frames and the end were left out |
| The skirt lifted: in the puff while she stands, and in turns with the sword | those frames are not in the short pieces. The new prompts name the puff in the line about wind, and ask for sword and arms without a spin. Since 31 December 2026 an ordinary swing over opaque tights is allowed |
| The hem slid up when she lifted a leg, on the ledge and on the stool | "her knees stay together", feet that stay on their spot, no crossed legs |
| Olive rims in thin hair, green left between arm and body | "no green light on her skin, hair or clothes"; the rest is done by `tools/degreen.py` |
| Her green eyes were cut out with the backdrop | `tools/greencut.py` keeps small green spots that do not have the colour of the backdrop |
| Blurred hands when she folds her arms or claps | "slowly", "every finger clearly visible". Some blur stays |
| A film with another face and other colours, but good movement | refused. She is recognised by her face, not by her sword |

## One example, from the idea to the clip

**What was missing.** For cross moments she had one calm way of standing, with the same face as for sad and tired. Her
cross clips were short answers. No cross stance was made to be held through a story.

**The idea.** She folds her arms, looks away and pouts.

**The feeling.** Mildly annoyed, in a quiet, cute way. A pout, never rage. She is cross for a moment, she does not blame
the user. So there is no pointing, no hands on hips and no tapping foot.

**The picture.** `calm.png`. With the smiling picture the pout would begin and end in a smile.

**The prompt.** [Cross, arms folded](prompts/standing.md#2-cross-arms-folded). The important part is the middle: from
second 3 to 7 she does almost nothing. It is said in the timeline and once more below it.

**The film.** 10 seconds, 240 frames, 768 x 1152. She pouts within the first second, her arms are folded after about two
and a half, she looks away until about second 8, glances back and lets her arms down. The hands are blurred while they
fold and unfold, for a few frames. Face, hair and feet stayed. She was drawn a little too wide.

**From film to clip.** The details are in [CLIPS.md](CLIPS.md).

1. `tools/newclip.py` made her narrower (to about 94 percent), cut her out, brought the colours to those of clip 33 and
   cleaned the rim. It printed the line for `layout.txt`.
2. The tights were completed with opaque dye and then checked for full cover in every frame: see [Her
   tights](CLIPS.md#her-tights).
3. The whole film was kept as clip 37, `Act.Folded`. The part that can be held was looked for inside the still seconds:
   `Swing` in `src/Act.cs` lets it swing between frames 108 and 125. Afterwards the film plays on: she glances at the
   user and lets her arms down.
4. It got its place in `src/Scenes.cs`: the stories `sulk_fold`, `sulk_melt` and `sulk_far`. The gentle natures do not
   use them, because they do not fold their arms at the user.
5. The words came last, for the picture that was there: "Arms folded. Grumpy zone." (`self_fold` in `src/Lines.cs`).

**A film that was cut into pieces.** For clip 36 one film was to give three looks. It gave four: a sigh, a cross frown,
a bored look upwards, and a face near to tears that nobody had asked for. All four fit. They are `Act.Breath`,
`Act.Huff`, `Act.Dull` and `Act.Downcast` in the table `pieces` in `src/Act.cs`. One film of 10 seconds became four
short movements.

## Your own scene

1. Say what is missing, for which feeling, and when she would do it. Look into [the library](prompts/README.md): perhaps
   the prompt is there and only the film is missing.
2. Copy the template. Change the scene, keep the blocks.
3. Read the prompt once more against [ACCEPTABLE-USE.md](../ACCEPTABLE-USE.md).
4. Make the film. Go through the checklist.
5. Continue with [CLIPS.md](CLIPS.md), and add the prompt to the library with its number.
