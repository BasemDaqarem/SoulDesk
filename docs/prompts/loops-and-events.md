# Loops and events

Three long loops and two events, for a generator that takes a first and a last picture and has a negative field.

Settings: 24 frames a second, 20 seconds for the loops, 10 for the events. The same picture as first and as last frame,
so a loop closes. **Prompt** goes into the description, **Negative** into the negative field. Without such a field, add
the negative line to the prompt after the word `NOT:`.

The scenes of clips 01 and 23 are those of the films in use, with a few movements changed. This wording has not been
filmed yet.

## The pictures that have to be made first

The armchair and the bean bag are not in the repository as pictures. With the built program and the clips, take them
from the clips in use:

```powershell
.\AzusaTest.exe still 23 36 armchair.png
.\AzusaTest.exe still 10 0 sleeping.png
```

Each is a full picture of 768 x 1152 on the flat green. In the armchair she wears her tights and holds the popcorn;
asleep she wears long pink pyjamas and white slippers and hugs a pillow on a lavender bean bag. Without the clips,
change [calm.png](../reference/calm.png) with a picture editor: see [Another starting
picture](../PROMPTING.md#another-starting-picture). Look at the result in full size before you use it.

If the generator insists on another format, let it pad the picture ("fit"), never crop it.

## 1. Standing, 20 seconds

- **Used for:** the way she stands most of the time
- **Status:** used as clip 01 (`Act.Idle`)
- **First and last picture:** [smile.png](../reference/smile.png)
- **Length:** 20 seconds
- **Note:** after the cut 451 frames were left, about 19 seconds. In the film the puff came with a wind that lifts the
  skirt. That is an ordinary movement and allowed over opaque tights. The air line now names the puff, because a
  still skirt is easier to cut.

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. 20 second
seamless loop.

She stands relaxed facing the viewer, arms at her sides, feet together, with a soft smile. Calm, small, natural
movements with pauses between them:

0-3 s: she breathes gently, blinks, and looks at the viewer.
3-6 s: she closes her eyes, takes a slow breath in and softly puffs the air out through pursed lips, cheeks rounding for
a moment, shoulders dropping.
6-9 s: she opens her eyes and tucks a strand of hair behind her ear, then lowers her hand to her side.
9-12 s: she glances to one side with curiosity, then back to the viewer with a small friendly smile.
12-15 s: she folds her hands loosely in front of her for a moment, then her arms return to her sides.
15-18 s: she closes her eyes for a second small puff of breath and a tiny contented nod.
18-20 s: she opens her eyes and settles into exactly the pose of the first frame.

Movements are small and unhurried, never fast or blurred.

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

No wind, not even when she puffs: hair moves only with her own head motion. No text, no effects, no particles, no
visible breath or steam.

Perfect seamless loop: the last frame is identical to the first frame.
```

**Negative**

```text
visible breath, steam, walking, turning around, bending over, bare legs, skirt lifting, skirt moving, see-through
tights, changed outfit, suggestive pose, room, floor, ground, scenery, gradient background, cast shadow, reflection,
green spill on skin, different face, different eye colour, different hair colour, different hairstyle, anime style, 3D
doll style, wind, flying hair, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra
fingers, text, symbols, watermark, blur, fast motion
```

## 2. Watching a film with popcorn

- **Used for:** a video is running
- **Status:** used in clip 23 (`Act.Watch`), joined with an older film to one loop of 32 seconds
- **First and last picture:** the armchair picture, see above
- **Length:** 20 seconds

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. 20 second
seamless loop.

She is completely immersed in watching an invisible film while sitting comfortably in her pink armchair, the striped
popcorn bucket resting on her lap. Her eyes stay on the unseen screen, slightly to the side of the viewer.

Small, cute, spontaneous reactions with natural pauses:

0-3 s: calm watching, she picks one piece of popcorn and eats it without looking away, chewing slowly.
3-6 s: her eyebrows rise and her eyes widen in surprise, she freezes with a piece of popcorn halfway to her mouth.
6-9 s: she giggles, shoulders shaking, and covers her mouth with her free hand.
9-12 s: a tense moment: she hugs the popcorn bucket closer, holds her breath and peeks at the screen with her head
slightly lowered.
12-15 s: relief, she lets out a small breath and smiles wide, shoulders dropping. Her feet stay where they are.
15-18 s: she puts one piece of popcorn into her mouth, chews with puffed cheeks and nods along, pleased.
18-20 s: she relaxes back into the chair with a satisfied smile and settles into exactly the pose of the first frame.

Throughout: natural blinking, breathing, realistic chewing. Small unhurried movements, never fast or blurred. She stays
seated and never looks at the viewer. The popcorn bucket keeps its size, shape and stripes and is always on her lap. The
armchair never moves and never changes shape.

Preserve exact facial identity, olive-green eye colour, beige-blonde hair colour, hairstyle and body proportions of the
first frame in every frame. Same slim build, same adult face: do not redraw her, do not make her rounder, warmer or
rosier.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time: it lies flat over her lap and does not slide up. Her knees stay together.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Her whole figure and the whole armchair
stay inside the frame, with empty margin on all sides. Hands stay inside the frame at all times. Both feet stay on the
same spot.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no visible screen, no other objects. No shadow and no
reflection on the green, no green light on her skin, hair, clothes or the chair. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No flickering light of a film on her face. No text, no effects, no
particles.

Perfect seamless loop: the last frame is identical to the first frame, same pose, same expression, same hand and popcorn
position.
```

**Negative**

```text
legs moving, legs kicking, crossed legs, visible screen, TV, flickering light, chair moving, popcorn bucket changing,
spilled popcorn, bare legs, skirt lifting, skirt moving, see-through tights, changed outfit, suggestive pose, room,
floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, different face, different eye
colour, different hair colour, different hairstyle, anime style, 3D doll style, wind, flying hair, camera movement,
zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## 3. Sleeping

- **Meant for:** asleep, late or when nobody is there
- **Status:** not made yet. Clip 10 (`Act.Sleep`) is an older film of the same pose
- **First and last picture:** the sleeping picture, see above
- **Length:** 20 seconds
- **Note:** asleep and waking up are the only scenes without the tights: she wears long pyjamas and slippers

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. 20 second
seamless loop.

She is fast asleep in exactly the pose of the first frame, on the lavender bean bag, hugging a cream pillow, eyes
closed. Very slow, peaceful sleeping motion:

0-4 s: slow deep breathing, her shoulders rise and fall gently.
4-8 s: her head sinks a little lower on the pillow, she stirs and settles again without waking.
8-12 s: she scrunches her nose briefly, then a tiny smile appears as if she is dreaming of something nice.
12-16 s: one small sleepy sigh, her fingers curl slightly, her face relaxes completely.
16-20 s: slow steady breathing as she returns to exactly the same still pose as the first frame.

Her eyes stay closed the whole time and she never wakes up. Everything is slow and calm, never fast or blurred. The bean
bag and the pillow stay completely still and unchanged.

Preserve exact facial identity, beige-blonde hair colour, hairstyle and body proportions of the first frame in every
frame. Same slim build, same adult face: do not redraw her, do not make her rounder, warmer or rosier.

CLOTHES, the same in every frame: long pink pyjamas with long sleeves and long trousers down to her ankles, and white
slippers. Nothing slides up.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. The whole figure and the whole bean bag
stay inside the frame, with empty margin on all sides.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no other objects. No shadow and no reflection on the
green, no green light on her skin, hair, clothes or the bean bag. Lighting soft, even and constant.

No wind, her hair does not move. No text, no floating letters, no effects, no particles.

Perfect seamless loop: the last frame is identical to the first frame.
```

**Negative**

```text
open eyes, waking up, yawning, stretching, floating Z, sleep bubbles, bed, blanket, second pillow, bare legs, bare
shoulders, clothes sliding up, short pyjamas, changed outfit, suggestive pose, room, floor, ground, scenery, gradient
background, cast shadow, reflection, green spill on skin, different face, different eye colour, different hair colour,
different hairstyle, anime style, 3D doll style, wind, flying hair, camera movement, zoom, cropped head, cropped hands,
cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## 4. The internet is gone

- **Meant for:** the connection is lost
- **Status:** not made yet
- **First and last picture:** [smile.png](../reference/smile.png)
- **Length:** 10 seconds

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
10 second action, not a loop.

She starts in her neutral standing pose facing the viewer. She has a small pink smartphone and something is wrong with
it.

0-2 s: she brings the phone out from behind her back with one hand and frowns at the screen in confusion, head tilting.
2-4 s: she taps the screen a few times with one finger, lips pressed together.
4-6 s: she raises the phone a little above her head with one arm, elbow bent, both heels on the ground, searching for a
signal, squinting up at it.
6-8 s: she lowers it, gives it a gentle shake, then looks at the viewer with an adorable frustrated pout and shrugs both
shoulders helplessly.
8-10 s: she sighs, puts the phone away behind her back where it disappears and stands as in the first frame, arms at her
sides, feet together.

The phone is the only prop: small, plain pink, with a dark blank screen: no glow, no icons, no text, no light on her
face. Movements are clear but unhurried, never fast or blurred.

Preserve exact facial identity, olive-green eye colour, beige-blonde hair colour, hairstyle and body proportions of the
first frame in every frame. Same slim build, same adult face: do not redraw her, do not make her rounder, warmer or
rosier.

CLOTHES, the same in every frame: pink cable-knit cardigan, white collar with a pink bow, pink and lilac plaid pleated
skirt, opaque matte mauve tights covering her legs and feet completely, lilac strappy heels. Her skirt hangs still and
stays down the whole time.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty
margin on all sides. Her raised hand and the phone stay inside the frame at all times, well below the top edge. Her feet
stay in the same place.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every
frame. No room, no floor, no ground line, no gradient, no texture, no other objects. No shadow and no reflection on the
green, no green light on her skin, hair, clothes or the phone. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: standing pose, arms at her sides, soft smile, no phone visible.
```

**Negative**

```text
standing on tiptoe, glowing screen, phone light on face, wifi icon, signal bars, second phone, walking, turning around,
bending over, bare legs, skirt lifting, skirt moving, see-through tights, changed outfit, suggestive pose, room, floor,
ground, scenery, gradient background, cast shadow, reflection, green spill on skin, different face, different eye
colour, different hair colour, different hairstyle, anime style, 3D doll style, wind, flying hair, camera movement,
zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## 5. The charger is unplugged

- **Meant for:** the power goes, or the charger is pulled out
- **Status:** not made yet
- **First and last picture:** [smile.png](../reference/smile.png)
- **Length:** 10 seconds
- **Note:** a plea, never a reproach. She does not bend down for the cable.

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single
10 second action, not a loop.

She starts in her neutral standing pose facing the viewer. Suddenly she notices that the power has gone.

0-2 s: she gives a small start, eyes wide, both feet on the ground, and looks up and around as if the lights just went
off.
2-4 s: she looks to one side and brings the loose end of a white charger cable with a small plug out from behind her
back.
4-6 s: she holds the plug up in front of her with both hands and looks at it with a sad, worried little frown, tilting
her head.
6-8 s: she turns to the viewer, holds the plug out toward them with one hand and gives big pleading eyes, pointing at
the plug with her other hand as if asking them to plug it back in.
8-10 s: she lowers the cable out of sight behind her, gives a small hopeful smile and stands as in the first frame, arms
at her sides, feet together.

The cable is the only prop: a short plain white cable with a small white plug, no light and no spark. The picture does
NOT get darker: her lighting stays exactly the same from start to end. Movements are clear but unhurried, never fast or
blurred.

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

The final frame matches the first frame: standing pose, arms at her sides, soft smile, no cable visible.
```

**Negative**

```text
jumping, darkness, dimming, lights going out, flicker, lamp, wall socket, sparks, lightning, battery icon, long tangled
cable, walking, turning around, bending over, bare legs, skirt lifting, skirt moving, see-through tights, changed
outfit, suggestive pose, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on
skin, different face, different eye colour, different hair colour, different hairstyle, anime style, 3D doll style,
wind, flying hair, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text,
symbols, watermark, blur, fast motion
```
