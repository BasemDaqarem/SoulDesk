using System;
using System.Globalization;

/// <summary>The clips, by what they show. The numbers are the asset file names.</summary>
static class Act {
    public const int Idle = 1, Work = 2, Think = 3, Celebrate = 4, Error = 5, Scold = 6, Heart = 7, Drag = 8,
        Bored = 9, Sleep = 10, Wake = 11, WalkRight = 12, Coffee = 13, Butterfly = 14, Sit = 15, Curious = 16,
        Greet = 17, Dance = 18, WalkLeft = 19, Shy = 20, Joke = 21, Pat = 22, Watch = 23, Cheer = 24,
        Copy = 25, Paste = 26, Read = 27, Mirror = 28, Laugh = 29, Glad = 30, Fight = 31;
    public const int Count = 31;
    public static readonly string[] Names = ("|وقوف|عمل|تفكير|احتفال|خطأ|عتاب|قلب|سحب|ملل|نوم|استيقاظ|مشي يمين|قهوة|فراشة|جلوس|فضول|ترحيب|رقصة|مشي يسار|خجل|مزح|تربيت|مشاهدة|تشجيع|نسخ|لصق|قراءة|مرآة|ضحك|فرحة|تدريب بالسيف").Split('|');

    public static bool IsWalk(int clip) { return clip == WalkRight || clip == WalkLeft; }

    /// <summary>The part of a clip that is played (walking clips have a run-up that is skipped).</summary>
    public static void Range(int clip, int count, out int first, out int end) {
        first = 0; end = count;
        if (IsWalk(clip)) { first = 41; end = Math.Min(205, count); }
        // These stand still before they begin: they start a quarter of a second before the first movement.
        else if (clip == Celebrate || clip == Heart) first = 22;
        else if (clip == Error) first = 20;
        else if (clip == Scold) first = 28;
        else if (clip == Pat) first = 8;
        else if (clip == Fight) end = Math.Min(238, count);
        else if (clip == Cheer) end = Math.Min(160, count);      // after this the camera of the clip jumps closer and her feet leave the picture
        first = Math.Min(first, count - 1);
    }

    /// <summary>One full stride of the walking clips, in frames: after this many the pose is the same again.</summary>
    public const int StrideFrames = 109;

    /// <summary>
    /// Clips whose end does not match their beginning are not restarted when they repeat: they are played
    /// forward and then backward between two frames, so there is never a jump, for as long as they are held.
    /// (Standing needs none of this: its clip is a true loop, the last frame leads into the first.)
    /// </summary>
    public static bool Swing(int clip, int count, out int from, out int to) {
        from = 0; to = 0;
        switch (clip) {
            case Work: from = 55; to = 465; break;
            case Sleep: from = 93; to = 145; break;
            case Drag: from = 40; to = 152; break;
            default: return false;
        }
        to = Math.Min(to, count - 1);
        return to > from;
    }

    /// <summary>The part that repeats while the clip is held (working, sleeping, being carried, dancing, watching).</summary>
    public static bool Loop(int clip, int count, out int from, out int to) {
        from = 0; to = count;
        if (clip == Work) { from = 38; to = Math.Min(465, count); return true; }
        if (clip == Sleep) { from = 73; to = Math.Min(151, count); return true; }
        if (clip == Dance) { from = 40; to = Math.Min(152, count); return true; }      // the dancing itself, without the standing at both ends
        return clip == Drag || clip == Watch;
    }
}

/// <summary>Where on the figure the pointer is.</summary>
enum Zone { Head, Body, Legs }

/// <summary>
/// Her inner state. Feelings of the moment fade over minutes, the mood under them moves over hours,
/// three needs (rest, company, something to do) grow with time and are met by what happens, and the
/// bond grows over days. Everything that happens to her goes through Feel, which also remembers why.
/// </summary>
sealed class Mind {
    public const int Joy = 0, Energy = 1, Irk = 2, Company = 3, Boredom = 4, Bond = 5, Levels = 6;
    public static readonly string[] LevelNames = { "المزاج", "الطاقة", "الانزعاج", "الحاجة إليك", "الملل", "الأُلفة" };
    public static readonly string[] Personalities = "ديناميكية|خجولة|مرحة|حنونة|مزاجية|مجتهدة|نعسانة".Split('|');
    public const int Dynamic = 0, Timid = 1, Cheerful = 2, Caring = 3, Moody = 4, Diligent = 5, Sleepy = 6;

    /// <summary>What is going on around her while time passes.</summary>
    public static class Doing { public const int Present = 0, Away = 1, Resting = 2, Working = 3, Watching = 4, Playing = 5; }

    /// <summary>How she feels, in a word. The later ones win over the earlier ones.</summary>
    public static class Band {
        public const int Calm = 0, Happy = 1, Excited = 2, Bored = 3, Lonely = 4, Sad = 5, Tired = 6, Cross = 7;
        public static readonly string[] Names = { "هادئة", "سعيدة", "متحمسة", "ضجرانة", "مشتاقة", "حزينة", "متعبة", "منزعجة" };
        public static readonly string[] English = { "calm", "happy", "excited", "bored", "lonely", "sad", "tired", "cross" };
        internal static readonly string[] Tone = { null, "up", "up", null, "lonely", "low", "sleepy", "cross" };
    }

    /// <summary>The kinds of things she does by herself; her feelings decide which kind fits now.</summary>
    public static class Family {
        public const int Calm = 0, Playful = 1, Affectionate = 2, Restless = 3, Tired = 4, Sulky = 5, Focused = 6, Count = 7;
        public static readonly string[] Names = { "الهدوء", "اللعب", "القرب منك", "الحركة", "الراحة", "العزلة", "العمل" };
        public static readonly string[] English = { "calm", "playful", "affectionate", "restless", "tired", "sulky", "focused" };
    }

    /// <summary>What can happen to her.</summary>
    public static class Ev {
        public const int TaskStart = 0, TaskDone = 1, TaskFail = 2, Waiting = 3, Tap = 4, DoubleTap = 5, TapPlay = 6, TooMany = 7, Stroke = 8, Held = 9,
            Shaken = 10, Woken = 11, Back = 12, Music = 13, Video = 14, Small = 15, Good = 16, Bad = 17, Battery = 18, GameStart = 19, Kill = 20,
            AllyKill = 21, Big = 22, Died = 23, DiedFunny = 24, Aced = 25, Won = 26, Lost = 27, Ended = 28, Special = 29, NewDay = 30, Count = 31;
        public static readonly string[] Names = {
            "بدأت مهمة", "انتهت مهمة", "فشلت مهمة", "المساعد ينتظرك", "نقرة", "نقرتان", "لعب معها", "نقرات كثيرة", "مسح على رأسها", "ضغطة طويلة",
            "هزّة", "أُوقظت من نومها", "عودتك", "موسيقى", "فيديو", "شيء جديد على الجهاز", "خبر جيد", "خبر سيئ", "البطارية ضعيفة", "بدأت مباراة", "قتلت خصماً",
            "زميلك قتل خصماً", "لحظة كبيرة في المباراة", "متّ في المباراة", "متّ مرة أخرى", "أُبيد فريقك", "فوز", "خسارة", "انتهت المباراة", "يوم مميز", "يوم جديد معاً" };
    }

    // What each event does: joy of the moment, the slow mood, irritation, need for company, boredom, bond.
    static readonly double[,] effect = {
        { 0, 0, 0, 0, -10, 0 }, { 10, 1.5, -8, 0, -15, .2 }, { -8, -1.5, 12, 0, 0, 0 }, { 0, 0, 0, 0, -5, 0 }, { 3, 0, 0, -8, -6, .1 },
        { 5, 0, 0, -12, -8, .25 }, { 4, 0, 0, -10, -12, .1 }, { -6, 0, 18, 0, -5, -.5 }, { 8, 0, -3, -20, -8, .5 }, { 3, 0, 0, -10, -5, 0 },
        { -5, 0, 14, 0, 0, -.3 }, { 0, 0, 5, 0, 0, 0 }, { 4, 0, 0, -25, -10, 0 }, { 4, 0, 0, 0, -5, 0 }, { 2, 0, 0, 0, -10, 0 },
        { 1, 0, 0, 0, -5, 0 }, { 3, 0, 0, 0, 0, 0 }, { -4, 0, 0, 0, 0, 0 }, { 0, 0, 3, 0, 0, 0 }, { 4, 0, 0, 0, -15, 0 }, { 4, 0, 0, 0, 0, 0 },
        { 2, 0, 0, 0, 0, 0 }, { 6, 0, 0, 0, 0, 0 }, { -3, 0, 0, 0, 0, 0 }, { 1, 0, 0, 0, 0, 0 }, { -4, 0, 0, 0, 0, 0 }, { 10, 1, 0, 0, 0, 0 },
        { -8, -1, 3, 0, 0, 0 }, { 2, 0, 0, 0, 0, 0 }, { 12, 2, 0, 0, 0, 1 }, { 0, 0, 0, 0, 0, 1 } };
    static readonly string[] effectNames = { "سعادة", "مزاج", "انزعاج", "حاجة إليك", "ملل", "أُلفة" };

    // A personality is one row: resting mood, how strongly good and bad things land, how easily and how long she is
    // irritated (half-life in minutes), how fast she tires (per hour awake), how late her night is (hours),
    // how slowly she gets bored (hours of nothing happening), taps she puts up with, how slowly she drifts off when left alone,
    // how much she blames a failed task, the irritation at which a tap is answered crossly, and plain drowsiness.
    const int TBase = 0, TJoyGain = 1, THurt = 2, TIrkGain = 3, TIrkHalf = 4, TTire = 5, TOwl = 6, TBore = 7, TPatience = 8, TCalm = 9, TBlame = 10, TCrossAt = 11, TDrowsy = 12;
    static readonly double[,] trait = {
        { 55, 1.0, 1.0, 1.0, 5, 3.5, 0, 2.0, 4, 1.00, 1.0, 55, 0 },
        { 50, 0.9, 1.3, 0.6, 3, 3.5, 0, 3.0, 3, 1.15, 0.4, 70, 0 },
        { 68, 1.3, 0.6, 0.6, 2, 3.0, .5, 1.2, 6, 0.80, 0.8, 65, 0 },
        { 60, 1.1, 1.0, 0.5, 3, 3.5, 0, 3.0, 5, 1.00, 0.3, 65, 0 },
        { 42, 0.8, 1.4, 1.5, 12, 4.0, 0, 2.2, 2, 1.05, 1.5, 42, 0 },
        { 52, 1.0, 1.0, 1.0, 6, 3.0, -1, 4.0, 4, 1.35, 1.2, 55, 0 },
        { 52, 0.9, 0.9, 0.8, 4, 5.5, 1, 5.0, 4, 0.65, 0.8, 60, 22 } };
    // How much each personality leans to each family (calm, playful, affectionate, restless, tired, sulky, focused).
    static readonly double[,] lean = {
        { 1, 1.1, 1, 1.1, 1, 1, 1 }, { 1.3, .7, 1.1, .7, 1, 1, 1 }, { .7, 1.5, 1.1, 1.2, .8, .6, .9 }, { 1, .9, 1.6, .8, 1, .7, 1 },
        { .9, .8, .7, 1, 1.1, 1.6, 1 }, { 1, .7, .8, .8, .9, 1, 1.6 }, { 1.1, .7, 1, .6, 1.6, 1, .8 } };
    static readonly int[][] members = {
        new[] { Act.Curious, Act.Mirror, Act.Read, Act.Sit },
        new[] { Act.Butterfly, Act.Joke, Act.Dance, Act.Glad, Act.Mirror },
        new[] { Act.Heart, Act.Shy, Act.Glad },
        new[] { Act.WalkRight, Act.WalkLeft, Act.Butterfly, Act.Curious, Act.Coffee },
        new[] { Act.Sit, Act.Coffee, Act.Bored },
        new[] { Act.Bored, Act.Sit },
        new[] { Act.Read, Act.Work, Act.Coffee } };
    /// <summary>One thing that moved her, for the panel.</summary>
    public struct Cause { public DateTime At; public int Ev, Field, Count; public double Delta; }

    double joy, irk, mood = 55, fatigue = 25, company = 30, boredom = 20, bond = 20;
    double heat, wins;              // recent failures and successes, fading
    double bondToday; int bondDay;  // the bond grows by a few points a day at most
    bool failedLately; DateTime failedAt;
    int band;
    readonly Cause[] causes = new Cause[6];
    int causeCount;
    readonly int[] recent = new int[5];
    readonly long[] readyAt = new long[Act.Count + 1];
    readonly Random random;
    int personality, stage;         // stage: 0 fresh, 1 fidgeted, 2 sat down, 3 fell asleep
    long lastStroke = long.MinValue / 2;

    /// <summary>The local time. Replaced by the trial and the simulation, so results do not depend on when they run.</summary>
    public Func<DateTime> Clock = () => DateTime.Now;

    public Mind(Random random) { this.random = random; ForgetStories(); }
    public int Personality { get { return personality; } }
    double T(int column) { return trait[personality, column]; }
    static double Clamp(double v, double low, double high) { return v < low ? low : v > high ? high : v; }

    /// <summary>The six levels the panel shows, 0 to 100.</summary>
    public int Get(int i) { return (int)Math.Round(Level(i)); }
    double Level(int i) {
        switch (i) {
            case Joy: return Clamp(mood + joy, 0, 100);
            case Energy: {
                DateTime t = Clock();
                double night = 100 * Math.Max(0, Math.Cos(2 * Math.PI * (t.Hour + t.Minute / 60.0 - 3.5 - T(TOwl)) / 24));     // deepest at half past three
                return 100 - Clamp(.8 * fatigue + .4 * night + T(TDrowsy), 0, 100);
            }
            case Irk: return irk;
            case Company: return company;
            case Boredom: return boredom;
            default: return bond;
        }
    }

    public void Select(int kind) {
        int old = personality;
        personality = Math.Max(0, Math.Min(Personalities.Length - 1, kind)); stage = 0;
        mood = Clamp(mood + trait[personality, TBase] - trait[old, TBase], 0, 100);     // the feelings stay; the temperament under them changes
    }

    /// <summary>For the checks: back to this personality's rest, keeping the bond.</summary>
    public void Settle() {
        joy = irk = heat = wins = 0; mood = T(TBase); fatigue = 25; company = 30; boredom = 20; band = 0; stage = 0; failedLately = false;
        causeCount = 0; Array.Clear(recent, 0, recent.Length); Array.Clear(readyAt, 0, readyAt.Length);
        ForgetStories();
    }

    /// <summary>For the checks: sets one level directly (Energy is set through tiredness).</summary>
    public void Put(int level, double value) {
        switch (level) {
            case Joy: joy = Clamp(value - mood, -50, 50); break;
            case Energy: fatigue = Clamp(value, 0, 100); break;
            case Irk: irk = value; break;
            case Company: company = value; break;
            case Boredom: boredom = value; break;
            default: bond = value; break;
        }
    }

    // ------------------------------------------------------------------ time

    /// <summary>Lets this much time pass. The result is the same whether it comes in two-second ticks or as one night.</summary>
    public void Advance(double seconds, int doing) {
        if (!(seconds > 0)) return;
        seconds = Math.Min(seconds, 30 * 86400.0);
        while (seconds > 0) { double step = Math.Min(seconds, 600); Step(step, doing); seconds -= step; }
    }

    void Step(double dt, int doing) {
        double hours = dt / 3600;
        bool resting = doing == Doing.Resting, busy = doing == Doing.Working || doing == Doing.Watching || doing == Doing.Playing;
        joy *= Math.Exp(-dt * .6931 / 240);                               // a feeling of the moment is half gone in four minutes
        irk *= Math.Exp(-dt * .6931 / (T(TIrkHalf) * 60));
        heat *= Math.Exp(-dt / 900); wins *= Math.Exp(-dt / 3600);
        if (resting) fatigue -= 40 * hours * (personality == Sleepy ? .7 : 1);
        else fatigue += T(TTire) * hours * (doing == Doing.Working || doing == Doing.Playing ? 1.3 : 1);
        fatigue = Clamp(fatigue, 0, 100);
        // Alone, she comes to miss the user over a few hours; with the user there, the need settles low by itself.
        bool alone = resting || doing == Doing.Away;
        double want = alone ? 100 : 30;
        company = want + (company - want) * Math.Exp(-hours / (alone ? 3 : 1));
        if (resting) boredom = 20 + (boredom - 20) * Math.Exp(-hours / .5);
        else if (busy) boredom *= Math.Exp(-dt / 300);
        else if (doing == Doing.Present) boredom = 75 + (boredom - 75) * Math.Exp(-hours / T(TBore));       // hours of nothing happening; with nobody there she is lonely, not bored
        // The mood returns to her temperament, lowered a little by needs that go unmet for long.
        double unmet = Math.Min(15, .2 * Math.Max(0, company - 60) + .15 * Math.Max(0, boredom - 60) + .2 * Math.Max(0, 30 - Level(Energy)));
        double home = T(TBase) - unmet;
        mood = home + (mood - home) * Math.Exp(-hours / (personality == Moody ? 1.5 : 3));
    }

    // ------------------------------------------------------------------ what happens to her

    void Grow(double amount) {
        if (amount <= 0) { bond = Clamp(bond + amount, 0, 100); return; }
        DateTime today = Clock().Date;
        int day = today.Year * 10000 + today.Month * 100 + today.Day;
        if (day != bondDay) { bondDay = day; bondToday = 0; }
        amount = Math.Min(amount, 3 - bondToday);                         // closeness takes weeks, not an afternoon of clicking
        if (amount <= 0) return;
        bondToday += amount; bond = Clamp(bond + amount, 0, 100);
    }

    /// <summary>Something happened: it changes how she feels, by her personality and her present state.</summary>
    public void Feel(int ev) {
        if (ev < 0 || ev >= Ev.Count) return;
        double j = effect[ev, 0], m = effect[ev, 1], i = effect[ev, 2], c = effect[ev, 3], b = effect[ev, 4], g = effect[ev, 5];
        switch (ev) {
            case Ev.TaskStart: stage = 0; break;
            case Ev.TaskDone: stage = 0; j /= 1 + .2 * wins; wins++; failedLately = false; break;         // the tenth success of the hour is less of a thrill than the first
            case Ev.TaskFail: stage = 0; i = i * T(TBlame) * Math.Pow(1.3, Math.Min(6, heat)) / Math.Max(.01, T(TIrkGain)); heat++; failedLately = true; failedAt = Clock(); break;
            case Ev.Tap: if (irk >= 30) { j = 0; g = 0; c = -4; } break;     // a poke while she is cross is no comfort
            case Ev.Stroke: irk *= .6; break;                                // soothing
            case Ev.Woken: if (Level(Energy) >= 30) i = 0; break;
            case Ev.Back: j = 4 * company / 50; break;                       // the more she missed the user, the happier the return
        }
        j *= j > 0 ? T(TJoyGain) : T(THurt);
        if (i > 0) i *= T(TIrkGain);
        double before = bond;
        joy = Clamp(joy + j, -50, 50);
        mood = Clamp(mood + m, 0, 100);
        irk = Clamp(irk + i, 0, 100);
        company = Clamp(company + c, 0, 100);
        boredom = Clamp(boredom + b, 0, 100);
        Grow(g);
        // Why she feels as she does: the strongest of the effects, remembered for the panel.
        double[] moved = { j, m, i, c, b, bond - before };
        int field = 0;
        for (int k = 1; k < moved.Length; k++) if (Math.Abs(moved[k]) * (k == 5 ? 8 : 1) > Math.Abs(moved[field]) * (field == 5 ? 8 : 1)) field = k;
        if (Math.Abs(moved[field]) < .05) return;
        DateTime at = Clock();
        if (causeCount > 0 && causes[0].Ev == ev && causes[0].Field == field && (at - causes[0].At).TotalMinutes < 3) {
            causes[0].Count++; causes[0].Delta += moved[field]; causes[0].At = at;
            return;
        }
        Array.Copy(causes, 0, causes, 1, causes.Length - 1);
        causes[0] = new Cause { At = at, Ev = ev, Field = field, Count = 1, Delta = moved[field] };
        if (causeCount < causes.Length) causeCount++;
    }

    public int CauseCount { get { return causeCount; } }
    public Cause CauseAt(int i) { return causes[i]; }
    /// <summary>"task finished · joy +10 · 3 min ago", in the panel's language.</summary>
    public string CauseText(int i) {
        Cause c = causes[i];
        int minutes = (int)Math.Max(0, (Clock() - c.At).TotalMinutes);
        string size = (c.Delta > 0 ? "+" : "\u2212") + Math.Abs(c.Delta).ToString(Math.Abs(c.Delta) < 1 ? "0.#" : "0", CultureInfo.InvariantCulture);
        return Ev.Names[c.Ev] + (c.Count > 1 ? " ×" + c.Count : "") + " · " + effectNames[c.Field] + " " + size + " · " + (minutes < 1 ? "الآن" : minutes < 60 ? "منذ " + minutes + " د" : "منذ " + minutes / 60 + " س");
    }

    // ------------------------------------------------------------------ how it shows

    bool Enters(int b) {
        switch (b) {
            case Band.Cross: return irk >= 45;
            case Band.Tired: return Level(Energy) <= 25;
            case Band.Sad: return Level(Joy) <= 30;
            case Band.Lonely: return company >= 70 && bond >= 15;
            case Band.Bored: return boredom >= 65;
            case Band.Excited: return Level(Joy) >= 75 && Level(Energy) >= 60;
            case Band.Happy: return Level(Joy) >= 62;
        }
        return false;
    }
    bool Stays(int b) {         // a little past the way in, so the word does not flicker
        switch (b) {
            case Band.Cross: return irk >= 37;
            case Band.Tired: return Level(Energy) <= 33;
            case Band.Sad: return Level(Joy) <= 38;
            case Band.Lonely: return company >= 62 && bond >= 15;
            case Band.Bored: return boredom >= 57;
            case Band.Excited: return Level(Joy) >= 67 && Level(Energy) >= 52;
            case Band.Happy: return Level(Joy) >= 57;
        }
        return false;
    }

    /// <summary>How she feels right now, as one of the bands.</summary>
    public int Feeling {
        get {
            for (int b = Band.Cross; b > Band.Calm; b--)
                if (Enters(b) || (band == b && Stays(b))) { band = b; return b; }
            band = Band.Calm;
            return band;
        }
    }

    /// <summary>The colour her words take from her feeling: "up", "low", "lonely", "sleepy", "cross", or none.</summary>
    public string Tone { get { return Band.Tone[Feeling]; } }

    /// <summary>How well a kind of self-chosen behaviour fits her now, 0 to 1.</summary>
    public double Fit(int family, bool working) { return Clamp(Rank(family, working), 0, 1); }

    /// <summary>The same before it is cut off at 1: a personality's leaning still tells two full fits apart.</summary>
    double Rank(int family, bool working) {
        double e = Level(Energy), j = Level(Joy), v;
        switch (family) {
            case Family.Tired: v = (45 - e) / 30; break;
            case Family.Sulky: v = Math.Max((irk - 20) / 40, (35 - j) / 25); break;
            case Family.Restless: v = e < 25 ? 0 : (boredom - 35) / 40; break;
            case Family.Affectionate: v = Math.Max(0, (company - 40) / 40) * .8 + bond / 250; break;
            case Family.Playful: v = Clamp((j - 50) / 25, 0, 1) * Clamp((e - 35) / 30, 0, 1) * Clamp((45 - irk) / 25, 0, 1); break;      // nobody plays while cross
            case Family.Focused: v = working && irk < 40 ? 1.2 : .25; break;
            default: v = .35; break;
        }
        return Clamp(v, 0, 1) * lean[personality, family];
    }

    /// <summary>The kind of behaviour that fits her best now.</summary>
    public int Best(bool working) {
        int best = 0; double top = -1;
        for (int f = 0; f < Family.Count; f++) { double fit = Rank(f, working); if (fit > top + 1e-9) { top = fit; best = f; } }
        return best;
    }

    /// <summary>She did something of this kind: the need behind it is met a little.</summary>
    public void Satisfied(int family, bool answered) {
        if (family == Family.Playful || family == Family.Restless) boredom = Clamp(boredom - 15, 0, 100);
        else if (family == Family.Affectionate && answered) company = Clamp(company - 10, 0, 100);
        else if (family == Family.Tired) fatigue = Clamp(fatigue - 3, 0, 100);
    }

    /// <summary>
    /// Notes that a clip started, so it is not repeated at once. What she does by herself changes neither how she feels
    /// about the user nor her boredom: fidgeting shows boredom, it does not cure it. Things happening do.
    /// </summary>
    public void Record(int action, long now) { Record(action, now, false); }

    /// <summary>"own": a step of a story she tells by herself. Her own cup of coffee shows that she is tired; it does not rest her.</summary>
    public void Record(int action, long now, bool own) {
        if (action == Act.Idle) return;
        Array.Copy(recent, 0, recent, 1, recent.Length - 1); recent[0] = action;
        readyAt[action] = now + (action == Act.Curious ? 45000 : 20000);
        if (own) return;
        switch (action) {
            case Act.Sit: case Act.Coffee: fatigue = Clamp(fatigue - 2, 0, 100); break;
            case Act.Drag: boredom = Clamp(boredom - 10, 0, 100); break;
            case Act.Dance: fatigue = Clamp(fatigue + 1, 0, 100); break;
        }
    }

    /// <summary>A helper started (3), finished (4) or failed (5) a task.</summary>
    public int TaskEvent(int kind, int finished, long now) {
        if (kind == 3) { Feel(Ev.TaskStart); return Act.Think; }
        if (kind == 5) { Feel(Ev.TaskFail); return irk >= 40 && T(TBlame) >= .5 ? Act.Scold : Act.Error; }      // the gentle ones are sorry, never cross about it
        bool relief = failedLately && (Clock() - failedAt).TotalMinutes < 30;
        Feel(Ev.TaskDone);
        return finished % 5 == 0 ? Act.Dance : relief ? Act.Glad : Act.Celebrate;        // it works again: gladness, not a party
    }

    /// <summary>Taps in a row before she protests: one more for a close friend, one less when cross or worn out.</summary>
    public int Patience { get { return (int)Clamp(T(TPatience) + (bond >= 70 ? 1 : 0) - (irk >= 30 ? 1 : 0) - (Level(Energy) < 30 ? 1 : 0), 2, 8); } }
    public bool TooMuch(int taps) { return taps > Patience; }
    bool Gentle { get { return personality == Timid || personality == Caring; } }

    /// <summary>The answer to quick taps on one part of the figure.</summary>
    public int Tap(int taps, Zone zone, long now) {
        if (TooMuch(taps)) { Feel(Ev.TooMany); return Gentle ? Act.Error : Act.Scold; }
        if (taps == 2) { Feel(Ev.DoubleTap); return recent[0] == Act.Heart ? Act.Dance : Act.Heart; }
        if (taps >= 3) { Feel(Ev.TapPlay); return Pick(now, Act.Joke, Act.Laugh, Act.Butterfly); }
        bool cross = irk >= T(TCrossAt);
        Feel(Ev.Tap);
        if (cross) return Gentle ? Act.Shy : Act.Scold;                    // still cross: a tap does not make it better
        if (zone == Zone.Head) return Pick(now, Act.Pat, Act.Pat, personality == Caring ? Act.Heart : Act.Shy);      // a pat on the head
        if (zone == Zone.Legs) return personality == Timid ? Pick(now, Act.Shy, Act.Curious) : Pick(now, Act.Joke, Act.Butterfly, Act.Dance);
        switch (personality) {
            case Timid: return Pick(now, Act.Shy, Act.Shy, Act.Curious);
            case Cheerful: return Pick(now, Act.Joke, Act.Butterfly, Act.Greet);
            case Caring: return Pick(now, Act.Heart, Act.Heart, Act.Greet);
            default: return Pick(now, Act.Greet, Act.Curious, Act.Shy, Act.Joke);
        }
    }

    /// <summary>The pointer stroked her head back and forth.</summary>
    public int Stroke(long now) {
        bool again = now - lastStroke < 20000;
        lastStroke = now;
        Feel(Ev.Stroke);
        return again && recent[0] == Act.Pat ? Act.Heart : Act.Pat;
    }

    /// <summary>She was shaken about while being carried.</summary>
    public int Shaken() { Feel(Ev.Shaken); return irk > 50 && !Gentle ? Act.Scold : Act.Error; }

    /// <summary>The hello for someone who was away: a wave, or open arms when she missed them.</summary>
    public int Welcome() { return company >= 50 ? Act.Glad : Act.Greet; }

    /// <summary>The first hello of a new day strengthens the bond; days apart weaken it a little.</summary>
    public void NewDay(int daysAway) {
        if (daysAway <= 1) Feel(Ev.NewDay);
        else bond = Clamp(bond - Math.Min(12, 2 * daysAway), 0, 100);
    }

    double Weight(int k, bool working) {
        double weight = 1, fit = -1;
        for (int f = 0; f < Family.Count; f++) if (Array.IndexOf(members[f], k) >= 0) fit = Math.Max(fit, Fit(f, working));
        if (fit >= 0) weight = .4 + 2.6 * fit;
        if (k == Act.Scold || k == Act.Error) weight += irk / 30;
        if (k == Act.Heart) weight *= .6 + bond / 60;
        return weight;
    }

    /// <summary>A weighted choice that avoids what she just did and follows her feelings.</summary>
    public int Pick(long now, params int[] pool) {
        double sum = 0; int choice = 0;
        for (int pass = 0; pass < 2 && choice == 0; pass++)
            foreach (int k in pool) {
                if (k == 0 || k == recent[0] || (pass == 0 && readyAt[k] > now)) continue;
                double weight = Weight(k, false);
                if (Array.IndexOf(recent, k) >= 0) weight *= .28;
                sum += weight;
                if (random.NextDouble() * sum < weight) choice = k;
            }
        return choice == 0 ? Act.Idle : choice;
    }

    // ------------------------------------------------------------------ the little stories she tells by herself

    const long LongAgo = long.MinValue / 2;
    const long AgainMs = 3 * 60000, MetGapMs = 30 * 60000;
    int lastScene, runFamily, runLength, toldDay;
    readonly long[] toldAt = new long[Scenes.All.Length], clipFree = new long[Act.Count + 2], metAt = new long[Family.Count];
    readonly int[] toldToday = new int[Scenes.All.Length];

    void ForgetStories() {
        lastScene = runFamily = -1; runLength = 0; toldDay = 0;
        for (int i = 0; i < toldAt.Length; i++) toldAt[i] = LongAgo;
        for (int i = 0; i < metAt.Length; i++) metAt[i] = LongAgo;
        Array.Clear(clipFree, 0, clipFree.Length); Array.Clear(toldToday, 0, toldToday.Length);
    }

    /// <summary>This story can be told now: not the one just told, nor one told minutes ago, and it suits who she is.</summary>
    bool CanTell(int i, long now, bool room) {
        Scene s = Scenes.All[i];
        if (i == lastScene || now - toldAt[i] < AgainMs) return false;
        if ((s.Only != 0 && (s.Only & 1 << personality) == 0) || (s.Never & 1 << personality) != 0) return false;
        if (bond < s.MinBond || Level(Energy) < s.MinEnergy) return false;
        foreach (Step step in s.Steps) {
            if (step.Clip == Scenes.Walk && !room) return false;
            if (now < clipFree[step.Clip + 1]) return false;
        }
        return true;
    }

    bool AnyOf(int family, long now, bool room) {
        for (int i = 0; i < Scenes.All.Length; i++) if (Scenes.All[i].Family == family && CanTell(i, now, room)) return true;
        return false;
    }

    /// <summary>
    /// The kind of story she will tell next (-1: none, she just stands). It is the kind that fits her feeling best;
    /// after a few of one kind in a row the runner-up gets a turn, so that a quiet afternoon is not all of one colour.
    /// "room": there is space beside her to walk.
    /// </summary>
    public int Leaning(long now, bool room) {
        var score = new double[Family.Count];
        int top = 0, second = -1;
        for (int f = 0; f < Family.Count; f++) score[f] = Rank(f, false);
        for (int f = 1; f < Family.Count; f++) if (score[f] > score[top] + 1e-9) top = f;
        for (int f = 0; f < Family.Count; f++) if (f != top && (second < 0 || score[f] > score[second] + 1e-9)) second = f;
        bool near = score[second] >= .5 * score[top] && score[second] >= .15;
        bool turn = near && runFamily == top && runLength >= (top == Family.Tired || top == Family.Sulky ? 4 : 3);
        if (turn && AnyOf(second, now, room)) return second;
        if (AnyOf(top, now, room)) return top;
        if (near && AnyOf(second, now, room)) return second;
        return top != Family.Tired && top != Family.Sulky && AnyOf(Family.Calm, now, room) ? Family.Calm : -1;      // worn out or sulking, she would rather just stand
    }

    /// <summary>The story she tells now, as an index into Scenes.All: of the kind she leans to, the one told least today. -1: none.</summary>
    public int Plan(long now, bool room) {
        int family = Leaning(now, room);
        if (family < 0) return -1;
        DateTime today = Clock().Date;
        int day = today.Year * 10000 + today.Month * 100 + today.Day;
        if (day != toldDay) { toldDay = day; Array.Clear(toldToday, 0, toldToday.Length); }
        int least = int.MaxValue, count = 0, choice = -1;
        for (int i = 0; i < Scenes.All.Length; i++) if (Scenes.All[i].Family == family && CanTell(i, now, room)) least = Math.Min(least, toldToday[i]);
        for (int i = 0; i < Scenes.All.Length; i++)
            if (Scenes.All[i].Family == family && toldToday[i] == least && CanTell(i, now, room) && random.Next(++count) == 0) choice = i;
        return choice;
    }

    /// <summary>She begins this story.</summary>
    public void Begin(int scene, long now) {
        Scene s = Scenes.All[scene];
        lastScene = scene; toldAt[scene] = now; toldToday[scene]++;
        if (runFamily == s.Family) runLength++; else { runFamily = s.Family; runLength = 1; }
        foreach (Step step in s.Steps) { long rest = Scenes.Rest(step.Clip); if (rest > 0) clipFree[step.Clip + 1] = now + rest; }
    }

    /// <summary>She told it to its end: the need behind it is met a little, but not by telling one story after another.</summary>
    public void Told(int scene, long now) {
        int family = Scenes.All[scene].Family;
        if (now - metAt[family] < MetGapMs) return;
        metAt[family] = now;
        Satisfied(family, false);
    }

    /// <summary>How long (ms) until being left alone leads to fidgeting (0), sitting down (1) and sleep (2): sooner when tired or bored.</summary>
    public double StageAfterMs(int n) {
        int hour = Clock().Hour;
        double scale = T(TCalm) * Clamp(.3 + Level(Energy) / 100 - boredom / 250, .6, 1.4) * (hour >= 23 || hour < 6 ? .8 : 1);
        return new[] { 28, 65, 120 }[n] * 1000 * scale;
    }

    /// <summary>What the user's absence leads to: fidgeting, then sitting down, then sleep. 0 = nothing new.</summary>
    public int IdleAction(uint awayMs, long now) {
        if (awayMs < 2000) { stage = 0; return 0; }
        if (stage < 3 && awayMs >= StageAfterMs(2)) { stage = 3; return Act.Sleep; }
        if (stage < 2 && awayMs >= StageAfterMs(1)) { stage = 2; return Pick(now, Act.Sit, Act.Butterfly, personality == Cheerful ? Act.Butterfly : Act.Sit); }
        if (stage == 0 && awayMs >= StageAfterMs(0)) { stage = 1; return Pick(now, Act.Bored, Act.Bored, Act.Coffee); }
        return 0;
    }

    // ------------------------------------------------------------------ kept between runs

    static readonly DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    long Unix() { return (long)(Clock().ToUniversalTime() - epoch).TotalSeconds; }

    public string Serialize() {
        double[] values = { joy, irk, mood, fatigue, company, boredom, bond, bondToday };
        var parts = new string[values.Length + 3];
        parts[0] = "2";
        for (int i = 0; i < values.Length; i++) parts[i + 1] = values[i].ToString("0.##", CultureInfo.InvariantCulture);
        parts[values.Length + 1] = bondDay.ToString(CultureInfo.InvariantCulture);
        parts[values.Length + 2] = Unix().ToString(CultureInfo.InvariantCulture);
        return string.Join(" ", parts);
    }

    /// <summary>Takes up where she left off; the time the program was closed counts as rest. A damaged entry is ignored whole.</summary>
    public void Restore(string text) {
        string[] parts = (text ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        double old;
        if (parts.Length == 5) {        // the earlier format: only the bond means the same thing now
            if (double.TryParse(parts[4], NumberStyles.Float, CultureInfo.InvariantCulture, out old) && old >= 0 && old <= 100) bond = old;
            return;
        }
        if (parts.Length != 11 || parts[0] != "2") return;
        var read = new double[8];
        double[] low = { -50, 0, 0, 0, 0, 0, 0, 0 }, high = { 50, 100, 100, 100, 100, 100, 100, 3 };
        for (int i = 0; i < read.Length; i++)
            if (!double.TryParse(parts[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out read[i]) || !(read[i] >= low[i] && read[i] <= high[i])) return;     // also refuses NaN
        int day; long saved;
        if (!int.TryParse(parts[9], NumberStyles.Integer, CultureInfo.InvariantCulture, out day) || !long.TryParse(parts[10], NumberStyles.Integer, CultureInfo.InvariantCulture, out saved)) return;
        joy = read[0]; irk = read[1]; mood = read[2]; fatigue = read[3]; company = read[4]; boredom = read[5]; bond = read[6]; bondToday = read[7]; bondDay = day;
        Advance(Unix() - saved, Doing.Resting);
    }
}

/// <summary>The short things she says, in English.</summary>
static class Lines {
    static readonly System.Collections.Generic.Dictionary<string, string[]> all = new System.Collections.Generic.Dictionary<string, string[]> {
        { "morning", new[] { "Good morning!", "Morning! Let's get started.", "A new day. I'm ready!" } },
        { "noon", new[] { "Hi there!", "Hello! I missed you.", "Hey! What's new?" } },
        { "evening", new[] { "Good evening!", "Hi! How was your day?" } },
        { "night", new[] { "Still up this late?", "It's getting late..." } },
        { "late", new[] { "It's really late...", "Maybe time for bed?", "We can finish this tomorrow." } },
        { "back", new[] { "Welcome back!", "I missed you!", "There you are!" } },
        { "missed", new[] { "All done while you were away!", "It finished while you were gone!" } },
        { "start", new[] { "Let's get to work!", "Let me think...", "Here we go!" } },
        { "done", new[] { "Task done!", "Great work!", "All finished!" } },
        { "done5", new[] { "Five more done! Time to dance \u266A" } },
        { "done.up", new[] { "Yes!! Another one done!", "We're on a roll!", "Nailed it! \u266A" } },
        { "done.low", new[] { "Done... that's something.", "Finished. A little better now." } },
        { "done.sleepy", new[] { "Done... *yawn* ...good job.", "Finished... can we rest soon?" } },
        { "done.cross", new[] { "Done. Finally.", "Hmph. It worked, at least." } },
        { "team_on", new[] { "The helpers are still at it. I'll keep going too!", "Not done yet: the others are still working.", "They're still busy. So am I!" } },
        { "team_one", new[] { "One's done! {0} still working.", "One down, {0} to go!" } },
        { "team_done", new[] { "Everyone's done! Great teamwork!", "All finished, every last one!", "The whole team is done!" } },
        { "relief", new[] { "Phew... it works again!", "There! That's better.", "See? We fixed it." } },
        { "start.up", new[] { "Let's go, let's go!", "Ooh, a new one!" } },
        { "start.sleepy", new[] { "Okay... one more...", "*yawn* ...starting." } },
        { "start.cross", new[] { "Fine. Let's try that again." } },
        { "fail.up", new[] { "Oops! No big deal, again!", "A little bump. We've got this!" } },
        { "fail.low", new[] { "Oh no... not our day.", "It broke again... sorry." } },
        { "fail.sleepy", new[] { "It failed... maybe we're both tired." } },
        { "back.lonely", new[] { "You're back! I missed you so much!", "There you are... it was quiet without you.", "Finally! I was waiting for you." } },
        { "back.up", new[] { "Welcome back! \u266A", "Yay, you're here!" } },
        { "back.sleepy", new[] { "Oh... welcome back... *yawn*" } },
        { "back.cross", new[] { "Oh. You're back." } },
        { "stroke.cross", new[] { "...Okay. That helps a little.", "Mmh... fine, I forgive you." } },
        { "stroke.low", new[] { "Thank you... I needed that.", "Stay a little longer?" } },
        { "stroke.sleepy", new[] { "Mmm... so sleepy now..." } },
        { "annoyed.low", new[] { "P-please stop...", "That's too much..." } },
        { "heart.lonely", new[] { "I'm glad you're here \u2661" } },
        { "music.sleepy", new[] { "Nice song... too sleepy to dance." } },
        { "music.cross", new[] { "Not in the mood to dance." } },
        { "wake.cross", new[] { "Mmh... I was sleeping!" } },
        { "wake.sleepy", new[] { "Five more minutes..." } },
        { "sulk", new[] { "Hmph.", "...", "I'm still a little cross." } },
        { "fail", new[] { "Uh-oh... something went wrong.", "No worries, let's try again.", "Oh no... that one broke." } },
        { "fail_cross", new[] { "Hmph! That didn't work.", "Again?! Come on...", "Not again! Fix it, fix it!" } },
        { "waiting", new[] { "Waiting for you!", "It needs your answer!", "Psst... it's asking you something." } },
        { "stroke", new[] { "Hehe \u2661", "I like that!", "A little more..." } },
        { "heart", new[] { "\u2661", "That's sweet of you \u2661" } },
        { "annoyed", new[] { "Hey! Enough!", "Not like that!", "Ow! Easy..." } },
        { "shaken", new[] { "I'm dizzy!", "Easy, easy!", "Everything is spinning..." } },
        { "carry", new[] { "Where are we going?", "Wheee!" } },
        { "sleep", new[] { "So sleepy... good night.", "Just a little nap..." } },
        { "wake", new[] { "Yawn... I'm up.", "Was I asleep?" } },
        { "bored", new[] { "I'm bored...", "Nothing to do?" } },
        { "break", new[] { "Almost an hour of work straight. Break time!", "Some water and a stretch would help." } },
        { "game", new[] { "Go go go! You've got this!", "Good luck! I'm cheering for you!", "Win this one for me!" } },
        { "held", new[] { "H-hey...", "You're making me blush...", "Eep!" } },
        { "copy", new[] { "Noted!", "Copied. I wrote it down!", "Let me write that down.", "Got it, word for word!" } },
        { "cut", new[] { "Snip! I'll keep it safe.", "Cut it out? I'm holding it!", "Snip, snip. It's with me now." } },
        { "paste", new[] { "And... pasted!", "Sticking it right here!", "There! Right where it belongs." } },
        { "moved", new[] { "Moved it! Right here.", "And down it goes. Moved!", "New home for that one!" } },
        { "copy_line", new[] { "Noted!", "Mm-hm, got it.", "Copied~", "Another one for the notebook." } },
        { "cut_line", new[] { "Snip!", "Holding it for you.", "Cut. Where to?" } },
        { "paste_pair", new[] { "And there it goes!", "Pasted~", "Perfect fit!" } },
        { "paste_line", new[] { "That one again?", "Paste, paste~", "It's a popular one!", "There it is again." } },
        { "burst", new[] { "So much copying! I can't keep up!", "Copy, paste, copy, paste... you're on fire!", "My notebook is full! I'll just watch." } },
        { "read", new[] { "Ooh, let me read too.", "Study time!" } },
        { "shot", new[] { "Wait, is my hair okay?!", "A screenshot? Let me fix my hair!" } },
        { "caught", new[] { "Oh! You're back already?!", "I-I was just fixing my hair..." } },
        { "died", new[] { "Oh no... you'll get them back.", "Aww... that hurt to watch.", "No! ...Okay. Deep breath.", "They got you... next time!" } },
        { "died_funny", new[] { "Hahaha! Sorry, sorry...", "Pfft... again?!", "Hehe... was that the plan?", "Ahaha! I can't... sorry!" } },
        { "ally_kill", new[] { "Your team got one!", "Nice, they're winning fights!", "One down, thanks to your friends!" } },
        { "ally_died", new[] { "Oh, a teammate went down...", "Careful, you're one short." } },
        { "their_objective", new[] { "They took that one...", "Hmm, that went to them." } },
        { "turret", new[] { "A tower down! Push!", "Crash! One tower less." } },
        { "turret_lost", new[] { "Our tower... defend!", "They broke a tower." } },
        { "aced", new[] { "All of you?! Oh no...", "Wiped out... hang in there." } },
        { "kill", new[] { "Nice one!", "Got them!", "Clean!", "That's one!" } },
        { "streak", new[] { "You're on fire!", "Unstoppable!", "Another one?! Wow!" } },
        { "ace", new[] { "ACE! All of them!", "Nobody left! Go, go!" } },
        { "assist", new[] { "Nice assist!", "Teamwork!", "You helped! Good one." } },
        { "objective", new[] { "Good take!", "That one's ours!" } },
        { "objective_big", new[] { "The big one is ours!", "Huge! Now push!" } },
        { "gg", new[] { "Good game!", "GG! That was fun to watch." } },
        { "won", new[] { "Victory! \u266A", "We won!" } },
        { "lost", new[] { "Aww... the next game is ours.", "GG... we'll get them next time." } },
        { "watch", new[] { "Movie time! \u2661", "Popcorn's ready!", "What are we watching?" } },
        { "music", new[] { "I love this song! \u266A", "Let's dance! \u266A" } },
        { "battery", new[] { "Battery's almost empty! Plug me in!", "Charger, please! We're almost out.", "Hey! The battery! Go get the charger!" } },
        { "plugged", new[] { "Power's back \u2661", "Charging. Thank you!" } },
        { "unplugged", new[] { "Aww... we're on battery now.", "Unplugged... I'll go easy.", "The charger's gone... okay." } },
        { "charged", new[] { "Fully charged!", "Battery is full!" } },
        { "typing", new[] { "You're on a roll! I'll work too.", "So much typing... let me help." } },
        { "curious", new[] { "What's up?", "Hmm?" } },
        { "sit", new[] { "Let me rest a little." } },
        { "self_book", new[] { "Just one more chapter.", "Where was I...?", "Tea and a book. Perfect." } },
        { "self_look", new[] { "Hm? ...Oh, nothing.", "Thought I saw something.", "What was that?" } },
        { "self_stroll", new[] { "Nice spot.", "A change of view~", "Let's see it from here." } },
        { "self_butterfly", new[] { "Oh! A butterfly!", "Look, a butterfly!", "Wait, is that...?" } },
        { "self_chase", new[] { "Aww, it got away!", "Next time, butterfly!", "So close!" } },
        { "self_giggle", new[] { "Pfft... I just remembered something.", "Hehe... nothing, nothing!", "Oh, that was a good one." } },
        { "self_hum", new[] { "\u266A La la la... \u266A", "\u266A Hm hm hmm~ \u266A", "This tune is stuck in my head!" } },
        { "self_cute", new[] { "Cute? Cute.", "Looking good today~", "There. All tidy!" } },
        { "self_glance", new[] { "...Oh! I wasn't staring.", "Just checking on you~", "You look busy. Hehe." } },
        { "self_glance.lonely", new[] { "...Are you still there?", "I keep looking over. Sorry!" } },
        { "self_near", new[] { "I'll just be right here.", "It's nice having you around.", "I'm glad you're here." } },
        { "self_near.lonely", new[] { "Good... you're still here.", "I missed having you around." } },
        { "self_heart", new[] { "\u2661", "I like having you here \u2661", "This one's for you \u2661" } },
        { "self_pretty", new[] { "Better? \u2661", "All fixed up~", "How do I look?" } },
        { "self_restless", new[] { "So... what now?", "Is there anything to do?", "Hmm... now what?" } },
        { "self_snack", new[] { "Snack break? Snack break.", "A little break won't hurt.", "Something warm, I think." } },
        { "self_fidget", new[] { "Fine, I'll entertain myself. \u266A", "If nothing happens, I'll dance!", "Okay, moving a little!" } },
        { "self_tired", new[] { "Coffee. Coffee will fix this.", "Need... caffeine...", "Just a little rest." } },
        { "self_doze", new[] { "Mm... the words are swimming.", "Reading... reading... zz...", "My eyes keep closing..." } },
        { "self_sigh", new[] { "Haah...", "One of those days...", "I'll just sit here a while." } },
        { "self_study", new[] { "Next page, then a break.", "Let's study a little.", "I want to finish this chapter." } },
        { "self_lookup", new[] { "Hmm, let me look that up.", "Wait, I read about this...", "Now where was that page?" } },
        { "self_project", new[] { "Just a little side project.", "Let me finish my notes.", "Coffee first, then work!" } },
        { "offline", new[] { "We're offline...", "The internet is gone!" } },
        { "online", new[] { "Back online!", "The internet is back!" } },
        { "drive", new[] { "Ooh, a new drive!", "What's on that drive?" } },
        { "download", new[] { "Download finished!", "Your download is ready." } },
        { "headphones", new[] { "Headphones on! \u266A", "Just the two of us now \u266A" } },
        { "speakers", new[] { "Back to the speakers.", "Sound's out loud again." } },
        { "birthday", new[] { "Happy birthday! \u2661", "It's your day! Happy birthday \u2661" } },
        { "newyear", new[] { "Happy New Year!" } },
        { "eid", new[] { "Eid Mubarak! \u2661" } },
        { "ramadan", new[] { "Ramadan Kareem!" } },
        { "milestone", new[] { "{0} days together \u2661", "Day {0} with you \u2661" } },
    };

    public static string Pick(string key, Random random) {
        string[] set;
        return all.TryGetValue(key, out set) ? set[random.Next(set.Length)] : null;
    }

    /// <summary>The line in the colour of her feeling, when one was written for it; otherwise the plain one.</summary>
    public static string Pick(string key, string tone, Random random, out bool toned) {
        string[] set = null;
        toned = tone != null && (all.TryGetValue(key + "." + tone, out set) || (tone == "lonely" && all.TryGetValue(key + ".low", out set)));
        if (!toned && !all.TryGetValue(key, out set)) return null;
        return set[random.Next(set.Length)];
    }

    public static System.Collections.Generic.IEnumerable<string> Keys { get { return all.Keys; } }
    public static string[] All(string key) { return all[key]; }

    public static string Greeting(Random random) {
        int hour = DateTime.Now.Hour;
        return Pick(hour >= 5 && hour < 12 ? "morning" : hour >= 12 && hour < 17 ? "noon" : hour >= 17 && hour < 23 ? "evening" : "night", random);
    }
}