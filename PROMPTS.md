# برومتات المقاطع الجديدة

البرومتات بالإنجليزية لأن مولّدات الفيديو تفهمها أدق. كل برومت = **القالب الثابت + وصف الحركة**.

## المطلوب فعلاً: 5 مقاطع فقط

هذه هي المشاكل الجوهرية. كل ما عداها في هذا الملف اختياري، يُؤجَّل أو يُترك.

| المقطع | المشكلة في الحالي | البرومت | الحالة |
|---|---|---|---|
| الوقوف (01) | لا يتكرر بسلاسة | رقم 1 | تم التركيب |
| الطفو (08) | القدمان على الأرض | رقم 2 | تم التركيب |
| الانتهاء/الاحتفال (04) | وقوف ساكن طويل ثم حركة ضعيفة | رقم 31 | تم التركيب |
| الفضول (16) | تطلع من خلف طاولة بيضاء | رقم 3 | تم التركيب |
| الرقصة (18) | وضعية ثابتة لا رقصة | رقم 4 | تم التركيب |

## الصور المرجعية

| الملف | الاستخدام |
|---|---|
| [`reference/neutral-green.png`](reference/neutral-green.png) | الوقفة المحايدة على خلفية خضراء (768×1152). إطار البداية والنهاية لكل المقاطع المواجهة للكاميرا. |
| [`reference/walk-right-green.png`](reference/walk-right-green.png) | وضعية المشي الجانبية. للمقاطع الجانبية (الركض، الالتفاتة). |

## الإعدادات لكل المقاطع

- **صورة مرجعية:** `neutral-green.png`.
- **للحلقات:** إن كان المولّد يدعم «إطار البداية وإطار النهاية»، ضع **نفس الصورة في الاثنين**. هذا أضمن من أي نص.
- **للمقاطع التي تبدأ وتنتهي بالوقفة المحايدة:** كذلك نفس الصورة في البداية والنهاية.
- **المقاس:** عمودي 2:3 (768×1152)، 24 إطاراً في الثانية.

## القالب الثابت (يُلصق أول كل برومت)

```
Same character as the reference image: young woman, chin-length wavy blonde bob with bangs,
pink cable-knit cardigan with pearl buttons, white-striped hem and cuffs and a small gold butterfly
brooch, white collar with a pink bow, pink and lilac plaid pleated skirt, lilac strappy heels.
Full body visible head to toe with empty margin on all sides, centered, same size throughout.
Solid flat chroma-key green background (#00B140), perfectly uniform, no gradient, no floor line,
no shadow on the floor or background, no props unless stated. Flat even studio lighting.
Locked-off static camera, no zoom, no pan, no camera shake. Feet stay on the same spot.
Mood: sweet, cute and endearing, like a gentle anime mascot. Soft warm smile, bright lively eyes,
light bouncy movements with small charming gestures, playful and innocent. Never stiff, never
seductive, never exaggerated.
```

## البرومت السلبي (إن كان متاحاً)

```
shadow, floor shadow, gradient background, white background, scenery, room, camera movement, zoom,
cropped body, cut-off feet, motion blur, outfit change, different hairstyle, extra limbs, text, watermark,
stiff pose, blank expression, serious face, seductive pose, exaggerated cartoon motion
```

---

## الأولوية 1 — بدائل المقاطع غير الملائمة

### 1. الوقوف — حلقة (بديل 01)، 6–8 ث

```
Seamless loop. She stands facing the camera with a sweet, warm smile, looking at the viewer as if
happy to see them. Gentle breathing and soft blinks. She sways very lightly from side to side,
tilts her head cutely to one side with a brighter smile, rocks once on her heels with her hands
clasped in front of her, then lets her arms relax back to her sides and her head return upright.
Small, soft, unhurried movements. No steps. The last frame is identical to the first frame.
```

إن خرجت الحلقة غير متطابقة الطرفين بسبب الحركات الإضافية، هذه نسخة أهدأ تبقي اللطافة في الوجه فقط:

```
Seamless loop. She stands facing the camera, arms at her sides, with a sweet warm smile and bright
eyes. Gentle breathing, soft blinks, one small cute head tilt and back, a tiny happy bounce of the
shoulders. No steps, no arm gestures. The last frame is identical to the first frame.
```

### 2. الطفو/محمولة — حلقة (بديل 08)، 4–6 ث

```
Seamless loop. She is lifted in the air as if held up by the back of her collar: body hanging,
feet off the ground with toes pointing down, legs dangling and swaying slightly, arms loose and a
little raised, hair and skirt drifting gently, cute surprised expression with puffed cheeks, then a giggle.
She stays at the same height and position. The last frame is identical to the first frame.
```

### 3. فضول واقفة (جديد)، 4 ث

```
Starts and ends in the neutral standing pose. She leans forward slightly toward the camera, tilts
her head, raises her eyebrows and looks closely with curiosity, one finger touching her chin,
then straightens back to the exact starting pose.
```

### 4. رقصة — حلقة (بديل 18)، 6–8 ث

```
Seamless loop. She dances on the spot to an upbeat rhythm: bouncing knees, hips swaying left and
right, arms swinging in a simple repeating two-beat pattern, a cute cheerful idol-style dance with
a big happy smile. Feet stay in place.
Steady repeating rhythm, same move cycle throughout. The last frame is identical to the first frame.
```

---

### 31. الاحتفال بانتهاء المهمة (بديل 04)، 4 ث

الصورة المرجعية `neutral-green.png` كإطار بداية ونهاية. الحركة تبدأ من أول إطار، بلا وقوف ساكن في البداية.

```
She starts standing facing the camera and immediately lights up with a big delighted smile. She
does one small happy hop in place, landing on the same spot, throwing both fists up in a cute
"yay!" cheer, then claps her hands quickly three times in front of her chest with a little bounce,
eyes bright and open, looking at the viewer. She finishes by lowering her arms back to her sides and
settling into the same relaxed standing pose as the start. Movement starts in the first frame, no
pause at the beginning. No confetti, no sparkles, no props, no effects. The last frame is identical
to the first frame.
```

نسخة أهدأ (إن خرجت القفزة مبالغاً فيها أو تشوّهت اليدان عند التصفيق):

```
She starts standing facing the camera and immediately breaks into a big delighted smile. She raises
both hands beside her face in a small cute double fist-pump with a tiny bounce on her toes, then
gives a proud little nod and a thumbs-up toward the viewer with one hand, eyes bright and open. She
lowers her arms back to her sides into the same relaxed standing pose as the start. Feet stay on the
same spot. Movement starts in the first frame. No confetti, no props, no effects. The last frame is
identical to the first frame.
```

## اختياري — الأولوية 2 — تفاعلات جديدة

### 5. سقوط — حلقة، 2 ث

```
Seamless loop. She is falling straight down in mid-air: hair and skirt blown upward, arms raised
above her shoulders, knees slightly bent, wide-eyed surprised face. She stays centered at the same
position. The last frame is identical to the first frame.
```

### 6. هبوط ونهوض، 3 ث

```
Starts in the falling pose (hair and skirt up, arms raised). She lands on both feet in a deep
crouch with one hand touching the ground, hair settling, then stands up and ends in the neutral
standing pose, arms at her sides, smiling.
```

### 7–10. متابعة المؤشر (4 مقاطع)، 1.5 ث لكل واحد

غيّر الاتجاه فقط: `to her left` / `to her right` / `up` / `down`.

```
Starts in the neutral standing pose. She turns her head and eyes to look [DIRECTION] and holds
that look still. Body and feet do not move, arms stay at her sides.
```

### 11. دوخة، 4 ث

```
Starts and ends in the neutral standing pose. She sways dizzily with unsteady knees, eyes half
closed, one hand on her forehead, head rolling slightly, then shakes her head, steadies herself
and returns to the exact starting pose.
```

### 12. تثاؤب وتمطٍّ، 4 ث

```
Starts and ends in the neutral standing pose. She yawns widely covering her mouth with one hand,
then stretches both arms up above her head with eyes closed, and relaxes back to the exact
starting pose with a sleepy smile.
```

### 13. انتظار الموافقة، 4 ث

```
Starts and ends in the neutral standing pose. She looks at the camera, taps the air in front of her
twice with her index finger as if knocking on glass, then points to her right side with an
expectant smile, and returns to the exact starting pose.
```

---

## اختياري — الأولوية 3 — انتقالات (مجموعات مترابطة)

في هذه المجموعات **آخر إطار من مقطع = أول إطار من التالي**. الأفضل توليد الحلقة أولاً، ثم استخدام أول إطار منها كنهاية للمقدمة وبداية للخاتمة.

### 14–16. العمل

```
[Loop, 6 s] Seamless loop. She sits on a small wooden stool, a silver laptop on her lap, typing
steadily and glancing at the screen. Only hands, eyes and slight head motion.
The last frame is identical to the first frame.
```

```
[Intro, 3 s] Starts in the neutral standing pose. She sits down on a small wooden stool, places a
silver laptop on her lap and opens it. Ends in the typing pose.
```

```
[Outro, 3 s] Starts seated on the stool typing. She closes the laptop, stands up and ends in the
neutral standing pose.
```

### 17–19. الجلوس على حافة

```
[Loop, 5 s] Seamless loop. She sits on the edge of a thin flat ledge, hands resting on it, legs
dangling and swinging gently, looking around with a soft smile.
The last frame is identical to the first frame.
```

```
[Intro, 2 s] Starts in the neutral standing pose. She hops up and sits on a thin flat ledge.
Ends in the seated pose with legs dangling.
```

```
[Outro, 2 s] Starts seated on the ledge. She hops down and ends in the neutral standing pose.
```

### 20–22. النوم بنفس الزي (بديل 10 و11)

```
[Loop, 5 s] Seamless loop. She sits on the floor hugging her knees, head resting on them, asleep,
breathing slowly. The last frame is identical to the first frame.
```

```
[Intro, 3 s] Starts in the neutral standing pose. She yawns, sits down on the floor, hugs her knees
and lowers her head to sleep.
```

```
[Outro, 3 s] Starts asleep on the floor hugging her knees. She lifts her head, rubs her eyes,
stands up and ends in the neutral standing pose.
```

---

## اختياري — الأولوية 4 — إضافات

### 23. ركض — حلقة، 2 ث (منظر جانبي، المرجع `walk-right-green.png`)

```
Seamless loop. Side view, she runs in place facing right with an even stride, arms pumping, hair
bouncing. The last frame is identical to the first frame.
```

### 24. التفاتة، 1 ث (منظر جانبي)

```
Side view, walking right. She pivots on the spot and ends walking left.
```

### 25. انقطاع الإنترنت، 3 ث

```
Starts and ends in the neutral standing pose. She holds up a phone, looks at it, frowns and sighs
with drooping shoulders, puts it away and returns to the starting pose.
```

### 26. سماعات — حلقة، 4 ث

```
Seamless loop. She wears pink headphones, eyes closed, nodding her head to music and tapping one
foot. The last frame is identical to the first frame.
```

### 27. عيد الميلاد، 4 ث

```
Starts and ends in the neutral standing pose. She holds out a small cake with one lit candle toward
the camera, smiles and blows a kiss.
```

### 28. رمضان، 4 ث

```
Starts and ends in the neutral standing pose. She holds up a glowing golden lantern at shoulder
height, looks at it warmly and smiles at the camera.
```

### 29. العيد، 4 ث

```
Starts and ends in the neutral standing pose. She holds out a small wrapped gift box with both hands
toward the camera, bows slightly and smiles.
```

### 30. تتلصص من الحافة، 3 ث

```
Only her head and one hand appear from the right edge of the frame, she peeks in sideways, looks
around and slides back out of the frame.
```

---

## ملاحظات تقنية

- **الحلقة:** جملة «The last frame is identical to the first frame» وحدها لا تضمن التطابق؛ الضمان هو تثبيت نفس الصورة كإطار بداية ونهاية. يمكن قياس أي مقطع بعد قصّه بالأمر `AzusaTest.exe loop <رقم المقطع>`، فيعطي الفرق بين آخر إطار وأوله.
- **الأخضر:** إن ظهر انعكاس أخضر على أطراف الشعر الأشقر أضف `no green spill on hair`. لا تستخدم الأزرق لأنه قريب من بنفسجي التنورة.
- **الأغراض** (كرسي، حاسوب، كعكة، فانوس): تبقى في القص مع الشخصية، وهذا مقصود.
- **المنظر:** مقاطع المشي والركض والالتفاتة جانبية، والباقي كله مواجه للكاميرا.
- **الحجم:** الشخصية بنفس الحجم وخط القدمين كما في الصورة المرجعية، حتى لا تقفز عند الانتقال بين المقاطع.
