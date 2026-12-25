# سيناريوهات الفيديوهات الجديدة لأزوسا

**تم منها ثلاثة:** المشهد 1 (المقطع 33)، والمشهد 2 (المقطع 34)، والمشهد 12 (المقطع 35). الباقي أفكار لو رجعنا نعمل فيديوهات.

قبلها كانت كل حركات الوقوف فيها ابتسامة، وهذا كان أهم إشي ناقص.

**إذا بدك الأهم بس:** الصورة الهادية (الخطوة صفر)، وبعدها الفيديوهات 1 إلى 7. الباقي تنويع.

| # | المشهد | الشعور | اسم الملف |
|---|---|---|---|
| | **ضروري** | | |
| 1 | وقوف هادئ بلا ابتسامة | هدوء + كل المودات الواطية | `idle neutral.mp4` |
| 2 | وحيدة وبتستنى حدا | وحدة | `lonely wait.mp4` |
| 3 | تعبانة وهي واقفة | تعب | `tired stand.mp4` |
| 4 | حزينة وبتضل حزينة | حزن | `sad.mp4` |
| 5 | معصبة ومديرة وجهها | عصبية | `cross away.mp4` |
| 6 | زهقانة وما عندها إشي | ملل | `bored stand.mp4` |
| 7 | سلام صغير وهي مش بمزاجها | وحدة، حزن، عصبية بتهدى | `small hello.mp4` |
| | **تنويع للمودات الواطية** | | |
| 8 | صورة قديمة | حزن | `sad photo.mp4` |
| 9 | أرنبها القماش | وحدة | `lonely plush.mp4` |
| 10 | معقول؟! | عصبية | `cross huff.mp4` |
| 11 | طابة لتضييع الوقت | ملل | `bored ball.mp4` |
| 12 | بتغفى وهي واقفة | تعب | `tired nod.mp4` |
| 13 | خصلة شعر عنيدة | عصبية خفيفة | `cross hair.mp4` |
| | **تنويع للمودات الحلوة** | | |
| 14 | فكرة حلوة بتمرّ | هدوء | `calm daydream.mp4` |
| 15 | لحن في بالها | فرح | `happy tune.mp4` |
| 16 | تصفيق إلك | فرح | `happy clap.mp4` |
| 17 | عندي فكرة! | حماس | `excited idea.mp4` |
| 18 | طبول بالهوا | حماس | `excited drums.mp4` |

## الإعدادات (لكل الفيديوهات)

- أداة تحويل صورة لفيديو (Kling)، بالطول 9:16، 24 فريم بالثانية.
- المدة 10 ثواني، ما عدا رقم 1: 20 ثانية.
- أول صورة وآخر صورة نفس الصورة، حطها بالخانتين.
- الفيديوهات 1 إلى 13: صورة الوجه الهادي (الخطوة صفر). الفيديوهات 14 إلى 18: الصورة المبتسمة الموجودة `standing_first.png`.
- انسخ نص Prompt لخانة الوصف، ونص Negative لخانة الـ negative prompt.
- احفظ الفيديو بمجلد `NewVid` بالاسم المكتوب. ما بيشتغل بالبرنامج لحاله، لازم نقصّه ونركّبه بعدها.
- النسخة المحتشمة ما بدها فيديوهات ثانية: الكولون بينضاف على نفس الفيديو.

## الخطوة صفر: صورة الوجه الهادي

مرة وحدة قبل الفيديوهات 1 إلى 13. الصورة الموجودة مبتسمة، فأي فيديو حزين بيبدأ منها رح يبدأ وينتهي بابتسامة.

1. افتح `reference\kling\standing_first.png` بأي أداة تعديل صور بالذكاء الاصطناعي، والصق النص الأول.
2. احفظ النتيجة مرتين: `reference\kling\neutral_first.png` و `reference\kling\neutral_last.png`.
3. قارنها بالأصل: نفس الوجه والعيون والحجم والمكان، وبس الفم تغيّر.

**Prompt (تعديل الصورة)**

```text
Edit only the face of this picture. Same young woman, same picture, but with a calm neutral face: the smile is gone, lips closed and relaxed, the corners of the mouth level, eyes open and looking at the viewer, eyebrows relaxed. Not sad, not angry, not tired: simply quiet and attentive.

Keep everything else exactly as it is: identity, eye colour, make-up, hair, earrings, clothes, skirt, pose, hands, shoes, size and position in the picture, and the flat green background (#00B140). No crop, no new light, no shadow. Same picture size, 1080 x 1920.
```

**Negative**

```text
smile, frown, open mouth, different person, different eye colour, green eyes, changed clothes, changed pose, crop, zoom, shadow, gradient background
```

**ما عندك أداة تعديل صور؟** ولّد فيديو 5 ثواني: أول صورة `standing_first.png`، وآخر صورة فاضية. خذ آخر فريم منه واحفظه بالاسمين.

**Prompt (فيديو 5 ثواني)**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140). She stands completely still facing the viewer, arms at her sides, feet together. In the first second her smile fades to a calm neutral face: lips closed and relaxed, the corners of her mouth level, eyes open and looking at the viewer. Then nothing moves any more until the end. Same face, hair, clothes, pose and size as the first frame. Locked-off static camera, no zoom, no pan, no cuts. The green background stays one flat colour, no shadow, no gradient.
```

**Negative**

```text
smile, frown, open mouth, closed eyes, green eyes, head turning, moving hands, moving skirt, walking, wind, different face, changed outfit, camera movement, zoom, shadow, gradient background
```

## ضروري

### 1. وقوف هادئ بلا ابتسامة

- **السيناريو:** واقفة بهدوء وبتتنفس. بتبص بعيد، بتاخذ نفس أعمق، بتمسك معصمها شوي، وبترجع تبص عليك. وجهها هادئ، لا زعلانة ولا مبسوطة.
- **الشعور:** هدوء + كل المودات الواطية
- **متى بيطلع:** بين مشهد ومشهد، لما يكون مودها مش عالي. النفخة الموجودة بتضل حركة الانتظار الرئيسية، وهاي بتتبادل معها.
- **أول صورة:** `reference\kling\neutral_first.png`
- **آخر صورة:** `reference\kling\neutral_last.png`
- **المدة:** 20 ثانية
- **احفظه:** `NewVid\idle neutral.mp4`
- **إذا الأداة بتعمل 10 ثواني بس:** اكتب `10 second seamless loop`، خلّي سطر 0-4 وسطر 4-7، احذف الثلاث أسطر من 7 إلى 16، وخلّي آخر سطر `7-10 s`.

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. 20 second seamless loop.

She stands quietly facing the viewer, arms at her sides, feet together, with a calm neutral face: lips closed and relaxed, the corners of her mouth level. Thoughtful, not sad, not angry. She does not smile at any moment, not even at the end.

0-4 s: she breathes gently, blinks twice and looks at the viewer.
4-7 s: her eyes drift slowly to one side, her head follows a little, she looks at something far away.
7-10 s: she looks down for a moment, takes one slightly deeper breath, her shoulders rise and sink.
10-13 s: she shifts her weight a little from one leg to the other and loosely holds one wrist with her other hand in front of her waist.
13-16 s: she lets go, her arms return to her sides, she blinks slowly and tilts her head a very little.
16-20 s: her head comes upright, her eyes return to the viewer and she settles into exactly the pose of the first frame.

Movements are small and unhurried with pauses between them, never fast or blurred.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

Perfect seamless loop: the last frame is identical to the first frame, calm neutral face, lips closed, no smile.
```

**Negative**

```text
smile, smiling at the end, grin, laughing, stepping, sad face, angry face, open mouth, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

### 2. وحيدة وبتستنى حدا

- **السيناريو:** بتحط إيديها ورا ظهرها وبتدوّر بعيونها على حدا بعيد. لحظة أمل، بعدها ما في حدا. بتفرك دراعها بهدوء وبتبص عليك بصبر.
- **الشعور:** وحدة
- **متى بيطلع:** لما تنشغل عنها وقت طويل، أو وهي بتستنى جوابك ومودها نازل.
- **أول صورة:** `reference\kling\neutral_first.png`
- **آخر صورة:** `reference\kling\neutral_last.png`
- **المدة:** 10 ثواني
- **احفظه:** `NewVid\lonely wait.mp4`

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single 10 second action, not a loop.

She starts in her neutral standing pose. She is waiting for somebody who has not come yet. Quiet and wistful, hopeful once, never dramatic. She does not smile at any moment, not even at the end.

0-2 s: she folds her hands behind her back and looks slowly to her left, into the distance.
2-4 s: she stretches her neck a little to see further, eyebrows lifted, a moment of hope.
4-5 s: nobody is there. Her eyebrows sink and she lets out a small breath.
5-7 s: she looks to her right the same way, shorter, already expecting nothing.
7-8.5 s: she lowers her eyes and rubs her upper arm slowly with one hand, as if it were a little cold.
8.5-10 s: her arms return to her sides, she looks at the viewer with quiet, patient eyes and stands as in the first frame.

Slow tempo, long pauses. No tears.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: neutral standing pose, calm neutral face, lips closed, no smile.
```

**Negative**

```text
smile, smiling at the end, grin, laughing, crying, tears, angry face, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

### 3. تعبانة وهي واقفة

- **السيناريو:** كتافها بينزلوا وعيونها نص مسكرة. بتفرك جبينها، بتلف راسها ببطء، بتتنهد، وبتجمع حالها بالعافية.
- **الشعور:** تعب
- **متى بيطلع:** لما طاقتها تنزل بعد شغل طويل.
- **أول صورة:** `reference\kling\neutral_first.png`
- **آخر صورة:** `reference\kling\neutral_last.png`
- **المدة:** 10 ثواني
- **احفظه:** `NewVid\tired stand.mp4`

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single 10 second action, not a loop.

She starts in her neutral standing pose. She is worn out after a long day and her body feels heavy. She does not smile at any moment, not even at the end.

0-2 s: her shoulders sink, her arms hang loose, her eyelids drop halfway.
2-4 s: she tilts her head slowly to one side, lifts one hand to her temple and rubs it in small circles, eyes closed.
4-6 s: she rolls her head slowly to the other side and lowers the hand again.
6-8 s: a long slow breath out, her shoulders sink further; a heavy blink, the eyes open only halfway, then another.
8-10 s: with a little effort she straightens up, opens her eyes fully and stands as in the first frame, still tired.

Everything is slow and heavy, like moving through water. No yawn, she does not fall asleep.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: neutral standing pose, calm neutral face, lips closed, no smile.
```

**Negative**

```text
smile, smiling at the end, grin, laughing, yawning, sleeping, kneeling, sitting, pillow, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

### 4. حزينة وبتضل حزينة

- **السيناريو:** عيونها بتنزل للأرض وبتمسك طرف كمّها. بترفع عيونها عليك لحظة وبتبعدهم. بتهدى، بس ما بتفرح.
- **الشعور:** حزن
- **متى بيطلع:** لما يكون مودها نازل، أو تفشل مهمة وهي أصلًا زعلانة.
- **أول صورة:** `reference\kling\neutral_first.png`
- **آخر صورة:** `reference\kling\neutral_last.png`
- **المدة:** 10 ثواني
- **احفظه:** `NewVid\sad.mp4`

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single 10 second action, not a loop.

She starts in her neutral standing pose. Something makes her sad, and she stays sad. Gentle and honest, like a person thinking of something lost. She does not smile at any moment, not even at the end.

0-2 s: her eyes leave the viewer and sink to the ground in front of her, the inner ends of her eyebrows rise.
2-4 s: her head follows slowly, her shoulders draw in, she takes the end of one sleeve between her fingers.
4-6 s: she stays like this, breathes in unevenly once and presses her lips together.
6-8 s: she looks up at the viewer for a moment with big sad eyes, then away to the side.
8-10 s: she breathes out, lets go of her sleeve, lifts her head and stands as in the first frame. Her face grows calm but not happy.

Slow and quiet. No tears, no hands over the face.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: neutral standing pose, calm neutral face, lips closed, no smile.
```

**Negative**

```text
smile, smiling at the end, grin, laughing, crying, tears, sobbing, angry face, hands covering face, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

### 5. معصبة ومديرة وجهها

- **السيناريو:** بتكتّف وبتلف وجهها عنك وذقنها مرفوع. بتفتح عين وحدة تبص عليك بجدية، وبترجع تلف وجهها.
- **الشعور:** عصبية
- **متى بيطلع:** لما تكبس عليها وهي معصبة، وبين مشاهد العصبية. مش للشخصية الخجولة ولا الحنونة.
- **أول صورة:** `reference\kling\neutral_first.png`
- **آخر صورة:** `reference\kling\neutral_last.png`
- **المدة:** 10 ثواني
- **احفظه:** `NewVid\cross away.mp4`

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single 10 second action, not a loop.

She starts in her neutral standing pose. She is offended and does not want to talk now: a dignified, silent sulk, not rage. She does not smile at any moment, not even at the end.

0-1.5 s: her eyebrows draw together, her lips press into a thin line.
1.5-3 s: she folds her arms and turns her head and shoulders firmly away to her right, chin raised, feet still in place.
3-6 s: she stays turned away, face in half profile, eyes closed, and breathes out sharply once through her nose.
6-7 s: she opens one eye and throws a short, stern sideways look at the viewer.
7-8.5 s: she looks away again at once, chin even higher.
8.5-10 s: she unfolds her arms, turns back to the front and stands as in the first frame, cool and serious.

Few, clear movements with stillness between them. No shouting, no pointing, no stamping.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: neutral standing pose, calm neutral face, lips closed, no smile.
```

**Negative**

```text
smile, smiling at the end, grin, laughing, shouting, open mouth, pointing finger, stamping, fists, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

### 6. زهقانة وما عندها إشي

- **السيناريو:** عيونها بتدوّر بالمكان، بتنفخ خدودها، بتهز كتافها يمين ويسار، بتتفرج على أظافرها، وبتستسلم.
- **الشعور:** ملل
- **متى بيطلع:** لما يمر وقت طويل وما بصير إشي.
- **أول صورة:** `reference\kling\neutral_first.png`
- **آخر صورة:** `reference\kling\neutral_last.png`
- **المدة:** 10 ثواني
- **احفظه:** `NewVid\bored stand.mp4`

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single 10 second action, not a loop.

She starts in her neutral standing pose. Nothing has happened for a long time and she does not know what to do with herself. She does not smile at any moment, not even at the end.

0-2 s: her eyes wander up, to the left, to the right, finding nothing.
2-4 s: she puffs up her cheeks and lets the air out slowly, shoulders dropping.
4-6 s: arms loose, she turns her shoulders a little left and right, hands swinging softly beside her.
6-8 s: she stops, looks at her fingernails, turns the hand over, finds that dull too and lets it fall.
8-10 s: she rolls her eyes up once with a tiny shrug, then looks at the viewer with a flat face and stands as in the first frame.

Restless but lazy tempo: something small begins, then it is dropped again.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: neutral standing pose, calm neutral face, lips closed, no smile.
```

**Negative**

```text
smile, smiling at the end, grin, laughing, visible breath, tears, angry face, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

### 7. سلام صغير وهي مش بمزاجها

- **السيناريو:** سرحانة، بعدها بتنتبه إنك رجعت. وجهها بيلين وبتلوّح بأصابعها تلويحة صغيرة خجولة.
- **الشعور:** وحدة، حزن، عصبية بتهدى
- **متى بيطلع:** لما ترجع للجهاز ومودها نازل.
- **أول صورة:** `reference\kling\neutral_first.png`
- **آخر صورة:** `reference\kling\neutral_last.png`
- **المدة:** 10 ثواني
- **احفظه:** `NewVid\small hello.mp4`

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single 10 second action, not a loop.

She starts in her neutral standing pose, lost in thought. Then she notices the viewer and greets them quietly. She does not smile at any moment, not even at the end. The warmth is only in her eyes.

0-2 s: she looks aside and down, far away in her thoughts.
2-3.5 s: she notices somebody: her eyes come up to the viewer first, then her head follows.
3.5-5 s: her eyebrows lift a little and her face softens, lips closed.
5-7.5 s: she raises one hand to the height of her shoulder and gives a small, shy wave with her fingers, two or three times.
7.5-8.5 s: she holds the hand still for a moment, then lowers it.
8.5-10 s: one small nod, her arms are at her sides and she stands as in the first frame.

Soft and unhurried, a little shy.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: neutral standing pose, calm neutral face, lips closed, no smile.
```

**Negative**

```text
smile, smiling at the end, grin, laughing, big wave, both hands waving, excited face, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## تنويع للمودات الواطية

### 8. صورة قديمة

- **السيناريو:** بتطلع صورة صغيرة من ورا ظهرها وبتبص عليها بحنين، بتقربها من خدها، وبتخبيها.
- **الشعور:** حزن
- **متى بيطلع:** حزن: لما تتذكر إشي من حالها.
- **أول صورة:** `reference\kling\neutral_first.png`
- **آخر صورة:** `reference\kling\neutral_last.png`
- **المدة:** 10 ثواني
- **احفظه:** `NewVid\sad photo.mp4`

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single 10 second action, not a loop.

She starts in her neutral standing pose. She finds an old photograph and misses something. She does not smile at any moment, not even at the end.

0-2 s: she brings a small photograph out from behind her back and holds it with both hands in front of her, its back toward the viewer.
2-4.5 s: she looks down at it, her eyes grow soft, her head tilts to one side.
4.5-6.5 s: she strokes the upper edge once with her thumb, very slowly, and swallows.
6.5-8 s: she closes her eyes, lifts the photograph and rests it lightly against her cheek.
8-10 s: she opens her eyes, puts it away behind her back where it disappears, and stands as in the first frame, quiet and serious.

The photograph is the only prop: one small stiff card the size of her hand, only its plain cream back is ever visible, same size and shape in every frame. Slow, tender movements. No tears.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands and prop stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no other objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: neutral standing pose, calm neutral face, lips closed, no smile, no prop visible.
```

**Negative**

```text
smile, smiling at the end, grin, laughing, picture visible on the card, second card, torn paper, crying, tears, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

### 9. أرنبها القماش

- **السيناريو:** بتحكي مع أرنبها بصوت واطي وبتستنى جواب. ما بيرد، فبتحضنه وبتهزه بهدوء.
- **الشعور:** وحدة
- **متى بيطلع:** وحدة: كل ما طالت وهي لحالها.
- **أول صورة:** `reference\kling\neutral_first.png`
- **آخر صورة:** `reference\kling\neutral_last.png`
- **المدة:** 10 ثواني
- **احفظه:** `NewVid\lonely plush.mp4`

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single 10 second action, not a loop.

She starts in her neutral standing pose. There is nobody to talk to, so she keeps her plush rabbit company. She does not smile at any moment, not even at the end.

0-2 s: she brings a plush rabbit out from behind her back with both hands and looks into its face.
2-4 s: she tilts her head and moves her lips a little, as if asking it something in a whisper.
4-5.5 s: she waits for an answer, eyebrows raised. None comes; her eyebrows sink.
5.5-8 s: she sits it in the crook of her arm, rests her cheek on its head and rocks very gently from side to side, eyes half closed.
8-10 s: she lifts her head, puts the rabbit away behind her back where it disappears, and stands as in the first frame.

The rabbit is the only prop: a simple cream plush rabbit the size of her forearm, short thick ears, no clothes, same size and shape in every frame, never moving by itself. Slow and soft.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands and prop stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no other objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: neutral standing pose, calm neutral face, lips closed, no smile, no prop visible.
```

**Negative**

```text
smile, smiling at the end, grin, laughing, living rabbit, second toy, rabbit changing shape, tears, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

### 10. معقول؟!

- **السيناريو:** بتنصدم من إشي على جنب، بتفتح إيديها، بتهز راسها، بتحط إيدها على جبينها، وبتطلّع العصبية بنفس طويل.
- **الشعور:** عصبية
- **متى بيطلع:** عصبية من إشي مش منك: موت باللعبة أو خبر سيئ على الجهاز.
- **أول صورة:** `reference\kling\neutral_first.png`
- **آخر صورة:** `reference\kling\neutral_last.png`
- **المدة:** 10 ثواني
- **احفظه:** `NewVid\cross huff.mp4`

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single 10 second action, not a loop.

She starts in her neutral standing pose. Something off to the side has annoyed her: her anger goes there, never at the viewer. Comical indignation, not rage. She does not smile at any moment, not even at the end.

0-1.5 s: her head turns sharply to her left, she stares at something out of the picture in disbelief.
1.5-3 s: she opens both hands in front of her, palms up, and her eyebrows draw together.
3-5 s: still looking there, she shakes her head three times, short and firm.
5-7 s: she throws up one open hand toward it, elbow bent, as if saying "really?", then lays her fingertips against her forehead.
7-8.5 s: she closes her eyes, breathes in deeply and lets the anger out in one long breath, shoulders sinking.
8.5-10 s: her hand sinks to her side, she faces the viewer and stands as in the first frame, serious but calm.

Quick, crisp starts, then stillness; never blurred.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: neutral standing pose, calm neutral face, lips closed, no smile.
```

**Negative**

```text
smile, smiling at the end, grin, laughing, shouting at viewer, pointing at viewer, hands on hips, fists, stamping, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

### 11. طابة لتضييع الوقت

- **السيناريو:** بترمي طابة صغيرة من إيد لإيد بدون نفس، وبتوقف تسرح، وبتخبيها.
- **الشعور:** ملل
- **متى بيطلع:** ملل طويل.
- **أول صورة:** `reference\kling\neutral_first.png`
- **آخر صورة:** `reference\kling\neutral_last.png`
- **المدة:** 10 ثواني
- **احفظه:** `NewVid\bored ball.mp4`

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single 10 second action, not a loop.

She starts in her neutral standing pose. She plays with a small ball only because there is nothing else to do. She does not smile at any moment, not even at the end.

0-2 s: she brings a small soft ball out from behind her back and looks at it without interest.
2-4 s: she tosses it gently from one hand to the other in front of her waist, back and forth.
4-6 s: she throws it up as high as her chin and catches it with both hands, twice, her eyes following it lazily.
6-8 s: she stops, squeezes the ball slowly in one hand, rests her cheek on her other hand and stares into nothing.
8-10 s: she sighs, puts the ball away behind her back where it disappears, and stands as in the first frame.

The ball is the only prop: soft, plain cream, the size of an orange, no pattern, same size in every frame. She never drops it. Even, sleepy rhythm.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands and prop stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no other objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: neutral standing pose, calm neutral face, lips closed, no smile, no prop visible.
```

**Negative**

```text
smile, smiling at the end, grin, laughing, second ball, juggling, ball cut off, ball changing colour, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

### 12. بتغفى وهي واقفة

- **السيناريو:** عيونها بتسكر وراسها بينزل شوي شوي. بتصحى فجأة، بتتأكد ما حدا شافها، وبتخبط على خدودها.
- **الشعور:** تعب
- **متى بيطلع:** نعس بالنهار.
- **أول صورة:** `reference\kling\neutral_first.png`
- **آخر صورة:** `reference\kling\neutral_last.png`
- **المدة:** 10 ثواني
- **احفظه:** `NewVid\tired nod.mp4`

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single 10 second action, not a loop.

She starts in her neutral standing pose. She is so sleepy that she nods off for a second while standing. Gently funny. She does not smile at any moment, not even at the end.

0-2 s: her eyelids close slowly, open again, close again.
2-4.5 s: her head sinks forward little by little, her shoulders grow round, she sways very slightly.
4.5-5.5 s: her chin nearly touches her bow and she wakes with a small start, eyes wide open.
5.5-7 s: she looks left and right, wondering whether anybody saw it.
7-8.5 s: she pats both cheeks lightly with her palms, twice, to wake herself, and blinks hard.
8.5-10 s: her hands sink, her eyelids are already a little heavy again, and she stands as in the first frame.

Slow, with one single quick moment at second 5. She stays standing and keeps her balance.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: neutral standing pose, calm neutral face, lips closed, no smile.
```

**Negative**

```text
smile, smiling at the end, grin, laughing, falling, kneeling, sitting, floating Z, pillow, yawning, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

### 13. خصلة شعر عنيدة

- **السيناريو:** بترجّع خصلة ورا أذنها وبترجع تقع. بتعيدها، وبتقع كمان مرة، فبتستسلم بكرامة.
- **الشعور:** عصبية خفيفة
- **متى بيطلع:** عصبية خفيفة، لكل الشخصيات.
- **أول صورة:** `reference\kling\neutral_first.png`
- **آخر صورة:** `reference\kling\neutral_last.png`
- **المدة:** 10 ثواني
- **احفظه:** `NewVid\cross hair.mp4`

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single 10 second action, not a loop.

She starts in her neutral standing pose. One lock of her hair will not stay where she wants it. Small, everyday annoyance, comical. She does not smile at any moment, not even at the end.

0-1.5 s: she notices a thick lock of hair beside her cheek and squints at it sideways.
1.5-3 s: she tucks it behind her ear with two fingers, satisfied.
3-4.5 s: it slips forward again. She freezes and only her eyes go to it.
4.5-6.5 s: she tucks it back again, firmer, and holds it there with a flat hand, frowning.
6.5-8 s: she takes the hand away very carefully. It slips forward again. She presses her lips together.
8-10 s: she breathes out through her nose, smooths her hair down with both hands until it lies as in the first frame, and stands as in the first frame, dignified.

Her hair keeps its length, colour and style; only that one lock moves. Clear, small gestures with a pause after each.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind; apart from that one lock, hair moves only with her own head and hands. No text, no icons, no effects, no particles.

The final frame matches the first frame: neutral standing pose, calm neutral face, lips closed, no smile.
```

**Negative**

```text
smile, smiling at the end, grin, laughing, hair growing, messy hair, hair pulled, hair tie, mirror, comb, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## تنويع للمودات الحلوة

### 14. فكرة حلوة بتمرّ

- **السيناريو:** بتسرح لفوق وأصابعها بتدق على بعض بهدوء، وبتبتسم ابتسامة صغيرة لحالها.
- **الشعور:** هدوء
- **متى بيطلع:** هدوء ورضا.
- **أول صورة:** `reference\kling\standing_first.png`
- **آخر صورة:** `reference\kling\standing_last.png`
- **المدة:** 10 ثواني
- **احفظه:** `NewVid\calm daydream.mp4`

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single 10 second action, not a loop.

She starts in her neutral standing pose. A pleasant thought comes by, she follows it and lets it go. Peaceful and content.

0-2 s: her eyes drift up to one side, her smile fades to a quiet, absent look.
2-4 s: she brings her hands together in front of her and lets the fingertips tap each other softly, one pair after the other.
4-6.5 s: she dreams; her eyes move slowly as if watching a cloud, she breathes calmly.
6.5-8 s: a small knowing smile grows on her closed lips, her eyes close for a moment.
8-10 s: she opens her eyes, comes back to the viewer, lowers her arms and stands as in the first frame with a soft smile.

Slow, even tempo, no sudden movement.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: neutral standing pose, soft smile.
```

**Negative**

```text
laughing, open mouth, sad face, thought bubble, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

### 15. لحن في بالها

- **السيناريو:** بتهز راسها على لحن وبتقود فرقة موسيقية بإصبعها، وبتكتشف إنك شايفها.
- **الشعور:** فرح
- **متى بيطلع:** فرح، أو موسيقى هادية.
- **أول صورة:** `reference\kling\standing_first.png`
- **آخر صورة:** `reference\kling\standing_last.png`
- **المدة:** 10 ثواني
- **احفظه:** `NewVid\happy tune.mp4`

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single 10 second action, not a loop.

She starts in her neutral standing pose. A cheerful little tune comes to her mind and she conducts it for herself.

0-2 s: her head begins to nod softly from side to side in time, her lips closed, humming.
2-4 s: she raises one forefinger in front of her shoulder and beats the time with it like a tiny conductor.
4-6.5 s: the other hand joins in; both draw small soft curves in front of her chest, her eyes closed with pleasure.
6.5-7.5 s: a little closing gesture: both hands close gently in the air and she holds still.
7.5-8.5 s: she opens one eye, sees that she was watched and smiles warmly.
8.5-10 s: her hands sink to her sides and she stands as in the first frame with a soft smile.

A light, even beat, about one movement per second. Only head, shoulders and hands dance.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: neutral standing pose, soft smile.
```

**Negative**

```text
baton, music notes, headphones, microphone, jumping, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

### 16. تصفيق إلك

- **السيناريو:** بتصفق بهدوء، بتأشر عليك بإيديها المفتوحة كأنها بتقول «هاد إنت»، وبتبص عليك بفخر.
- **الشعور:** فرح
- **متى بيطلع:** لما تخلص مهمة وهي مبسوطة.
- **أول صورة:** `reference\kling\standing_first.png`
- **آخر صورة:** `reference\kling\standing_last.png`
- **المدة:** 10 ثواني
- **احفظه:** `NewVid\happy clap.mp4`

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single 10 second action, not a loop.

She starts in her neutral standing pose. The viewer has just managed something and she is pleased for them. Warm and proud, not wild.

0-1.5 s: her eyebrows go up, her eyes brighten, a real smile spreads.
1.5-4 s: she claps her hands softly in front of her chest, five light claps, nodding with them.
4-6 s: she holds out both open hands toward the viewer, palms up, elbows bent, as if saying "that was you".
6-8 s: she folds her hands under her chin and looks at the viewer proudly, head tilted.
8-10 s: one content nod, her arms return to her sides and she stands as in the first frame with a soft smile.

Friendly medium tempo; the hands stay sharp while clapping.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: neutral standing pose, soft smile.
```

**Negative**

```text
jumping, confetti, sparkles, hands merging, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

### 17. عندي فكرة!

- **السيناريو:** عيونها بتوسع، بترفع إصبعها، بتشرحلك الفكرة بإيديها بسرعة، وبتشد قبضاتها من الحماس.
- **الشعور:** حماس
- **متى بيطلع:** حماس من حالها.
- **أول صورة:** `reference\kling\standing_first.png`
- **آخر صورة:** `reference\kling\standing_last.png`
- **المدة:** 10 ثواني
- **احفظه:** `NewVid\excited idea.mp4`

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single 10 second action, not a loop.

She starts in her neutral standing pose. Suddenly she has a wonderful idea and can hardly keep it to herself.

0-1.5 s: she stops, her eyes grow wide, her mouth opens a little: it has just come to her.
1.5-3 s: she raises one forefinger beside her face, eyebrows high, and beams.
3-5.5 s: she explains it to the viewer without a sound, both hands drawing it in the air in front of her: this big, round, like that, lips moving fast.
5.5-7.5 s: she squeezes both fists under her chin and shakes them with delight, shoulders up, her heels lifting a little twice.
7.5-10 s: she breathes out, laughs silently at herself, lowers her arms and stands as in the first frame, smiling.

Lively and quick but every pose is held for a moment, never blurred. No jump, both feet keep touching the ground.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: neutral standing pose, soft smile.
```

**Negative**

```text
light bulb, jumping, arms above head, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

### 18. طبول بالهوا

- **السيناريو:** بتعزف طبول وهمية بحماس وبتختم بضربة على الصنج.
- **الشعور:** حماس
- **متى بيطلع:** موسيقى وهي متحمسة، أو قبل اللعبة وبعد سلسلة فوز.
- **أول صورة:** `reference\kling\standing_first.png`
- **آخر صورة:** `reference\kling\standing_last.png`
- **المدة:** 10 ثواني
- **احفظه:** `NewVid\excited drums.mp4`

**Prompt**

```text
Isolated character, a young adult woman, on a solid chroma key green screen (#00B140), for background removal. A single 10 second action, not a loop.

She starts in her neutral standing pose. She plays an invisible drum kit with empty hands, full of energy, like a drummer in her favourite song.

0-1.5 s: she shakes out her hands, grins and raises both loose fists in front of her waist as if holding sticks.
1.5-4.5 s: she drums in the air in a steady beat, left, right, left, right, her head nodding along.
4.5-6.5 s: a fill: her hands travel across from one side to the other in front of her, faster, lips pressed together in concentration.
6.5-7.5 s: one last stroke on an invisible cymbal at shoulder height, then she freezes, chin up.
7.5-10 s: she relaxes with a wide smile, breathes out, lowers her arms and stands as in the first frame with a soft smile.

Energetic from the elbows and wrists only, her hips and legs stay quiet, her hands always sharp and empty.

Preserve exact facial identity, eye colour, hairstyle, clothing and body proportions of the first frame in every frame.

Locked-off static camera, constant character size, no zoom, no pan, no cuts. Full body visible throughout, with empty margin on all sides. Hands stay inside the frame at all times, never higher than the top of her head, arms never stretched out fully. Her feet stay in the same place. Her skirt hangs still and straight down the whole time.

BACKGROUND: one solid flat chroma key green (#00B140) filling the entire frame edge to edge, the same green in every frame. No room, no floor, no ground line, no gradient, no texture, no objects. No shadow and no reflection on the green, no green light on her skin, hair or clothes. Lighting soft, even and constant.

No wind, hair moves only with her own head motion. No text, no icons, no effects, no particles.

The final frame matches the first frame: neutral standing pose, soft smile.
```

**Negative**

```text
drumsticks, drum kit, cymbal, music notes, dancing hips, jumping, room, floor, ground, scenery, gradient background, cast shadow, reflection, green spill on skin, green eyes, different face, different hairstyle, changed outfit, anime style, 3D doll style, suggestive pose, wind, flying hair, skirt moving, bending over, walking, camera movement, zoom, cropped head, cropped hands, cropped feet, extra limbs, extra fingers, text, symbols, watermark, blur, fast motion
```

## افحص الفيديو قبل ما تعتمده

1. الخلفية أخضر واحد سادة، بدون ظل وبدون تدرّج.
2. نفس الوجه والشعر من أول لآخر، والعيون ما صارت خضرا.
3. الرجلين ظاهرين كاملين وبنفس المكان.
4. ولا إشي مقصوص، وكل إيد خمس أصابع.
5. التنورة نازلة وثابتة.
6. الفيديوهات 1 إلى 13 ما فيها ابتسامة بآخر ثانية، وآخر صورة مثل أول صورة بكل الفيديوهات.
7. الكاميرا ثابتة: ما قربت ولا بعدت.

إذا بند واحد غلط، ولّد المشهد مرة ثانية. إذا تكرر نفس الغلط 3 مرات، احذف سطر الثواني اللي بصير عنده ومدّد السطر اللي قبله.
