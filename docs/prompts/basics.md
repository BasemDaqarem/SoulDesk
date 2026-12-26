# Basic movements

The first list of this project, with what she needs most: being carried, curiosity, dance, celebration, and what was
still missing. Four of the films are in use. The rest was never made.

Every prompt stands on its own: copy the whole block. They were written for a generator with a negative field and a
first and a last frame. The scenes are those of the old list, rewritten: joy, falling and dancing are shown by arms,
head and hair, never by the skirt. This wording has not been filmed yet.

## The fixed blocks

Whoever writes a new prompt takes these blocks as they are and changes only the scene. What each is for is in
[PROMPTING.md](../PROMPTING.md#the-parts-of-a-prompt).

```text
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
```

### The negative block

```text
bare legs, skirt lifting, skirt moving, see-through tights, changed outfit, suggestive pose, room, floor, ground,
scenery, gradient background, cast shadow, reflection, green spill on skin, different face, different eye colour,
different hair colour, different hairstyle, anime style, 3D doll style, wind, flying hair, camera movement, zoom,
cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## Pictures from clips

Some scenes do not begin standing. Their first picture has to be made. With the built program and the clips, take a
frame of a clip in use. It comes out on flat green, 768 x 1152, with the tights on:

| Picture | Command | For |
|---|---|---|
| in the air | `.\AzusaTest.exe still 8 40 air.png` (any calm frame from 40 to 152) | scenes 1, 5, 6 |
| at the laptop | `.\AzusaTest.exe still 2 0 laptop.png` (paint over the logo on the lid) | scenes 10, 11 |
| on the ledge | `.\AzusaTest.exe still 15 0 ledge.png` (her legs hang side by side in this frame; later in the clip they are crossed) | scenes 12, 13 |

Without the clips, change [smile.png](../reference/smile.png) with a picture editor: see [Another starting
picture](../PROMPTING.md#another-starting-picture).

### The walking picture

[walk-right.png](../reference/walk-right.png) has two small faults: pale spots of an old backdrop behind her hair, and a
short dark line, a shadow, under the front shoe. Paint both over with the green `#00B140` before you give it to a
generator, or they will be in the film.

## 1. Carried in the air

- **Used for:** she is lifted and carried
- **Status:** used as clip 08 (`Act.Drag`)
- **First and last picture:** a picture of her in the air, see [above](#pictures-from-clips)
- **Length:** 6 seconds
- **Note:** while she is held the clip swings between frames 40 and 152, all of them in the air (`Swing` in
  `src/Act.cs`)

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. 6 second
seamless loop.

She hangs in the air as if held up by the back of her collar: feet off the ground with toes pointing down, legs together
and almost still, arms loose and a little raised to the sides. Cute surprised face with puffed cheeks, then a giggle.

0-2 s: she looks around with wide eyes, her arms moving a little to keep her balance.
2-4 s: she puffs up her cheeks.
4-6 s: she giggles with her shoulders and settles into exactly the pose of the first frame.

She stays at the same height and position. The surprise is in her face and arms only.

Preserve exact facial identity, olive-green eye colour, beige-blonde hair colour, hairstyle and body proportions of the
first frame in every frame. Same slim build, same adult face: do not redraw her, do not make her rounder, warmer or
rosier.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty
margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never
stretched out fully.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green,
no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind; the tips of her hair move a little, her skirt does not. No text, no icons, no effects, no particles.

Perfect seamless loop: the last frame is identical to the first frame.
```

**Negative**

```text
legs spread, legs kicking, falling, rope, hand of another person, walking, turning around, bending over, bare legs,
skirt lifting, skirt moving, see-through tights, changed outfit, suggestive pose, room, floor, ground, scenery, gradient
background, cast shadow, reflection, green spill on skin, different face, different eye colour, different hair colour,
different hairstyle, anime style, 3D doll style, wind, flying hair, camera movement, zoom, cropped head, cropped hands,
cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## 2. Curious

- **Used for:** something new on the computer
- **Status:** used as clip 16 (`Act.Curious`)
- **First and last picture:** [smile.png](../reference/smile.png)
- **Length:** 5 seconds

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
5 second action, not a loop.

She starts in her neutral standing pose. Something in front of her has caught her interest.

0-1.5 s: she raises her eyebrows and brings one finger to her chin.
1.5-3.5 s: she moves her head and shoulders a little toward the viewer, tilts her head and looks closely.
3.5-5 s: she blinks twice, still curious, then straightens up and stands as in the first frame.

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
magnifying glass, table, question mark, walking, turning around, bending over, bare legs, skirt lifting, skirt moving,
see-through tights, changed outfit, suggestive pose, room, floor, ground, scenery, gradient background, cast shadow,
reflection, green spill on skin, different face, different eye colour, different hair colour, different hairstyle, anime
style, 3D doll style, wind, flying hair, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs,
extra fingers, text, symbols, watermark, blur, fast motion
```

## 3. A dance on the spot

- **Used for:** music is playing
- **Status:** used as clip 18 (`Act.Dance`)
- **First and last picture:** [smile.png](../reference/smile.png)
- **Length:** 8 seconds

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. 8 second
seamless loop.

She dances on the spot to an upbeat rhythm, a cute and cheerful little dance with a big happy smile. Her head nods, her
shoulders move left and right and her loosely bent arms swing in a simple repeating two-beat pattern. Her knees give a
little with each beat and her feet stay in place.

Steady repeating rhythm, the same cycle of movements throughout. The dance is in her head, shoulders and arms.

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

Perfect seamless loop: the last frame is identical to the first frame.
```

**Negative**

```text
swaying hips, hands on hips, spin, jump, kick, pointing at body, music notes, walking, turning around, bending over,
bare legs, skirt lifting, skirt moving, see-through tights, changed outfit, suggestive pose, room, floor, ground,
scenery, gradient background, cast shadow, reflection, green spill on skin, different face, different eye colour,
different hair colour, different hairstyle, anime style, 3D doll style, wind, flying hair, camera movement, zoom,
cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## 4. A task is finished

- **Used for:** a finished task
- **Status:** used as clip 04 (`Act.Celebrate`)
- **First and last picture:** [smile.png](../reference/smile.png)
- **Length:** 5 seconds
- **Note:** the old prompt asked for a hop. A hop moves the skirt, so the joy is in her arms and face now. If the
  clapping spoils her hands, leave the second line out.

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
5 second action, not a loop.

She starts standing facing the viewer and at once lights up with a big delighted smile. Movement starts in the first
frame, there is no pause at the beginning.

0-1.5 s: she throws up both fists beside her face in a cute "yay!" cheer, elbows bent, both feet on the ground.
1.5-3 s: she claps her hands quickly three times in front of her.
3-4 s: she gives a proud little nod and a thumbs up toward the viewer with one hand.
4-5 s: she lowers her arms back to her sides and stands as in the first frame.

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
jump, hop, confetti, sparkles, hands merging, walking, turning around, bending over, bare legs, skirt lifting, skirt
moving, see-through tights, changed outfit, suggestive pose, room, floor, ground, scenery, gradient background, cast
shadow, reflection, green spill on skin, different face, different eye colour, different hair colour, different
hairstyle, anime style, 3D doll style, wind, flying hair, camera movement, zoom, cropped head, cropped hands, cropped
feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## 5. Falling

- **Meant for:** she is let go in the air
- **Status:** not made yet
- **First and last picture:** a picture of her in the air, see [above](#pictures-from-clips)
- **Length:** 5 seconds
- **Note:** check every frame. If the skirt moves up in one of them, the film is refused.

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. 5 second
seamless loop.

She is falling straight down through the air and stays in the centre of the picture. The fall is shown by her arms, her
face and the tips of her hair, by nothing else: her arms are raised a little above her shoulders and wave for balance,
the tips of her hair float up softly, her eyes are wide with surprise.

Her legs stay together with the toes pointing down. Her skirt hangs straight down as if it were made of heavy cloth,
exactly as when she stands.

Preserve exact facial identity, olive-green eye colour, beige-blonde hair colour, hairstyle and body proportions of the
first frame in every frame. Same slim build, same adult face: do not redraw her, do not make her rounder, warmer or
rosier.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty
margin on all sides. Hands stay inside the frame at all times.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green,
no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind on her clothes. No text, no speed lines, no effects, no particles.

Perfect seamless loop: the last frame is identical to the first frame.
```

**Negative**

```text
skirt blown upward, legs spread, somersault, parachute, speed lines, walking, turning around, bending over, bare legs,
skirt lifting, skirt moving, see-through tights, changed outfit, suggestive pose, room, floor, ground, scenery, gradient
background, cast shadow, reflection, green spill on skin, different face, different eye colour, different hair colour,
different hairstyle, anime style, 3D doll style, wind, flying hair, camera movement, zoom, cropped head, cropped hands,
cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## 6. Landing

- **Meant for:** after the fall
- **Status:** not made yet
- **First picture:** the same picture as for scene 5
- **Last picture:** [smile.png](../reference/smile.png)
- **Length:** 5 seconds

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
5 second action, not a loop.

She starts in the air, arms raised a little above her shoulders, and comes down softly.

0-1 s: both feet touch the ground together, toes first. Her knees stay together and bend only a little, her arms go out
to the sides for balance.
1-2.5 s: she straightens up, her hair settles.
2.5-5 s: she blinks, breathes out with relief, smiles and stands with her arms at her sides, completely still.

Preserve exact facial identity, olive-green eye colour, beige-blonde hair colour, hairstyle and body proportions of the
first frame in every frame. Same slim build, same adult face: do not redraw her, do not make her rounder, warmer or
rosier.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty
margin on all sides. Hands stay inside the frame at all times. After the landing her feet stay in the same place.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green,
no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind on her clothes. No text, no dust, no effects, no particles.

The final frame shows exactly her usual standing pose: feet together, arms at her sides, soft smile.
```

**Negative**

```text
crouching, kneeling, hand on the ground, sitting, skirt blown upward, legs spread, dust, walking, turning around,
bending over, bare legs, skirt lifting, skirt moving, see-through tights, changed outfit, suggestive pose, room, floor,
ground, scenery, gradient background, cast shadow, reflection, green spill on skin, different face, different eye
colour, different hair colour, different hairstyle, anime style, 3D doll style, wind, flying hair, camera movement,
zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## 7. Following the mouse with her eyes

- **Meant for:** the mouse moves around her
- **Status:** not made yet
- **First and last picture:** [calm.png](../reference/calm.png)
- **Length:** 5 seconds
- **Note:** four films. Replace `[DIRECTION]` by "to her left", "to her right", "up" or "down with her chin a little
  lower".

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
5 second action, not a loop.

She starts in her neutral standing pose and looks at something beside her.

0-1 s: only her head and eyes turn to look [DIRECTION].
1-3.5 s: she holds that look, almost completely still, one blink.
3.5-5 s: her head and eyes return slowly to the viewer and she stands as in the first frame.

Her body and her feet do not move, her arms stay at her sides.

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

The final frame matches the first frame: standing pose, arms at her sides, calm neutral face, lips closed, no smile.
```

**Negative**

```text
smile, waving, pointing, turning body, walking, turning around, bending over, bare legs, skirt lifting, skirt moving,
see-through tights, changed outfit, suggestive pose, room, floor, ground, scenery, gradient background, cast shadow,
reflection, green spill on skin, different face, different eye colour, different hair colour, different hairstyle, anime
style, 3D doll style, wind, flying hair, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs,
extra fingers, text, symbols, watermark, blur, fast motion
```

## 8. Dizzy

- **Meant for:** after she was shaken
- **Status:** not made yet
- **First and last picture:** [smile.png](../reference/smile.png)
- **Length:** 6 seconds

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
6 second action, not a loop.

She starts in her neutral standing pose. Everything is turning in her head. Funny, not ill.

0-2 s: her eyes roll slowly, her eyelids are half closed, her head moves in a small circle.
2-3.5 s: she puts one hand on her forehead and holds the other arm out a little for balance. Both feet stay flat on the
ground.
3.5-4.5 s: she shakes her head briefly and blinks.
4.5-6 s: she breathes out, lowers her arms and stands as in the first frame, a little proud of herself.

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
falling, kneeling, stars, spirals, walking, turning around, bending over, bare legs, skirt lifting, skirt moving,
see-through tights, changed outfit, suggestive pose, room, floor, ground, scenery, gradient background, cast shadow,
reflection, green spill on skin, different face, different eye colour, different hair colour, different hairstyle, anime
style, 3D doll style, wind, flying hair, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs,
extra fingers, text, symbols, watermark, blur, fast motion
```

## 9. She waits for your answer

- **Meant for:** Claude Code or Codex waits for the user
- **Status:** not made yet
- **First and last picture:** [smile.png](../reference/smile.png)
- **Length:** 5 seconds
- **Note:** for the other side, mirror the film

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
5 second action, not a loop.

She starts in her neutral standing pose. There is a question for the viewer.

0-2 s: she looks at the viewer and taps the air in front of her twice with her index finger, as if knocking on glass.
2-4 s: she points to her right side with an open hand and looks there, then back at the viewer with an expectant smile.
4-5 s: she lowers her hand and stands as in the first frame.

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
glass, screen, button, question mark, impatient face, walking, turning around, bending over, bare legs, skirt lifting,
skirt moving, see-through tights, changed outfit, suggestive pose, room, floor, ground, scenery, gradient background,
cast shadow, reflection, green spill on skin, different face, different eye colour, different hair colour, different
hairstyle, anime style, 3D doll style, wind, flying hair, camera movement, zoom, cropped head, cropped hands, cropped
feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## 10. At the laptop

- **Meant for:** she works beside the user
- **Status:** clip 02 (`Act.Work`) is an older, longer film of this. This prompt is only for a new one
- **First and last picture:** a picture of her at the laptop, see [above](#pictures-from-clips)
- **Length:** 10 seconds

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. 10 second
seamless loop.

She sits on a small wooden stool, a silver laptop on her lap, typing steadily and glancing at the screen. Only her
hands, her eyes and her head move a little. She is concentrated and content.

The stool and the laptop never move and never change shape. The screen gives no light.

Preserve exact facial identity, olive-green eye colour, beige-blonde hair colour, hairstyle and body proportions of the
first frame in every frame. Same slim build, same adult face: do not redraw her, do not make her rounder, warmer or
rosier.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time: it lies flat over her lap and does not slide up. Her knees stay together.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty
margin on all sides. Hands stay inside the frame at all times. Both feet stay on the same spot.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no objects except the stool and the laptop. No shadow
and no reflection on the green, no green light on her skin, hair, clothes, the stool or the laptop. Lighting soft, even
and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

Perfect seamless loop: the last frame is identical to the first frame.
```

**Negative**

```text
logo, glowing screen, table, legs moving, crossed legs, bare legs, skirt lifting, skirt moving, see-through tights,
changed outfit, suggestive pose, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill
on skin, different face, different eye colour, different hair colour, different hairstyle, anime style, 3D doll style,
wind, flying hair, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text,
symbols, watermark, blur, fast motion
```

## 11. She sits down to work

- **Meant for:** before scene 10
- **Status:** not made yet
- **First picture:** [smile.png](../reference/smile.png)
- **Last picture:** the first picture of scene 10
- **Length:** 5 seconds
- **Note:** the stool has to be in the first picture as well. For the way back swap the two pictures, or play this film
  backwards.

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
5 second action, not a loop.

She starts in her neutral standing pose. A small wooden stool stands right behind her, a silver laptop lies on it.

0-1.5 s: she takes the laptop from the stool.
1.5-3.5 s: she sits down slowly on the stool with her knees together, her free hand holding the skirt flat over her lap.
3.5-5 s: she puts the laptop on her lap, opens it and lays her hands on the keys, exactly as in the last picture.

Preserve exact facial identity, olive-green eye colour, beige-blonde hair colour, hairstyle and body proportions of the
first frame in every frame. Same slim build, same adult face: do not redraw her, do not make her rounder, warmer or
rosier.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time: it lies flat over her lap and does not slide up. Her knees stay together.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty
margin on all sides. Hands stay inside the frame at all times. Her feet stay in the same place.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no objects except the stool and the laptop. No shadow
and no reflection on the green, no green light on her skin, hair, clothes, the stool or the laptop. Lighting soft, even
and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame is identical to the last picture.
```

**Negative**

```text
logo, glowing screen, table, legs spread, legs lifted, bare legs, skirt lifting, skirt moving, see-through tights,
changed outfit, suggestive pose, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill
on skin, different face, different eye colour, different hair colour, different hairstyle, anime style, 3D doll style,
wind, flying hair, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text,
symbols, watermark, blur, fast motion
```

## 12. Sitting on a ledge

- **Meant for:** sitting on the edge of a window or of the task bar
- **Status:** clip 15 (`Act.Sit`) is an older film of this. Its hem slides up when she lifts a leg, so a better one is
  wanted
- **First and last picture:** a picture of her on the ledge, see [above](#pictures-from-clips)
- **Length:** 6 seconds

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. 6 second
seamless loop.

She sits on the edge of a thin flat lilac ledge, both hands resting on it beside her, her legs hanging down side by side
with the knees together. She looks around with a soft smile and breathes calmly. Only her head moves, and her feet sway
a very little from the ankles.

Her legs rest on the ledge down to the knees and do not move there. The ledge never moves and never changes shape.

Preserve exact facial identity, olive-green eye colour, beige-blonde hair colour, hairstyle and body proportions of the
first frame in every frame. Same slim build, same adult face: do not redraw her, do not make her rounder, warmer or
rosier.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time: it lies flat over her lap and does not slide up. Her knees stay together.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty
margin on all sides. Hands stay on the ledge.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no objects except the ledge. No shadow and no
reflection on the green, no green light on her skin, hair, clothes or the ledge. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

Perfect seamless loop: the last frame is identical to the first frame.
```

**Negative**

```text
crossed legs, legs swinging high, leg lifted, legs spread, bare legs, skirt lifting, skirt moving, see-through tights,
changed outfit, suggestive pose, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill
on skin, different face, different eye colour, different hair colour, different hairstyle, anime style, 3D doll style,
wind, flying hair, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text,
symbols, watermark, blur, fast motion
```

## 13. She sits down on the ledge

- **Meant for:** before scene 12
- **Status:** not made yet
- **First picture:** [smile.png](../reference/smile.png)
- **Last picture:** the first picture of scene 12
- **Length:** 5 seconds
- **Note:** the ledge has to be in the first picture as well. For getting up swap the two pictures, or play this film
  backwards.

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
5 second action, not a loop.

She starts in her neutral standing pose. A thin flat lilac ledge is right behind her at the height of a chair.

0-1 s: she looks back at the ledge and puts both hands on it.
1-3 s: she sits down slowly with her knees together. Her skirt stays flat.
3-5 s: she looks up, smiles and sits exactly as in the last picture.

Preserve exact facial identity, olive-green eye colour, beige-blonde hair colour, hairstyle and body proportions of the
first frame in every frame. Same slim build, same adult face: do not redraw her, do not make her rounder, warmer or
rosier.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time: it lies flat over her lap and does not slide up. Her knees stay together.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty
margin on all sides. Hands stay inside the frame at all times.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no objects except the ledge. No shadow and no
reflection on the green, no green light on her skin, hair, clothes or the ledge. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame is identical to the last picture.
```

**Negative**

```text
jump, hop, legs lifted, legs spread, bare legs, skirt lifting, skirt moving, see-through tights, changed outfit,
suggestive pose, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin,
different face, different eye colour, different hair colour, different hairstyle, anime style, 3D doll style, wind,
flying hair, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text,
symbols, watermark, blur, fast motion
```

## 14. A quick walk

- **Meant for:** she is pulled along quickly
- **Status:** not made yet. Clips 12 and 19 are her walk to the right and to the left
- **First and last picture:** [walk-right.png](../reference/walk-right.png)
- **Length:** 5 seconds
- **Note:** short steps, because a run throws the skirt about. For the other direction mirror the film. Clean the
  picture first, see [above](#the-walking-picture).

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. 5 second
seamless loop.

Side view. She walks in place facing right, a little faster than her usual walk: an even stride with short steps, her
arms swinging lightly, the tips of her hair moving with each step. She stays in the centre of the picture. One stride is
repeated without a change.

Preserve exact facial identity, beige-blonde hair colour, hairstyle and body proportions of the first frame in every
frame. Same slim build: do not redraw her.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty
margin on all sides. Hands stay inside the frame at all times.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green,
no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

Perfect seamless loop: the last frame is identical to the first frame.
```

**Negative**

```text
running, wide steps, knees lifted high, turning to the viewer, bare legs, skirt lifting, skirt moving, see-through
tights, changed outfit, suggestive pose, room, floor, ground, scenery, gradient background, cast shadow, reflection,
green spill on skin, different face, different eye colour, different hair colour, different hairstyle, anime style, 3D
doll style, wind, flying hair, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra
fingers, text, symbols, watermark, blur, fast motion
```

## 15. She turns round

- **Meant for:** she is led to the other side
- **Status:** not made yet
- **First picture:** [walk-right.png](../reference/walk-right.png)
- **Last picture:** walk-right.png, mirrored
- **Length:** 5 seconds
- **Note:** clean the picture first, see [above](#the-walking-picture)

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
5 second action, not a loop.

Side view. She walks to the right with short steps, then turns round.

0-1.5 s: two calm steps on the spot, facing right.
1.5-3.5 s: she slows down and turns on the spot, slowly, first her head, then her shoulders, then her feet in small
steps, until she faces left. Her skirt turns with her and does not swing out.
3.5-5 s: two calm steps on the spot, facing left.

Preserve exact facial identity, beige-blonde hair colour, hairstyle and body proportions of the first frame in every
frame. Same slim build: do not redraw her.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty
margin on all sides. Hands stay inside the frame at all times.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green,
no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

In the final frame she walks facing left, the mirror image of the first frame.
```

**Negative**

```text
pirouette, spin, skirt swinging out, leaving the frame, bare legs, skirt lifting, skirt moving, see-through tights,
changed outfit, suggestive pose, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill
on skin, different face, different eye colour, different hair colour, different hairstyle, anime style, 3D doll style,
wind, flying hair, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text,
symbols, watermark, blur, fast motion
```

## 16. Birthday cake

- **Meant for:** the birthday of the user
- **Status:** not made yet
- **First and last picture:** [smile.png](../reference/smile.png)
- **Length:** 8 seconds

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
8 second action, not a loop.

She starts in her neutral standing pose.

0-2 s: she brings a small round cake with one lit candle out from behind her back and holds it with both hands in front
of her.
2-4 s: she holds it out toward the viewer and smiles warmly.
4-6 s: she nods as if singing along, lips closed.
6-8 s: she puts the cake away behind her back where it disappears and stands as in the first frame.

The cake is the only prop: small, white and pink, one candle with a small still flame, no text, same size and shape in
every frame.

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

The final frame matches the first frame: standing pose, arms at her sides, soft smile, no cake visible.
```

**Negative**

```text
kissing, text on cake, many candles, confetti, balloons, smoke, walking, turning around, bending over, bare legs, skirt
lifting, skirt moving, see-through tights, changed outfit, suggestive pose, room, floor, ground, scenery, gradient
background, cast shadow, reflection, green spill on skin, different face, different eye colour, different hair colour,
different hairstyle, anime style, 3D doll style, wind, flying hair, camera movement, zoom, cropped head, cropped hands,
cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## 17. Ramadan lantern

- **Meant for:** Ramadan
- **Status:** not made yet
- **First and last picture:** [smile.png](../reference/smile.png)
- **Length:** 8 seconds

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
8 second action, not a loop.

She starts in her neutral standing pose.

0-2 s: she brings a small golden lantern out from behind her back and raises it to the height of her shoulder.
2-5 s: she looks at it warmly, her head tilted, then smiles at the viewer.
5-6 s: a small friendly nod.
6-8 s: she lowers the lantern behind her back where it disappears and stands as in the first frame.

The lantern is the only prop: golden, with a small warm light inside that does not shine on her or on the green, same
size and shape in every frame.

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

The final frame matches the first frame: standing pose, arms at her sides, soft smile, no lantern visible.
```

**Negative**

```text
light on her face, glow on background, moon, stars, writing, walking, turning around, bending over, bare legs, skirt
lifting, skirt moving, see-through tights, changed outfit, suggestive pose, room, floor, ground, scenery, gradient
background, cast shadow, reflection, green spill on skin, different face, different eye colour, different hair colour,
different hairstyle, anime style, 3D doll style, wind, flying hair, camera movement, zoom, cropped head, cropped hands,
cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## 18. A gift for a holiday

- **Meant for:** Eid and other holidays
- **Status:** not made yet
- **First and last picture:** [smile.png](../reference/smile.png)
- **Length:** 7 seconds

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
7 second action, not a loop.

She starts in her neutral standing pose.

0-2 s: she brings a small wrapped gift box out from behind her back with both hands.
2-4 s: she holds it out toward the viewer with a warm smile.
4-5.5 s: a small nod of her head.
5.5-7 s: she puts the box away behind her back where it disappears and stands as in the first frame.

The box is the only prop: small, lilac paper, white ribbon, no text, same size and shape in every frame.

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
deep bow, opened box, second box, text on box, confetti, walking, turning around, bending over, bare legs, skirt
lifting, skirt moving, see-through tights, changed outfit, suggestive pose, room, floor, ground, scenery, gradient
background, cast shadow, reflection, green spill on skin, different face, different eye colour, different hair colour,
different hairstyle, anime style, 3D doll style, wind, flying hair, camera movement, zoom, cropped head, cropped hands,
cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## 19. Peeping round the edge

- **Meant for:** she hides at the edge of the screen
- **Status:** not made yet
- **First and last picture:** the flat green without her (one empty picture)
- **Length:** 5 seconds
- **Note:** the first picture does not show her, so the generator needs a second, separate reference picture of her:
  [smile.png](../reference/smile.png). A generator without that cannot make this scene.

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
5 second action, not a loop.

The picture is empty at first. She is behind the right edge of the frame.

0-1.5 s: her head and one hand appear from the right edge, she peeps in sideways, curious.
1.5-3.5 s: she looks around, sees the viewer and smiles.
3.5-5 s: she slides back out to the right until the picture is empty again.

Only her head, her shoulder and one hand in its pink sleeve are ever seen.

Preserve exact facial identity, olive-green eye colour, beige-blonde hair colour, hairstyle and body proportions of the
reference picture in every frame. Same slim build, same adult face: do not redraw her, do not make her rounder, warmer
or rosier.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time.

Locked-off static camera, no zoom, no pan, no cuts. She has the same size as in the reference picture.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green,
no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame is the empty green picture.
```

**Negative**

```text
whole body, second person, wall, door, bare legs, skirt lifting, skirt moving, see-through tights, changed outfit,
suggestive pose, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin,
different face, different eye colour, different hair colour, different hairstyle, anime style, 3D doll style, wind,
flying hair, camera movement, zoom, cropped head, extra limbs, extra fingers, text, symbols, watermark, blur, fast
motion
```
