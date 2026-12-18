using System;

/// <summary>One step of a little story: a clip, the standing pause after it, and what she may say as it begins.</summary>
struct Step {
    public readonly int Clip, PauseMs;
    public readonly string Line;
    public Step(int clip, int pauseMs, string line) { Clip = clip; PauseMs = pauseMs; Line = line; }
}

/// <summary>
/// A little story she tells by herself when nothing is happening: two to four clips that belong together,
/// of one kind (calm, playful, ...), so that what she does reads as one piece of behaviour.
/// </summary>
sealed class Scene {
    public readonly string Name, Arabic;
    public readonly int Family, Only, Never, MinBond, MinEnergy;     // Only, Never: personalities, one bit each (0: no limit)
    public readonly Step[] Steps;
    public Scene(string name, string arabic, int family, int only, int never, int minBond, int minEnergy, params Step[] steps) {
        Name = name; Arabic = arabic; Family = family; Only = only; Never = never; MinBond = minBond; MinEnergy = minEnergy; Steps = steps;
    }
}

static class Scenes {
    /// <summary>A walk toward the side that has room; the step is left out where there is none.</summary>
    public const int Walk = -1;
    public const int MaxMs = 40000, MaxPauseMs = 4000;
    const int F = Mind.Family.Calm, P = Mind.Family.Playful, A = Mind.Family.Affectionate, R = Mind.Family.Restless,
        T = Mind.Family.Tired, S = Mind.Family.Sulky, W = Mind.Family.Focused;
    const int Timid = 1 << Mind.Timid, Sleepy = 1 << Mind.Sleepy, Diligent = 1 << Mind.Diligent;

    static Step C(int clip) { return new Step(clip, 0, null); }
    static Step C(int clip, int pauseMs) { return new Step(clip, pauseMs, null); }
    static Step C(int clip, int pauseMs, string line) { return new Step(clip, pauseMs, line); }

    // The rules these follow are checked one by one in Tests.Scenes: the seated clips (bored on her stool, sitting
    // on the ledge) come last or are followed by a standing pause; a laugh only after her joke; the open arms never
    // first; the mirror last or before something glad; nothing playful when tired or sulking; one line at most.
    public static readonly Scene[] All = {
        new Scene("calm_book", "شاي ثم كتاب", F, 0, 0, 0, 0, C(Act.Coffee, 2000), C(Act.Read, 0, "self_book")),
        new Scene("calm_look", "تتأمل ما حولها", F, 0, 0, 0, 0, C(Act.Curious, 2000, "self_look"), C(Act.Sit)),
        new Scene("calm_page", "صفحة ثم نظرة", F, 0, 0, 0, 0, C(Act.Read, 3000), C(Act.Curious)),
        new Scene("calm_hair", "ترتّب شعرها", F, 0, 0, 0, 0, C(Act.Curious, 2000), C(Act.Mirror)),
        new Scene("calm_stroll", "نزهة قصيرة", F, 0, Sleepy, 0, 0, C(Walk, 1000), C(Act.Curious, 0, "self_stroll")),

        new Scene("play_butterfly", "فراشة!", P, 0, 0, 0, 0, C(Act.Curious, 0, "self_butterfly"), C(Act.Butterfly), C(Act.Joke)),
        new Scene("play_chase", "تلاحق الفراشة", P, 0, 0, 0, 0, C(Act.Butterfly), C(Act.Joke, 0, "self_chase")),
        new Scene("play_giggle", "نكتة في بالها", P, 0, Timid, 0, 0, C(Act.Joke, 0, "self_giggle"), C(Act.Laugh)),
        new Scene("play_dance", "تدندن وترقص", P, 0, Timid | Sleepy, 0, 0, C(Act.Joke), C(Act.Dance, 0, "self_hum"), C(Act.Glad)),
        new Scene("play_mirror", "تتأكد من شكلها", P, 0, 0, 0, 0, C(Act.Mirror), C(Act.Glad, 0, "self_cute")),
        new Scene("play_win", "رقصة النصر", P, 0, Timid | Sleepy, 0, 45, C(Act.Butterfly), C(Act.Victory, 0, "self_win")),
        new Scene("play_show", "تستعرض ثم تضحك", P, 0, Timid, 0, 0, C(Act.Victory, 1500), C(Act.Joke, 0, "self_giggle")),

        new Scene("aff_glance", "نظرة خجولة إليك", A, 0, 0, 0, 0, C(Act.Curious, 2000), C(Act.Shy, 0, "self_glance")),
        new Scene("aff_near", "تبقى قريبة منك", A, 0, 0, 0, 0, C(Act.Shy, 2000), C(Act.Glad, 0, "self_near")),
        new Scene("aff_heart", "قلب لك", A, 0, 0, 50, 0, C(Act.Shy, 2000), C(Act.Heart, 0, "self_heart")),
        new Scene("aff_pretty", "تتزيّن لك", A, 0, 0, 60, 0, C(Act.Mirror), C(Act.Heart, 0, "self_pretty")),
        new Scene("aff_show", "تستعرض لك", A, 0, Timid, 40, 0, C(Act.Curious, 1500), C(Act.Victory, 0, "self_show")),

        new Scene("rest_spark", "تبحث عما تفعله", R, 0, 0, 0, 0, C(Act.Bored, 2000, "self_restless"), C(Act.Curious), C(Act.Butterfly)),
        new Scene("rest_snack", "استراحة صغيرة", R, 0, 0, 0, 0, C(Act.Curious, 2000), C(Act.Coffee, 0, "self_snack")),
        new Scene("rest_pace", "تتمشّى من الملل", R, 0, Sleepy, 0, 0, C(Act.Bored, 2000, "self_restless"), C(Walk), C(Act.Curious)),
        new Scene("rest_dance", "تسلّي نفسها", R, 0, Timid, 0, 45, C(Act.Bored, 2000), C(Act.Dance, 0, "self_fidget")),
        new Scene("rest_pose", "تجرّب وقفة جديدة", R, 0, Timid, 0, 45, C(Act.Curious, 1500), C(Act.Victory, 0, "self_fidget")),

        new Scene("tired_coffee", "تحتاج قهوة", T, 0, 0, 0, 0, C(Act.Bored, 2000), C(Act.Coffee, 0, "self_tired")),
        new Scene("tired_sit", "تجلس لترتاح", T, 0, 0, 0, 0, C(Act.Coffee, 3000), C(Act.Sit, 0, "self_tired")),
        new Scene("tired_read", "تقرأ وتغفو", T, 0, 0, 0, 0, C(Act.Read, 2000), C(Act.Bored, 0, "self_doze")),

        new Scene("sulk_book", "تنشغل بكتابها", S, 0, 0, 0, 0, C(Act.Read, 3000, "sulk"), C(Act.Bored)),
        new Scene("sulk_away", "تجلس بعيداً", S, 0, 0, 0, 0, C(Act.Curious, 3000), C(Act.Sit, 0, "self_sigh")),
        new Scene("sulk_cup", "كوب وصمت", S, 0, 0, 0, 0, C(Act.Coffee, 3000), C(Act.Bored)),

        new Scene("focus_study", "جلسة مذاكرة", W, 0, 0, 0, 0, C(Act.Read, 2000, "self_study"), C(Act.Curious), C(Act.Read)),
        new Scene("focus_break", "قهوة ثم كتاب", W, 0, 0, 0, 0, C(Act.Coffee, 2000), C(Act.Read)),
        new Scene("focus_lookup", "تبحث عن معلومة", W, 0, 0, 0, 0, C(Act.Curious, 0, "self_lookup"), C(Act.Read)),
        new Scene("focus_laptop", "مشروعها الصغير", W, Diligent, 0, 0, 0, C(Act.Coffee, 0, "self_project"), C(Act.Work)),
    };

    /// <summary>Clips that would wear thin if they came round often: after one, stories with it wait this long (ms).</summary>
    public static long Rest(int clip) {
        switch (clip) {
            case Act.Heart: case Act.Mirror: case Act.Work: return 10 * 60000;
            case Walk: return 6 * 60000;
            case Act.Dance: case Act.Victory: return 5 * 60000;
        }
        return 0;
    }

    public static int Find(string name) {
        for (int i = 0; i < All.Length; i++) if (All[i].Name == name) return i;
        return -1;
    }
}
