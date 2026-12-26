# Reactions to what happens

Six scenes for a generator that takes a first and a last picture and has a negative field. They show one event each and end in the
standing pose. None of them has been filmed in this form.

Settings: the same picture as first and as last frame, 24 frames a second. **Prompt** goes into the description,
**Negative** into the negative field. Without such a field, add the negative line to the prompt after the word `NOT:`.

## The sword picture

Scene 1 starts from a picture that is not in the repository. Make it first:

1. From the clip in use, if you have the built program and the clips: `.\AzusaTest.exe still 31 0 sword.png` writes the
   first frame of clip 31 on the flat green, at 768 x 1152. She stands with the sword in her right hand, and her tights
   are on.
2. Or change [smile.png](../reference/smile.png) with a picture editor that takes a description: see [Another starting
   picture](../PROMPTING.md#another-starting-picture).
3. Look at it in full size: the whole blade is inside the picture, her face is hers, her legs are covered.

## 1. Sword practice

- **Meant for:** a match in League of Legends
- **Status:** not made yet in this form. Clip 31 (`Act.Fight`) is an older film of 10 seconds
- **First and last picture:** the sword picture, see above
- **Length:** 20 seconds
- **Note:** no spin, no lunge, no jump. In the older film the skirt lifts at such places (listed above `pieces` in
  `src/Act.cs`), so this prompt asks for arms and sword only.

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
20 second action, not a loop.

She starts standing, facing the viewer, holding her sword in her right hand beside her, exactly as in the first frame.
She shows a calm, confident sword exercise like a trained fencer: elegant, precise, controlled. The sword and her arms
do the work; her body stays upright and her legs stay quiet.

0-3 s: she brings the sword in front of her into a ready stance, both hands on the hilt, blade upright, with a focused
smile.
3-6 s: a clean, slow diagonal cut from high right to low left with her arms, both feet on the ground, then back to
guard.
6-9 s: a horizontal cut from one side to the other at the height of her chest, then back to guard.
9-12 s: a short thrust of the sword to the front with one small step of the front foot, held for a beat, then the foot goes back.
12-15 s: she raises the sword above her head with one hand, triumphant, and holds it still.
15-17 s: she lowers the sword back to exactly the same ready stance as at second 3.
17-20 s: she brings the sword back beside her and returns to exactly the pose of the first frame with a proud little
smile.

The sword is the only prop and is exactly the sword of the first frame: a slender straight lilac blade with an ornate
gold and purple hilt, same length, shape and colour in every frame, never bending, never duplicated, always in her hand.
Crisp motion with natural weight, no motion trails.

Preserve exact facial identity, olive-green eye colour, beige-blonde hair colour, hairstyle and body proportions of the
first frame in every frame. Same slim build, same adult face: do not redraw her, do not make her rounder, warmer or
rosier.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty
margin on all sides. Her whole body, both hands and the entire sword stay inside the frame at all times. She stays in
the centre of the frame.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no other objects. No shadow and no reflection on the
green, no green light on her skin, hair, clothes or sword. Lighting soft, even and constant.

No wind, no glow, no sparks, no slash effects, no text, no particles.

The final frame matches the first frame: standing, the sword in her right hand beside her.
```

**Negative**

```text
spin, twirl, jump, deep lunge, wide stance, glowing sword, energy slash, sparks, light trails, speed lines, magic
effects, two swords, bent blade, sword changing shape, sword cut off by frame edge, enemy, blood, walking, turning
around, bending over, bare legs, skirt lifting, skirt moving, see-through tights, changed outfit, suggestive pose, room,
floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, different face, different eye
colour, different hair colour, different hairstyle, anime style, 3D doll style, wind, flying hair, camera movement,
zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## 2. A lost match

- **Meant for:** a lost match in League of Legends
- **Status:** not made yet
- **First and last picture:** [smile.png](../reference/smile.png)
- **Length:** 10 seconds

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
10 second action, not a loop.

She starts in her neutral standing pose. She has just seen the player lose a match and reacts with cute, gentle
disappointment, then cheers them up.

0-2 s: her smile drops, her shoulders slump and she lowers her head with a small sad pout.
2-4 s: she covers her face with both hands for a moment, then peeks out between her fingers.
4-6 s: she lowers her hands, shakes her head slowly and lets out a little sigh.
6-8 s: she looks up at the viewer and raises both loose fists in front of her in an encouraging "next time!" gesture,
with a brave, determined smile.
8-10 s: she relaxes, gives a warm reassuring smile and stands as in the first frame, arms at her sides, feet together.

Movements are clear but unhurried, never fast or blurred. No tears.

Preserve exact facial identity, olive-green eye colour, beige-blonde hair colour, hairstyle and body proportions of the
first frame in every frame. Same slim build, same adult face: do not redraw her, do not make her rounder, warmer or
rosier.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty
margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never
stretched out fully. Her feet stay in the same place.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green,
no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: standing pose, arms at her sides, soft smile.
```

**Negative**

```text
crying, tears, anger, walking, turning around, bending over, bare legs, skirt lifting, skirt moving, see-through tights,
changed outfit, suggestive pose, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill
on skin, different face, different eye colour, different hair colour, different hairstyle, anime style, 3D doll style,
wind, flying hair, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text,
symbols, watermark, blur, fast motion
```

## 3. Time for a break

- **Meant for:** the reminder to take a break
- **Status:** not made yet
- **First and last picture:** [smile.png](../reference/smile.png)
- **Length:** 10 seconds

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
10 second action, not a loop.

She starts in her neutral standing pose. She shows the viewer that it is time to take a break.

0-2 s: she interlaces her fingers and raises both arms up above her head in a slow stretch, heels on the ground, eyes
closed, with a happy breath.
2-4 s: still stretched, she leans her head and arms a little to one side, then to the other.
4-6 s: she lowers her arms, rolls her shoulders back once and tilts her head left and right to loosen her neck.
6-8 s: she opens her eyes, looks at the viewer and beckons with one hand, then points up as if saying "your turn, stand
up", with a bright encouraging smile.
8-10 s: she gives a small satisfied nod and stands as in the first frame, arms at her sides, feet together.

Her raised hands stay fully inside the frame, well below the top edge. Movements are slow and smooth, never fast or
blurred. Her cardigan stays in place and her clothes do not ride up.

Preserve exact facial identity, olive-green eye colour, beige-blonde hair colour, hairstyle and body proportions of the
first frame in every frame. Same slim build, same adult face: do not redraw her, do not make her rounder, warmer or
rosier.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty
margin on all sides. Her raised hands stay inside the frame at all times. Her feet stay in the same place.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green,
no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: standing pose, arms at her sides, soft smile.
```

**Negative**

```text
bare midriff, clothing riding up, standing on tiptoe, yoga mat, walking, turning around, bending over, bare legs, skirt
lifting, skirt moving, see-through tights, changed outfit, suggestive pose, room, floor, ground, scenery, gradient
background, cast shadow, reflection, green spill on skin, different face, different eye colour, different hair colour,
different hairstyle, anime style, 3D doll style, wind, flying hair, camera movement, zoom, cropped head, cropped hands,
cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## 4. A little parcel

- **Meant for:** a finished download
- **Status:** not made yet
- **First and last picture:** [smile.png](../reference/smile.png)
- **Length:** 10 seconds

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
10 second action, not a loop.

She starts in her neutral standing pose. Something she was waiting for has just arrived.

0-2 s: she looks up, surprised and curious, and holds both hands out in front of her, palms up.
2-4 s: a small pink gift box with a white ribbon drops gently from above into her hands; she catches it with a delighted
face.
4-6 s: she hugs the box with both arms, shoulders up with joy, both feet on the ground.
6-8 s: she holds the box out toward the viewer with both hands, proudly showing it, with a big happy smile.
8-10 s: she puts the box away behind her back where it disappears and stands as in the first frame, still smiling.

The gift box is the only prop: small, plain pink, white ribbon, same size and shape in every frame, with no text or logo
on it. Movements are clear but unhurried, never fast or blurred.

Preserve exact facial identity, olive-green eye colour, beige-blonde hair colour, hairstyle and body proportions of the
first frame in every frame. Same slim build, same adult face: do not redraw her, do not make her rounder, warmer or
rosier.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty
margin on all sides. Hands and prop stay inside the frame at all times, never higher than the top of her head, arms
never stretched out fully. Her feet stay in the same place.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no other objects. No shadow and no reflection on the
green, no green light on her skin, hair, clothes or the prop. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: standing pose, arms at her sides, soft smile, no box visible.
```

**Negative**

```text
jumping, bouncing, sparkles, confetti, glow, text on box, logo, second box, opened box, walking, turning around, bending
over, bare legs, skirt lifting, skirt moving, see-through tights, changed outfit, suggestive pose, room, floor, ground,
scenery, gradient background, cast shadow, reflection, green spill on skin, different face, different eye colour,
different hair colour, different hairstyle, anime style, 3D doll style, wind, flying hair, camera movement, zoom,
cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## 5. Headphones

- **Meant for:** headphones are connected
- **Status:** not made yet
- **First and last picture:** [smile.png](../reference/smile.png)
- **Length:** 10 seconds

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
10 second action, not a loop.

She starts in her neutral standing pose. She puts on headphones and enjoys the music for a moment.

0-2 s: she brings out a pair of pink over-ear headphones from behind her back and looks at them happily.
2-4 s: she places them over her ears with both hands, adjusting them on her hair.
4-7 s: eyes closed, she nods her head and moves her shoulders gently to a beat only she can hear, one hand on an ear
cup, smiling.
7-8 s: she opens her eyes and gives the viewer a cheerful thumbs up.
8-10 s: she takes the headphones off, puts them away behind her back where they disappear, and stands as in the first
frame.

The headphones are the only prop: plain pink over-ear headphones with no cable, same shape in every frame. Her hair
stays the same length and style under them. Movements are clear but unhurried, never fast or blurred.

Preserve exact facial identity, olive-green eye colour, beige-blonde hair colour, hairstyle and body proportions of the
first frame in every frame. Same slim build, same adult face: do not redraw her, do not make her rounder, warmer or
rosier.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty
margin on all sides. Hands and prop stay inside the frame at all times, never higher than the top of her head, arms
never stretched out fully. Her feet stay in the same place.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no other objects. No shadow and no reflection on the
green, no green light on her skin, hair, clothes or the prop. Lighting soft, even and constant.

No wind. No music notes, no text, no icons, no effects, no particles.

The final frame matches the first frame: standing pose, arms at her sides, soft smile, no headphones visible.
```

**Negative**

```text
dancing hips, music notes, sound waves, cable, earbuds, glowing headphones, cat ears, walking, turning around, bending
over, bare legs, skirt lifting, skirt moving, see-through tights, changed outfit, suggestive pose, room, floor, ground,
scenery, gradient background, cast shadow, reflection, green spill on skin, different face, different eye colour,
different hair colour, different hairstyle, anime style, 3D doll style, wind, flying hair, camera movement, zoom,
cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## 6. It is late

- **Meant for:** late at night
- **Status:** not made yet
- **First and last picture:** [smile.png](../reference/smile.png)
- **Length:** 10 seconds
- **Note:** she reminds, she does not scold: no wagging finger

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
10 second action, not a loop.

She starts in her neutral standing pose. It is very late and she is sleepy, and she gently tells the viewer to go to
sleep.

0-2 s: her eyelids grow heavy and she gives a big cute yawn, covering her mouth with one hand.
2-4 s: she rubs one eye with the back of her hand.
4-6 s: she puts her palms together and rests her cheek on them, head tilted, eyes closed, miming sleep.
6-8 s: she opens her eyes, looks at the viewer and points up at an imaginary clock as if saying "it is late", with a
soft caring smile.
8-10 s: she gives a small sleepy wave and stands as in the first frame, arms at her sides, feet together.

Movements are slow and soft, never fast or blurred. The picture does NOT get darker: lighting stays exactly the same.

Preserve exact facial identity, olive-green eye colour, beige-blonde hair colour, hairstyle and body proportions of the
first frame in every frame. Same slim build, same adult face: do not redraw her, do not make her rounder, warmer or
rosier.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty
margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never
stretched out fully. Her feet stay in the same place.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green,
no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: standing pose, arms at her sides, soft smile.
```

**Negative**

```text
darkness, night sky, moon, stars, clock, floating Z, pillow, pyjamas, walking, turning around, bending over, bare legs,
skirt lifting, skirt moving, see-through tights, changed outfit, suggestive pose, room, floor, ground, scenery, gradient
background, cast shadow, reflection, green spill on skin, different face, different eye colour, different hair colour,
different hairstyle, anime style, 3D doll style, wind, flying hair, camera movement, zoom, cropped head, cropped hands,
cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```
