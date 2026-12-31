using System;

/// <summary>
/// One step of a little story: a clip, the standing pause after it, and what she may say as it begins.
/// HoldMs: how long she stays in it, for the clips that can be held (0: as long as it lasts by itself).
/// </summary>
struct Step {
    public readonly int Clip, HoldMs, PauseMs;
    public readonly string Line;
    public Step(int clip, int holdMs, int pauseMs, string line) { Clip = clip; HoldMs = holdMs; PauseMs = pauseMs; Line = line; }
}

/// <summary>
/// A little story she tells by herself when nothing is happening: two to four clips that belong together,
/// of one kind (calm, playful, ...), so that what she does reads as one piece of behaviour.
/// </summary>
sealed class Scene {
    public readonly string Name, Arabic;
    public readonly int Family, Only, Never, MinBond, MinEnergy;     // Only, Never: personalities, one bit each (0: no limit)
    public readonly Step[] Steps;
    /// <summary>The feelings it is told in, and those it is never told in: one bit for each Mind.Band (0: no limit).</summary>
    public int When { get; private set; }
    public int NotWhen { get; private set; }
    public Scene(string name, string arabic, int family, int only, int never, int minBond, int minEnergy, params Step[] steps) {
        Name = name; Arabic = arabic; Family = family; Only = only; Never = never; MinBond = minBond; MinEnergy = minEnergy; Steps = steps;
        foreach (Step step in steps) {
            if (Array.IndexOf(Scenes.Merry, step.Clip) >= 0) bright = true;
            if (Array.IndexOf(Scenes.Gloomy, step.Clip) >= 0) gloomy = true;
        }
    }
    readonly bool bright, gloomy;   // something in it is merry, or smiles; she droops in it
    public Scene In(int feelings) { When = feelings; return this; }
    public Scene NotIn(int feelings) { NotWhen = feelings; return this; }
    /// <summary>It suits this feeling. Whatever its kind, nothing with a merry clip in it is told while she is cross, sad or worn out, and nothing with a gloomy one while she is happy or excited.</summary>
    public bool Suits(int band) { return !(bright && (Scenes.Low & 1 << band) != 0) && !(gloomy && (Scenes.Glad & 1 << band) != 0) && (When == 0 || (When & 1 << band) != 0) && (NotWhen & 1 << band) == 0; }
}

static class Scenes {
    /// <summary>A walk toward the side that has room; the step is left out where there is none.</summary>
    public const int Walk = -1;
    public const int MaxMs = 40000, MaxPauseMs = 4000;
    public const int MaxLowMs = 50000, MaxHoldMs = 24000;      // the low kinds end in a seat she stays in for a while
    /// <summary>Told once, a story rests this long (ms). When nothing else is left to tell it comes round sooner, but never before the second number.</summary>
    public const long AgainMs = 20 * 60000, SoonestMs = 15 * 60000;
    /// <summary>The rest of a story that was told so often today: each time it rests a quarter longer, so that the favourites leave room for the others.</summary>
    public static long Again(int times, bool sooner) { return (sooner ? SoonestMs : AgainMs) * (4 + Math.Max(0, times - 1)) / 4; }
    const int F = Mind.Family.Calm, P = Mind.Family.Playful, A = Mind.Family.Affectionate, R = Mind.Family.Restless,
        T = Mind.Family.Tired, S = Mind.Family.Sulky, W = Mind.Family.Focused, B = Mind.Family.Blues, X = Mind.Family.Spirits;
    const int Timid = 1 << Mind.Timid, Gentle = Timid | 1 << Mind.Caring, Sleepy = 1 << Mind.Sleepy, Diligent = 1 << Mind.Diligent;
    /// <summary>The feelings in which nothing merry is told.</summary>
    public const int Low = 1 << Mind.Band.Cross | 1 << Mind.Band.Sad | 1 << Mind.Band.Tired;
    /// <summary>The feelings in which nothing gloomy is told.</summary>
    public const int Glad = 1 << Mind.Band.Happy | 1 << Mind.Band.Excited;
    const int Lonely = 1 << Mind.Band.Lonely;
    /// <summary>Merry clips, and those that smile: broadly at their end, or softly throughout (her seat on the shelf, the tilted head).</summary>
    public static readonly int[] Merry = { Act.Joke, Act.Dance, Act.Glad, Act.Heart, Act.Laugh, Act.Victory, Act.Cheer, Act.Butterfly, Act.Wink, Act.Chuckle, Act.GladBrief, Act.DanceBrief, Act.GreetBrief,
        Act.Pleased, Act.Mirror, Act.Coffee, Act.Read, Act.ReadAmused, Act.Curious, Act.Sit, Act.Perch, Act.Tilt, Act.Contented, Act.Giggle, Act.Demure, Act.Thrilled,
        Act.EmptyHand, Act.Tense };       // out of a match these two are a game of hers: never told while she is sad, worn out or cross

    /// <summary>On the stool, with her head down or near to tears; and the low looks she has on her feet.</summary>
    public static readonly int[] Gloomy = { Act.Bored, Act.Tearful, Act.Sigh, Act.Stare, Act.Breath, Act.Huff, Act.Dull, Act.Downcast, Act.Folded, Act.Sorrow };

    static Step C(int clip) { return new Step(clip, 0, 0, null); }
    static Step C(int clip, int pauseMs) { return new Step(clip, 0, pauseMs, null); }
    static Step C(int clip, int pauseMs, string line) { return new Step(clip, 0, pauseMs, line); }
    // Held: she stays in it for so long.
    static Step H(int clip, int holdMs) { return new Step(clip, holdMs, 0, null); }
    static Step H(int clip, int holdMs, int pauseMs) { return new Step(clip, holdMs, pauseMs, null); }
    static Step H(int clip, int holdMs, int pauseMs, string line) { return new Step(clip, holdMs, pauseMs, line); }

    // The rules these follow are checked one by one in Tests.Stories: a seat (the stool, the ledge) comes last, is
    // followed by a standing pause, or by more of the same seat; a laugh only after her joke or her book; the open arms
    // never first; the mirror last or before something glad; nothing playful when tired, sulking or sad, and no clip
    // there that ends in a broad smile; one line at most.
    public static readonly Scene[] All = {
        new Scene("calm_book", "شاي ثم كتاب", F, 0, 0, 0, 0, C(Act.Coffee, 2000), C(Act.Read, 0, "self_book")),
        new Scene("calm_look", "تتأمل ما حولها", F, 0, 0, 0, 0, C(Act.Curious, 2000, "self_look"), C(Act.Sit)),
        new Scene("calm_page", "صفحة ثم نظرة", F, 0, 0, 0, 0, C(Act.Read, 2500), C(Act.Glance, 1200), C(Act.Tilt)),
        new Scene("calm_hair", "ترتّب شعرها", F, 0, 0, 0, 0, C(Act.Hair, 1200), C(Act.Mirror), C(Act.Wink)),
        new Scene("calm_stroll", "نزهة قصيرة", F, 0, Sleepy, 0, 0, C(Walk, 1000), C(Act.Curious, 0, "self_stroll")),
        new Scene("calm_breeze", "هواء لطيف", F, 0, 0, 0, 0, C(Act.Tilt, 1500), C(Act.Hair, 1500, "self_breeze"), H(Act.Perch, 4500)),
        new Scene("calm_corner", "زاوية جديدة", F, 0, 0, 0, 0, C(Walk, 1200), C(Act.Sit, 0, "self_corner")),
        new Scene("calm_tea", "رشفة على مهل", F, 0, 0, 0, 0, C(Act.Coffee, 2000, "self_tea"), C(Act.Tilt)),
        new Scene("calm_funny", "صفحة مضحكة", F, 0, 0, 0, 0, C(Act.ReadAmused, 1200), C(Act.Chuckle, 0, "self_funny")).NotIn(Low),
        new Scene("calm_dream", "تسرح قليلاً", F, 0, 0, 0, 0, C(Act.Glance, 1500), H(Act.Perch, 4500, 2500), C(Act.Tilt, 0, "self_dream")),
        new Scene("calm_recall", "تذكّرت شيئاً", F, 0, 0, 0, 0, C(Act.Aside, 1000), C(Act.CuriousBrief, 1000), C(Act.Pleased, 0, "self_recall")),
        new Scene("calm_cloud", "تراقب الغيوم", F, 0, 0, 0, 0, C(Act.CuriousBrief, 1500, "self_cloud"), C(Act.Tilt, 1500), C(Act.Glance)),
        new Scene("calm_glad", "لحظة رضا", F, 0, 0, 0, 0, C(Act.Contented, 1500, "self_content"), C(Act.Glance, 1000), C(Act.Tilt)),
        new Scene("calm_tale", "كتاب يعجبها", F, 0, 0, 0, 0, C(Act.Read, 1500), C(Act.Contented, 0, "self_tale")),

        new Scene("play_butterfly", "فراشة!", P, 0, 0, 0, 0, C(Act.Curious, 0, "self_butterfly"), C(Act.Butterfly), C(Act.Joke)),
        new Scene("play_chase", "تلاحق الفراشة", P, 0, 0, 0, 0, C(Act.Butterfly), C(Act.Joke, 0, "self_chase")),
        new Scene("play_giggle", "نكتة في بالها", P, 0, Timid, 0, 0, C(Act.Joke, 0, "self_giggle"), C(Act.Laugh)),
        new Scene("play_dance", "تدندن وترقص", P, 0, Timid | Sleepy, 0, 0, C(Act.Tilt, 800), C(Act.Dance, 0, "self_hum"), C(Act.Glad)),
        new Scene("play_mirror", "تتأكد من شكلها", P, 0, 0, 0, 0, C(Act.Mirror), C(Act.Glad, 0, "self_cute")),
        new Scene("play_win", "رقصة النصر", P, 0, Timid | Sleepy, 0, 45, C(Act.Butterfly), C(Act.Victory, 0, "self_win")),
        new Scene("play_show", "تستعرض ثم تضحك", P, 0, Timid, 0, 0, C(Act.Victory, 1500), C(Act.Joke, 0, "self_giggle")),
        new Scene("play_wink", "غمزة ثم ضحكة", P, 0, 0, 0, 0, C(Act.Glance, 1000), C(Act.Wink, 800, "self_wink"), C(Act.Chuckle)),
        new Scene("play_peek", "من هناك؟", P, 0, 0, 0, 0, C(Act.Aside, 1000, "self_peek"), C(Act.CuriousBrief, 800), C(Act.Joke)),
        new Scene("play_steps", "خطوات على اللحن", P, 0, 0, 0, 0, C(Act.DanceBrief, 800, "self_steps"), C(Walk, 600), C(Act.GladBrief)),
        new Scene("play_riddle", "لغز وجوابه", P, 0, 0, 0, 0, C(Act.Puzzled, 800), C(Act.Pleased, 600, "self_riddle"), C(Act.GladBrief)),
        new Scene("play_tickle", "تضحك وحدها", P, 0, 0, 0, 0, C(Act.Chuckle, 1500, "self_tickle"), C(Act.Startled, 800), C(Act.Bashful)),
        new Scene("play_secret", "تضحك في سرّها", P, 0, 0, 0, 0, C(Act.Aside, 800), C(Act.Giggle, 1000, "self_secret"), C(Act.Wink)),

        // Near the user: the warm ones for when she is well, the quieter ones for when she misses them.
        new Scene("aff_glance", "نظرة خجولة إليك", A, 0, 0, 0, 0, C(Act.Warm, 1200), C(Act.Aside, 1000, "self_glance"), C(Act.Tilt)).NotIn(Low),
        new Scene("aff_near", "تبقى قريبة منك", A, 0, 0, 0, 0, C(Act.Demure, 1500), C(Act.Glad, 0, "self_near")).NotIn(Low),
        new Scene("aff_heart", "قلب لك", A, 0, 0, 30, 0, C(Act.Contented, 1500), C(Act.Heart, 0, "self_heart")).NotIn(Low),
        new Scene("aff_pretty", "تتزيّن لك", A, 0, 0, 40, 0, C(Act.Mirror), C(Act.Heart, 0, "self_pretty")).NotIn(Low),
        new Scene("aff_show", "تستعرض لك", A, 0, Timid, 20, 0, C(Act.CuriousBrief, 1500), C(Act.Victory, 0, "self_show")).NotIn(Low),
        new Scene("aff_wave", "تلويحة صغيرة لك", A, 0, 0, 0, 0, C(Act.Glance, 1000), C(Act.GreetBrief, 1200, "self_wave"), C(Act.Bashful)).NotIn(Low),
        new Scene("aff_caught", "أمسكتها تنظر إليك", A, 0, 0, 0, 0, C(Act.Tilt, 800), C(Act.Startled, 700, "self_caught"), C(Act.Bashful)).NotIn(Low),
        new Scene("aff_cozy", "وجودك يريحها", A, 0, 0, 0, 0, C(Act.Warm, 1500), C(Act.PatBrief, 0, "self_cozy")).NotIn(Low),
        new Scene("aff_lashes", "تنظر إليك ثم للأرض", A, 0, 0, 0, 0, C(Act.Glance, 1000), C(Act.Demure, 0, "self_shoes")).NotIn(Low),
        new Scene("aff_enough", "وجودك يكفيها", A, 0, 0, 0, 0, C(Act.Contented, 1200, "self_enough"), C(Act.Demure)).NotIn(Low),
        new Scene("aff_wait", "تنتظر التفاتة", A, 0, 0, 0, 0, C(Act.Longing, 2000), H(Act.Perch, 4500, 2500, "self_wait"), C(Act.Glance)).In(Lonely),
        new Scene("aff_far", "تنظر نحوك وتسكت", A, 0, 0, 0, 0, C(Act.Glance, 1500, "self_glance"), C(Act.Longing, 0), H(Act.Quiet, 10000)).In(Lonely),
        new Scene("aff_memory", "ذكرى جميلة", A, 0, 0, 0, 0, H(Act.Perch, 4500, 1500), C(Act.Warm, 1500, "self_memory"), H(Act.Stare, 10000)).In(Lonely),
        new Scene("aff_hello", "تلويحة خجولة", A, 0, 0, 0, 0, C(Act.GreetBrief, 1500, "self_hello"), C(Act.Bashful, 2000), H(Act.Perch, 4500)).In(Lonely),
        new Scene("aff_seat", "تحجز لك مكاناً", A, 0, 0, 0, 0, C(Walk, 1200), C(Act.Glance, 1000), C(Act.Sit, 0, "self_seat")).In(Lonely),
        new Scene("aff_quiet", "الغرفة هادئة", A, 0, 0, 0, 0, H(Act.Quiet, 10000, 0), C(Act.Longing, 1500, "self_quiet"), H(Act.Stare, 14000)).In(Lonely),
        new Scene("aff_page", "تقرأ لتملأ الوقت", A, 0, 0, 0, 0, H(Act.ReadQuiet, 9000, 2000), C(Act.Glance, 1500, "self_page"), H(Act.Perch, 4500)).In(Lonely),
        new Scene("aff_cup", "كوب واحد فقط", A, 0, 0, 0, 0, C(Act.CoffeeQuiet, 2000, "self_cup"), C(Act.Glance, 1500), H(Act.Stare, 12000)).In(Lonely),
        new Scene("aff_miss", "نفَس وانتظار", A, 0, 0, 0, 0, C(Act.Longing, 0), C(Act.Breath, 0, "self_quiet"), H(Act.Quiet, 9000)).In(Lonely),
        new Scene("aff_alone", "وحدها تنتظر", A, 0, 0, 0, 0, C(Act.Longing, 0, "self_quiet"), H(Act.Sorrow, 12000)).In(Lonely),

        new Scene("rest_spark", "تبحث عما تفعله", R, 0, 0, 0, 0, C(Act.Bored, 2000, "self_restless"), C(Act.CuriousBrief, 600), C(Act.Butterfly)).NotIn(Low),
        new Scene("rest_snack", "استراحة صغيرة", R, 0, 0, 0, 0, C(Act.Curious, 2000), C(Act.Coffee, 0, "self_snack")),
        new Scene("rest_pace", "تتمشّى من الملل", R, 0, Sleepy, 0, 0, H(Act.Stare, 8000, 2000, "self_restless"), C(Walk, 1000), C(Act.CuriousBrief)),
        new Scene("rest_dance", "تسلّي نفسها", R, 0, Timid, 0, 45, C(Act.Bored, 2000), C(Act.Dance, 0, "self_fidget")).NotIn(Low),
        new Scene("rest_pose", "تجرّب وقفة جديدة", R, 0, Timid, 0, 45, C(Act.Curious, 1500), C(Act.Victory, 0, "self_fidget")).NotIn(Low),
        new Scene("rest_sigh", "تنهيدة ملل", R, 0, 0, 0, 0, C(Act.Aside, 1500), C(Act.Sigh, 0, "self_restless"), H(Act.Stare, 14000)),
        new Scene("rest_hair", "تعبث بشعرها", R, 0, 0, 0, 0, C(Act.Hair, 1500, "self_strand"), C(Act.Aside, 1200), H(Act.Stare, 9000)),
        new Scene("rest_clock", "تعدّ الدقائق", R, 0, 0, 0, 0, H(Act.Quiet, 9000, 0), C(Act.Glance, 1500), C(Act.Aside, 0, "self_clock")),
        new Scene("rest_dull", "كتاب لا يشدّها", R, 0, 0, 0, 0, H(Act.ReadQuiet, 7000, 1800, "self_dull"), C(Act.Glance, 1500), H(Act.Stare, 8000)),
        new Scene("rest_loop", "رايحة جاية", R, 0, 0, 0, 0, C(Walk, 1000, "self_loop"), C(Act.Aside, 1200), C(Act.Puzzled)),
        new Scene("rest_idea", "فكرة... ثم لا", R, 0, 0, 0, 0, C(Act.Puzzled, 900), C(Act.Pleased, 900, "self_idea"), C(Act.Aside, 1500), H(Act.Stare, 8000)),
        new Scene("rest_sway", "تتمايل من الملل", R, 0, 0, 0, 0, C(Act.DanceBrief, 1500, "self_sway"), C(Act.Glance, 1500), H(Act.Perch, 4500)).NotIn(Low),
        new Scene("rest_cup", "كوب بلا سبب", R, 0, 0, 0, 0, C(Act.CoffeeQuiet, 1500, "self_nothing"), C(Act.Aside, 1500), C(Act.CuriousBrief)),
        new Scene("rest_roll", "زهقت من كل شيء", R, 0, 0, 0, 0, C(Act.Breath, 0), C(Act.Dull, 0, "self_roll"), H(Act.Quiet, 8000)),
        new Scene("rest_wait", "الوقت لا يمشي", R, 0, 0, 0, 0, H(Act.Quiet, 8000, 0), C(Act.Dull, 0, "self_clock"), C(Act.Aside)),

        new Scene("tired_coffee", "تحتاج قهوة", T, 0, 0, 0, 0, H(Act.Stare, 9000, 2000), C(Act.CoffeeQuiet, 0, "self_tired")),
        new Scene("tired_sit", "تجلس لترتاح", T, 0, 0, 0, 0, C(Act.CoffeeQuiet, 2500), C(Act.Sigh), H(Act.Stare, 20000, 0, "self_rest")),
        new Scene("tired_read", "تقرأ وتغفو", T, 0, 0, 0, 0, H(Act.ReadQuiet, 9000, 2000, "self_doze"), C(Act.PatBrief, 1500), H(Act.Stare, 14000)),
        new Scene("tired_sigh", "تنهيدة طويلة", T, 0, 0, 0, 0, C(Act.Drowsy, 1500), C(Act.Sigh, 0, "self_long"), H(Act.Stare, 14000)),
        new Scene("tired_eyes", "عيناها ثقيلتان", T, 0, 0, 0, 0, C(Act.Drowsy, 1500), C(Act.Hair, 1500), H(Act.Stare, 15000, 0, "self_eyes")),
        new Scene("tired_wake", "تحاول أن تصحو", T, 0, 0, 0, 0, C(Act.Hair, 1500), C(Act.Aside, 1500), C(Act.CoffeeQuiet, 0, "self_awake")),
        new Scene("tired_lost", "نسيت ما كانت تفعله", T, 0, 0, 0, 0, C(Act.Puzzled, 1500, "self_lost"), H(Act.Stare, 16000)),
        new Scene("tired_slow", "كل شيء على مهل", T, 0, 0, 0, 0, C(Act.CoffeeQuiet, 2500, "self_slow"), H(Act.ReadQuiet, 9000)),
        new Scene("tired_steps", "خطوتان ثم الكرسي", T, 0, 0, 0, 0, C(Walk, 1500), C(Act.Sigh, 0, "self_rest"), H(Act.Stare, 15000)),
        new Scene("tired_nod", "رأسها يميل", T, 0, 0, 0, 0, H(Act.Quiet, 8000, 0), C(Act.Drowsy, 1500, "self_eyes"), H(Act.Stare, 16000)),
        new Scene("tired_breath", "تلتقط أنفاسها", T, 0, 0, 0, 0, C(Walk, 0), C(Act.Breath, 0, "self_long"), H(Act.Quiet, 10000)),

        new Scene("sulk_book", "تنشغل بكتابها", S, 0, 0, 0, 0, H(Act.ReadQuiet, 10000, 0, "sulk"), C(Act.Sulk), H(Act.Stare, 10000)),
        new Scene("sulk_away", "تجلس بعيداً", S, 0, 0, 0, 0, H(Act.Away, 2500), H(Act.Stare, 18000, 0, "self_sigh")),
        new Scene("sulk_cup", "كوب وصمت", S, 0, 0, 0, 0, C(Act.CoffeeQuiet), H(Act.Away, 2500), H(Act.Stare, 14000)),
        new Scene("sulk_arms", "ذراعان مكتوفتان", S, 0, 0, 0, 0, C(Act.Sulk, 0, "sulk"), H(Act.Away, 2500)),
        new Scene("sulk_pout", "عبوس صغير", S, 0, Gentle, 0, 0, H(Act.Pout, 4000), H(Act.Stare, 12000)),
        new Scene("sulk_hair", "حتى شعرها!", S, 0, Gentle, 0, 0, C(Act.Hair, 1000), H(Act.Pout, 3500, 0, "self_hair")),
        new Scene("sulk_knot", "عقدة لا تنحلّ", S, 0, 0, 0, 0, H(Act.Puzzled, 4000, 0, "self_knot"), C(Act.Sulk)),
        new Scene("sulk_space", "تحتاج مساحة", S, 0, 0, 0, 0, C(Walk, 1500, "self_space"), C(Act.Sulk)),
        new Scene("sulk_silent", "تشيح وتسكت", S, 0, 0, 0, 0, H(Act.Away, 2500), H(Act.Quiet, 9000, 0), C(Act.CoffeeQuiet, 0, "self_calm")),
        new Scene("sulk_page", "الصفحة نفسها مرتين", S, 0, Gentle, 0, 0, H(Act.ReadQuiet, 7000), H(Act.Pout, 3500, 0, "self_page2")),
        new Scene("sulk_huff", "تكشيرة وصمت", S, 0, Gentle, 0, 0, H(Act.Huff, 5000, 0, "sulk"), H(Act.Quiet, 10000)),
        new Scene("sulk_count", "تعدّ للعشرة", S, 0, 0, 0, 0, C(Act.Breath), H(Act.Quiet, 9000), C(Act.CoffeeQuiet, 0, "self_calm")),
        new Scene("sulk_fold", "تكتّف يديها وتسكت", S, 0, Gentle, 0, 0, H(Act.Folded, 14000, 0, "self_fold"), H(Act.Quiet, 9000)),
        new Scene("sulk_melt", "زعلها يذوب بكوب", S, 0, Gentle, 0, 0, H(Act.Folded, 12000), C(Act.CoffeeQuiet, 0, "self_melt")),
        new Scene("sulk_far", "تبتعد وتكتّف", S, 0, Gentle, 0, 0, C(Walk, 0, "self_space"), H(Act.Folded, 14000)),

        new Scene("focus_study", "جلسة مذاكرة", W, 0, 0, 0, 0, C(Act.Read, 2000, "self_study"), C(Act.CuriousBrief)),
        new Scene("focus_break", "قهوة ثم كتاب", W, 0, 0, 0, 0, C(Act.Coffee, 2000), H(Act.ReadQuiet, 10000)),
        new Scene("focus_lookup", "تبحث عن معلومة", W, 0, 0, 0, 0, C(Act.Curious, 0, "self_lookup"), C(Act.Read)),
        new Scene("focus_laptop", "مشروعها الصغير", W, Diligent, 0, 0, 0, C(Act.Coffee, 1500, "self_project"), C(Act.Work)),
        new Scene("focus_notes", "تراجع ما حفظته", W, 0, 0, 0, 0, C(Act.Puzzled, 1000, "self_notes"), H(Act.ReadQuiet, 9000, 1500), C(Act.Pleased)),
        new Scene("focus_solve", "مسألة صعبة", W, 0, 0, 0, 0, C(Act.Think, 600), C(Act.Pleased, 0, "self_solved")),
        new Scene("focus_chapter", "فصل كامل", W, 0, 0, 0, 0, C(Act.Hair, 1000), H(Act.Read, 20000, 0, "self_chapter")),
        new Scene("focus_plan", "تخطّط ليومها", W, 0, 0, 0, 0, C(Act.Aside, 1000), C(Act.CuriousBrief, 1200, "self_plan"), C(Act.Tilt)),
        new Scene("focus_ready", "تستعد للبدء", W, 0, 0, 0, 0, C(Act.Puzzled, 1000), C(Act.Hair, 1200), C(Act.CoffeeQuiet, 0, "self_ready")),

        new Scene("blue_quiet", "تجلس مع أفكارها", B, 0, 0, 0, 0, H(Act.Tearful, 5000, 0, "self_blue"), C(Act.Sigh), H(Act.Stare, 18000)),
        new Scene("blue_sigh", "تنهيدة وصمت", B, 0, 0, 0, 0, C(Act.Sigh, 0, "self_sigh"), H(Act.Stare, 20000)),
        new Scene("blue_cup", "كوب يواسيها", B, 0, 0, 0, 0, C(Act.CoffeeQuiet, 2500, "self_warmcup"), H(Act.Stare, 14000)),
        new Scene("blue_book", "تقرأ لتنسى", B, 0, 0, 0, 0, H(Act.ReadQuiet, 12000, 2500, "self_forget"), H(Act.Stare, 14000)),
        new Scene("blue_far", "شاردة بعيداً", B, 0, 0, 0, 0, C(Act.Glance, 1800), H(Act.Stare, 20000, 0, "self_far")),
        new Scene("blue_walk", "تمشي لتهدأ", B, 0, 0, 0, 0, C(Walk, 0, "self_walk"), H(Act.Quiet, 14000)),
        new Scene("blue_mind", "شيء في بالها", B, 0, 0, 0, 0, C(Act.Puzzled, 2000), H(Act.Tearful, 6000, 0, "self_mind")),
        new Scene("blue_try", "تحاول أن تبتسم", B, 0, 0, 0, 0, H(Act.Tearful, 5000, 2500), C(Act.Warm, 0, "self_okay")),
        new Scene("blue_hair", "ترتّب نفسها ببطء", B, 0, 0, 0, 0, C(Act.Hair, 2000), H(Act.Stare, 15000, 0, "self_sigh")),
        new Scene("blue_stop", "تتوقف عند سطر", B, 0, 0, 0, 0, H(Act.ReadQuiet, 7000, 2000), C(Act.Sigh, 0, "self_line"), H(Act.Stare, 12000)),
        new Scene("blue_tears", "دمعة على الطرف", B, 0, 0, 0, 0, C(Act.Breath), H(Act.Downcast, 6000, 0, "self_mind"), H(Act.Quiet, 10000)),
        new Scene("blue_stand", "تقف وحدها قليلاً", B, 0, 0, 0, 0, H(Act.Quiet, 8000), H(Act.Downcast, 6000, 0, "self_blue"), H(Act.Stare, 12000)),
        new Scene("blue_hands", "يداها معاً", B, 0, 0, 0, 0, H(Act.Sorrow, 14000, 0, "self_hands"), C(Act.Breath), H(Act.Quiet, 8000)),
        new Scene("blue_ground", "عيناها على الأرض", B, 0, 0, 0, 0, C(Walk, 0, "self_walk"), H(Act.Sorrow, 14000)),
        new Scene("blue_comfort", "تبحث عن دفء", B, 0, 0, 0, 0, H(Act.Sorrow, 12000), C(Act.CoffeeQuiet, 0, "self_warmcup")),

        new Scene("high_party", "حفلة صغيرة", X, 0, Timid | Sleepy, 0, 45, C(Act.Dance, 0, "self_party"), C(Act.GladBrief, 600), C(Act.Victory)).NotIn(Lonely),
        new Scene("high_still", "لا تستطيع الوقوف ساكنة", X, 0, 0, 0, 0, C(Act.DanceBrief, 500, "self_still"), C(Walk, 500), C(Act.DanceBrief)).NotIn(Lonely),
        new Scene("high_cheer", "تشجّع نفسها", X, 0, 0, 0, 0, C(Act.Pleased, 500), C(Act.Cheer, 800, "self_cheer"), C(Act.Chuckle)),
        new Scene("high_idea", "فكرة رائعة!", X, 0, 0, 0, 0, C(Act.CuriousBrief, 600), C(Act.GladBrief, 600, "self_brilliant"), C(Act.DanceBrief)),
        new Scene("high_show", "عرض كامل", X, 0, Timid | Sleepy, 0, 45, C(Act.Victory, 1000, "self_stage"), C(Act.Dance)).NotIn(Lonely),
        new Scene("high_joke", "نكتة أحلى من قبلها", X, 0, 0, 0, 0, C(Act.Joke, 0, "self_better"), C(Act.Laugh, 600), C(Act.GladBrief)),
        new Scene("high_race", "تسابق الفراشة", X, 0, 0, 0, 0, C(Act.DanceBrief, 500), C(Act.Butterfly, 0, "self_race"), C(Act.Glad)),
        new Scene("high_mirror", "جاهزة لكل شيء", X, 0, 0, 0, 0, C(Act.Mirror), C(Act.Wink, 600, "self_set"), C(Act.GladBrief)),
        new Scene("high_song", "أغنيتها المفضلة", X, 0, Timid, 0, 0, C(Act.Tilt, 600), H(Act.Dance, 13000, 0, "self_song"), C(Act.Bashful)),
        new Scene("high_light", "قلبها خفيف", X, 0, 0, 0, 0, C(Act.Pleased, 600), C(Act.GladBrief, 800, "self_light"), C(Act.Chuckle)),
        new Scene("high_news", "عندها خبر حلو", X, 0, 0, 0, 0, C(Act.GreetBrief, 600, "self_news"), C(Act.Wink, 800), C(Act.Glad)),
        new Scene("high_clap", "تصفّق من الفرح", X, 0, 0, 0, 0, C(Act.Pleased, 500), C(Act.Thrilled, 0, "self_clap")),
        new Scene("high_best", "لا تتمالك نفسها", X, 0, 0, 0, 0, H(Act.Thrilled, 12000, 600, "self_burst"), C(Act.Giggle)),
        // Out of a match: her hand misses its sword, and she follows a game nobody else can see.
        new Scene("high_hand", "يدها تشتاق للسيف", X, 0, 0, 0, 0, C(Act.Pleased, 500), C(Act.EmptyHand, 600, "self_hand"), C(Act.Giggle)).NotIn(Lonely),
        new Scene("play_hand", "أين سيفي؟", P, 0, 0, 0, 0, C(Act.CuriousBrief, 500), C(Act.EmptyHand, 0, "self_hand")).NotIn(Lonely),
        new Scene("calm_tense", "تتابع مباراة في خيالها", F, 0, 0, 0, 0, C(Act.Tilt, 600), H(Act.Tense, 8000, 600, "self_tense"), C(Act.Pleased)).NotIn(Lonely),
    };

    /// <summary>Clips that would wear thin if they came round often: after one, stories with it wait this long (ms).</summary>
    public static long Rest(int clip) {
        switch (clip) {
            case Act.Heart: case Act.Mirror: case Act.Work: case Act.ReadAmused: return 10 * 60000;
            case Walk: case Act.Cheer: return 6 * 60000;
            case Act.Joke: return 4 * 60000;
            case Act.Thrilled: case Act.Dance: case Act.Victory: case Act.Read: case Act.Coffee: return 5 * 60000;
            case Act.Curious: case Act.Butterfly: case Act.Laugh: case Act.ReadQuiet: case Act.CoffeeQuiet: return 3 * 60000;
        }
        return 0;
    }

    /// <summary>Everyday clips: their rest gives way when nothing else is left to tell. The others are kept rare whatever happens.</summary>
    public static bool Common(int clip) { return clip != Walk && Rest(clip) > 0 && Rest(clip) <= 5 * 60000 && clip != Act.Dance && clip != Act.Victory; }

    public static int Find(string name) {
        for (int i = 0; i < All.Length; i++) if (All[i].Name == name) return i;
        return -1;
    }
}