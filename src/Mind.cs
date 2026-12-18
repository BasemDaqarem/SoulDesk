using System;
using System.Globalization;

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
    public static class Doing {
        public const int Present = 0, Away = 1, Resting = 2, Working = 3, Watching = 4, Playing = 5,
            Napping = 6,        // her own nap while the user is still about: it rests her a little, it is not a night
            Reading = 7,        // the user is there but has not touched anything for a while
            Count = 8;
        public static readonly string[] Names = { "وجودك", "غيابك", "راحة", "عمل", "فيلم", "مباراة", "غفوة", "قراءة" };
    }

    /// <summary>What "calm" looks like today: the most common feeling has shades of its own.</summary>
    public static class Shade {
        public const int Plain = 0, Drowsy = 1, Missing = 2, Restless = 3, Low = 4, Content = 5;
        public static readonly string[] Names = { null, "نعسانة قليلاً", "تفتقدك قليلاً", "تبحث عمّا تفعله", "خاطرها مكسور قليلاً", "رايقة" };
        public static readonly string[] English = { "plain", "drowsy", "missing", "restless", "low", "content" };
        internal static readonly string[] Tone = { null, "sleepy", null, null, "low", null };
    }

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
            AllyKill = 21, Big = 22, Died = 23, DiedFunny = 24, Aced = 25, Won = 26, Lost = 27, Ended = 28, Special = 29, NewDay = 30,
            Tossed = 31, Hurled = 32, Bumped = 33, Rushed = 34, Count = 35;
        public static readonly string[] Names = {
            "بدأت مهمة", "انتهت مهمة", "فشلت مهمة", "المساعد ينتظرك", "نقرة", "نقرتان", "لعب معها", "نقرات كثيرة", "مسح على رأسها", "ضغطة طويلة",
            "هزّة", "أُوقظت من نومها", "عودتك", "موسيقى", "فيديو", "شيء جديد على الجهاز", "خبر جيد", "خبر سيئ", "البطارية ضعيفة", "بدأت مباراة", "قتلت خصماً",
            "زميلك قتل خصماً", "لحظة كبيرة في المباراة", "متّ في المباراة", "متّ مرة أخرى", "أُبيد فريقك", "فوز", "خسارة", "انتهت المباراة", "يوم مميز", "يوم جديد معاً",
            "رمية خفيفة", "رمية قوية", "ارتطمت بحافة الشاشة", "سحب سريع جداً" };
    }

    // What each event does: joy of the moment, the slow mood, irritation, need for company, boredom, bond.
    static readonly double[,] effect = {
        { 0, 0, 0, 0, -10, 0 }, { 10, 1, -8, 0, -15, .2 }, { -8, -2.5, 12, 0, 0, 0 }, { 0, 0, 0, 0, -5, 0 }, { 3, .5, 0, -8, -6, .1 },
        { 5, 1, 0, -12, -8, .25 }, { 8, 1, 0, -10, -20, .1 }, { -6, -2, 18, 0, -5, -.5 }, { 10, 1.5, -3, -20, -8, .5 }, { -4, -.5, 9, 0, -5, -.1 },
        { -5, -2, 14, 0, 0, -.3 }, { 0, 0, 5, 0, 0, 0 }, { 4, 2, 0, -25, -10, 0 }, { 4, 0, 0, 0, -5, 0 }, { 3, 1, 0, 0, -10, 0 },
        { 1, 0, 0, 0, -5, 0 }, { 3, 0, 0, 0, 0, 0 }, { -4, 0, 0, 0, 0, 0 }, { 0, 0, 3, 0, 0, 0 }, { 4, 0, 0, 0, -15, 0 }, { 4, .3, 0, 0, 0, 0 },
        { 2, 0, 0, 0, 0, 0 }, { 6, 0, 0, 0, 0, 0 }, { -3, -.5, 0, 0, 0, 0 }, { 1, 0, 0, 0, 0, 0 }, { -4, -1, 0, 0, 0, 0 }, { 12, 6, 0, 0, 0, 0 },
        { -20, -5, 3, 0, 0, 0 }, { 2, 0, 0, 0, 0, 0 }, { 12, 2, 0, 0, 0, 1 }, { 0, 0, 0, 0, 0, 1 },
        { 3, 0, 0, -5, -12, 0 }, { -6, -1.5, 12, 0, -8, -.3 }, { -4, -.5, 8, 0, 0, 0 }, { -2, 0, 6, 0, -8, 0 } };
    // What an event costs her in energy (a failure and a lost match wear her out, a win lifts her), and what it leaves for tomorrow.
    static readonly double[] tiring = new double[Ev.Count], lasting = new double[Ev.Count];
    static Mind() {
        tiring[Ev.TaskFail] = 2; tiring[Ev.Died] = 1; tiring[Ev.Aced] = 1; tiring[Ev.Lost] = 5; tiring[Ev.Shaken] = 3; tiring[Ev.Won] = -5; tiring[Ev.Hurled] = 2; tiring[Ev.Bumped] = 2; tiring[Ev.Rushed] = 1;
        lasting[Ev.TaskDone] = 1; lasting[Ev.TaskFail] = -1.5; lasting[Ev.Won] = 4; lasting[Ev.Lost] = -3; lasting[Ev.TooMany] = -2; lasting[Ev.Shaken] = -2; lasting[Ev.Hurled] = -1.5; lasting[Ev.Special] = 3;
        lasting[Ev.Tap] = lasting[Ev.DoubleTap] = lasting[Ev.TapPlay] = .5; lasting[Ev.Stroke] = 1;
    }
    static readonly string[] effectNames = { "سعادة", "مزاج", "انزعاج", "حاجة إليك", "ملل", "أُلفة", "طاقة" };

    // A personality is one row: resting mood, how strongly good and bad things land, how easily and how long she is
    // irritated (half-life in minutes), how fast she tires (a factor on every drain of energy), how late her night is (hours),
    // how slowly she gets bored (hours of nothing happening), taps she puts up with, how slowly she drifts off when left alone,
    // how much she blames a failed task, the irritation at which a tap is answered crossly, and plain drowsiness.
    const int TBase = 0, TJoyGain = 1, THurt = 2, TIrkGain = 3, TIrkHalf = 4, TTire = 5, TOwl = 6, TBore = 7, TPatience = 8, TCalm = 9, TBlame = 10, TCrossAt = 11, TDrowsy = 12;
    static readonly double[,] trait = {
        { 55, 1.0, 1.0, 1.0, 5, 1.00, 0, 2.0, 4, 1.00, 1.0, 55, 0 },
        { 50, 0.9, 1.3, 0.6, 3, 1.00, 0, 3.0, 3, 1.15, 0.4, 70, 0 },
        { 68, 1.3, 0.6, 0.6, 2, 0.90, .5, 1.2, 6, 0.80, 0.8, 65, 0 },
        { 60, 1.1, 1.0, 0.5, 3, 1.00, 0, 3.0, 5, 1.00, 0.3, 65, 0 },
        { 42, 0.8, 1.4, 1.5, 12, 1.00, 0, 2.2, 2, 1.05, 1.5, 42, 0 },
        { 52, 1.0, 1.0, 1.0, 6, 0.85, -1, 4.0, 4, 1.35, 1.2, 55, 0 },
        { 52, 0.9, 0.9, 0.8, 4, 1.25, 1, 5.0, 4, 0.65, 0.8, 60, 12 } };
    // Energy per hour by what is going on (drains are multiplied by the personality's factor). A session of an hour or two
    // must show; a few minutes away must not undo it: only a real rest gives much back.
    static readonly double[] drain = { 9, -12, -45, 33, 9, 36, -20, 6 };
    // The need for the user settles towards this, over so many minutes.
    static readonly double[] companyTo = { 48, 100, 85, 40, 30, 30, 85, 48 }, companyOver = { 60, 120, 240, 120, 60, 60, 240, 60 };
    // How much each personality leans to each family (calm, playful, affectionate, restless, tired, sulky, focused).
    static readonly double[,] lean = {
        { 1, 1.1, 1, 1.1, 1, 1, 1 }, { 1.3, .7, 1.1, .7, 1, 1, 1 }, { .7, 1.5, 1.1, 1.2, .8, .6, .9 }, { 1, .9, 1.6, .8, 1, .7, 1 },
        { .9, .8, .7, 1, 1.1, 1.6, 1 }, { 1, .7, .8, .8, .9, 1, 1.6 }, { 1.1, .7, 1, .6, 1.6, 1, .8 } };
    static readonly int[][] members = {
        new[] { Act.Curious, Act.Mirror, Act.Read, Act.Sit },
        new[] { Act.Butterfly, Act.Joke, Act.Dance, Act.Glad, Act.Mirror, Act.Victory },
        new[] { Act.Heart, Act.Shy, Act.Glad },
        new[] { Act.WalkRight, Act.WalkLeft, Act.Butterfly, Act.Curious, Act.Coffee },
        new[] { Act.Sit, Act.Coffee, Act.Bored },
        new[] { Act.Bored, Act.Sit },
        new[] { Act.Read, Act.Work, Act.Coffee } };
    /// <summary>One thing that moved her, for the panel.</summary>
    public struct Cause { public DateTime At; public int Ev, Field, Count; public double Delta; }

    double joy, irk, mood = 55, fatigue = 15, company = 30, boredom = 20, bond = 20;
    double heat, wins;              // recent failures and successes, fading
    double echo, ledger, ledgerDone, ledgerTouch;      // what yesterday left in her mood, and what today will leave
    readonly double[] novelty = new double[Ev.Count];  // how often each thing happened in the last twenty minutes or so
    double alive, bandSince, restRun, loadMin, quietMin, touchMin, trendAt;     // in seconds and minutes of time that passed for her (never the clock: tests freeze it)
    bool lifted = true, rested;     // something happened since the band was entered; a long rest was had in the last two hours
    bool laid;                      // the rest going on has already laid yesterday's trace down
    int pendingDays;                // a new day began with no rest behind it: yesterday's trace waits for the night's rest
    double sinceRest, easeMin;      // minutes awake since that rest; minutes without work or play
    readonly double[] trendMid = new double[6];
    /// <summary>The task that just ended was the first to work after a failure.</summary>
    public bool Relieved { get; private set; }
    int wearBand, shade, lastDoing;
    double wear;                    // how long she has been in wearBand: a feeling held long is harder to stay in
    readonly double[] trendOld = new double[6];
    /// <summary>How long the program was closed before it was started now, in seconds.</summary>
    public double ClosedSeconds { get; private set; }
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

    public Mind(Random random) { this.random = random; ForgetStories(); Snapshot(); }

    void Snapshot() { trendAt = alive; for (int i = 0; i < trendOld.Length; i++) trendOld[i] = trendMid[i] = Level(i); }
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
                double night = Math.Max(0, Math.Cos(2 * Math.PI * (t.Hour + t.Minute / 60.0 - 3.5 - T(TOwl)) / 24));     // deepest at half past three
                return Math.Max(5, 100 - Clamp(fatigue + 35 * night + T(TDrowsy), 0, 100));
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
        joy = irk = heat = wins = 0; mood = T(TBase); fatigue = 15; company = 30; boredom = 20; band = 0; stage = 0; failedLately = false;
        echo = ledger = ledgerDone = ledgerTouch = wear = loadMin = quietMin = touchMin = restRun = 0; wearBand = shade = 0; lifted = true; rested = laid = false; pendingDays = 0; sinceRest = easeMin = 0;
        Array.Clear(novelty, 0, novelty.Length); Snapshot();
        causeCount = 0; Array.Clear(recent, 0, recent.Length); Array.Clear(readyAt, 0, readyAt.Length);
        ForgetStories();
    }

    /// <summary>For the checks: sets one level directly (Energy is set through tiredness).</summary>
    public void Put(int level, double value) {
        lifted = true;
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
        if (doing < 0 || doing >= Doing.Count) doing = Doing.Present;
        double hours = dt / 3600, minutes = dt / 60;
        bool resting = doing == Doing.Resting, asleep = resting || doing == Doing.Napping;
        bool busy = doing == Doing.Working || doing == Doing.Watching || doing == Doing.Playing;
        alive += dt; lastDoing = doing;
        joy *= Math.Exp(-dt * .6931 / 360);                               // a feeling of the moment is half gone in six minutes
        irk *= Math.Exp(-dt * .6931 / (T(TIrkHalf) * 60));
        heat *= Math.Exp(-dt / 900); wins *= Math.Exp(-dt / 3600);
        for (int i = 0; i < novelty.Length; i++) novelty[i] *= Math.Exp(-dt / 1200);
        double rate = drain[doing];
        fatigue = Clamp(fatigue + hours * (rate > 0 ? rate * T(TTire) : resting && personality == Sleepy ? rate * .8 : rate), 0, 100);
        // Alone, she comes to miss the user over a few hours; with the user there, the need settles by itself, lowest when they do something together.
        company = companyTo[doing] + (company - companyTo[doing]) * Math.Exp(-minutes / companyOver[doing]);
        if (asleep) boredom = 20 + (boredom - 20) * Math.Exp(-minutes / 30);
        else if (busy) boredom *= Math.Exp(-dt / 300);
        else if (doing != Doing.Away) boredom = 80 + (boredom - 80) * Math.Exp(-minutes / (T(TBore) * (doing == Doing.Reading ? 40 : 20)));      // nothing happening; with nobody there she is lonely, not bored
        // The mood returns to her temperament: lifted or lowered a little by yesterday, lifted by a film or a match together,
        // lowered by needs that go unmet for long.
        double unmet = Math.Min(15, .2 * Math.Max(0, company - 60) + .15 * Math.Max(0, boredom - 55) + .25 * Math.Max(0, 35 - Level(Energy)));
        double home = Home(doing) - unmet;
        mood = home + (mood - home) * Math.Exp(-minutes / (personality == Moody ? 45 : 75));
        if (!resting) echo *= Math.Exp(-minutes / 480);                   // yesterday fades over the hours awake, not during the night
        // What the panel explains with: minutes of work without a real pause, of nothing happening, since a touch.
        if (doing == Doing.Working || doing == Doing.Playing) { loadMin += minutes; restRun = 0; easeMin = 0; }
        else if (asleep || doing == Doing.Away) { restRun += minutes; if (restRun >= 10) loadMin = 0; }
        else { restRun = 0; easeMin += minutes; if (easeMin >= 15) loadMin = 0; }      // a quarter of an hour of anything else ends "without a break"
        // A night's rest: yesterday's trace is laid down now if the new day began before it, and otherwise it is remembered
        // for the new day's beginning, but only for two hours awake (an afternoon away is not the night).
        if (resting && restRun >= 240) {
            if (pendingDays > 0) { LayEcho(pendingDays); pendingDays = 0; laid = true; }
            else if (!laid) rested = true;          // this same rest has not been spent already
            sinceRest = 0;
        }
        else if (!resting) { laid = false; if (rested) { sinceRest += minutes; if (sinceRest >= 120) rested = false; } }
        if (doing == Doing.Present || doing == Doing.Reading) quietMin += minutes; else quietMin = 0;
        touchMin += minutes;
        // A feeling held for long wears: its way in and its way out both move away, so no mild state lasts all afternoon.
        int feeling = Feeling;
        if (feeling != Band.Calm && feeling == wearBand) wear = Math.Min(1, wear + minutes / 45);
        else {
            wear *= Math.Exp(-minutes / 20);
            if (feeling != Band.Calm && wear < .2) { wearBand = feeling; wear = 0; }
        }
        // Two marks ten minutes apart: the arrow compares with the older, so it does not vanish each time a mark is taken.
        if (alive - trendAt >= 600) { trendAt = alive; for (int i = 0; i < trendOld.Length; i++) { trendOld[i] = trendMid[i]; trendMid[i] = Level(i); } }
        int kept = Mild;        // the shade is followed whether or not anybody looks
    }

    double Home(int doing) { return T(TBase) + echo + (doing == Doing.Watching ? 5 : doing == Doing.Playing ? 3 : 0); }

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
        double j = effect[ev, 0], m = effect[ev, 1], i = effect[ev, 2], c = effect[ev, 3], b = effect[ev, 4], g = effect[ev, 5], f = tiring[ev];
        // The same thing again within minutes moves her less: the third time on, each counts for less.
        double damp = 1 / (1 + .35 * Math.Max(0, novelty[ev] - 1));
        novelty[ev]++;
        lifted = true; quietMin = 0;
        switch (ev) {
            case Ev.TaskStart: stage = 0; break;
            case Ev.TaskDone: stage = 0; j /= 1 + .2 * wins; wins++; failedLately = false; break;         // the tenth success of the hour is less of a thrill than the first
            case Ev.TaskFail: stage = 0; i = i * T(TBlame) * Math.Pow(1.3, Math.Min(6, heat)) / Math.Max(.01, T(TIrkGain)); heat++; failedLately = true; failedAt = Clock(); break;
            case Ev.Tap: if (irk >= 30) { j = 0; g = 0; c = -4; } break;     // a poke while she is cross is no comfort
            case Ev.Stroke: irk *= .6; break;                                // soothing
            case Ev.Woken: if (Level(Energy) >= 30) i = 0; break;
            case Ev.Back: j = 4 * company / 50; c = -Math.Max(25, .6 * company); break;      // the more she missed the user, the happier the return, and the more of the longing it takes away
            case Ev.Won: irk *= .7; break;
        }
        if (ev == Ev.Tap || ev == Ev.DoubleTap || ev == Ev.TapPlay || ev == Ev.Stroke || ev == Ev.Back) touchMin = 0;
        j *= j > 0 ? T(TJoyGain) * (ev == Ev.TaskDone ? 1 : damp) : T(THurt);
        // The slow mood has a ceiling and a floor: the higher it is, the less a good thing adds, so a run of finished tasks cannot lift it for hours.
        double basis = T(TBase);
        if (m > 0) m *= damp * Clamp((100 - mood) / (100 - basis), 0, 1.5);
        else if (m < 0) m *= T(THurt) * Clamp(mood / basis, 0, 1.5);
        if (i > 0) i *= T(TIrkGain);
        if (f > 0) f *= T(TTire);
        // What today leaves for tomorrow: a little, and neither many finished tasks nor many pats count without end.
        double left = lasting[ev];
        if (ev == Ev.TaskDone) { left = Math.Min(left, 6 - ledgerDone); ledgerDone += Math.Max(0, left); }
        else if (ev == Ev.Tap || ev == Ev.DoubleTap || ev == Ev.TapPlay || ev == Ev.Stroke) { left = Math.Min(left, 3 - ledgerTouch); ledgerTouch += Math.Max(0, left); }
        ledger = Clamp(ledger + Math.Max(left, lasting[ev] < 0 ? lasting[ev] : 0), -50, 50);
        double before = bond;
        joy = Clamp(joy + j, -50, 50);
        mood = Clamp(mood + m, 0, 100);
        fatigue = Clamp(fatigue + f, 0, 100);
        irk = Clamp(irk + i, 0, 100);
        company = Clamp(company + c, 0, 100);
        boredom = Clamp(boredom + b, 0, 100);
        Grow(g);
        // Why she feels as she does: the strongest of the effects, remembered for the panel.
        double[] moved = { j, m, i, c, b, bond - before, -f };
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
    /// <summary>What the i-th latest thing that moved her was (-1: nothing).</summary>
    public int CauseEv(int i) { return i >= 0 && i < causeCount ? causes[i].Ev : -1; }
    public Cause CauseAt(int i) { return causes[i]; }
    /// <summary>"task finished · joy +10 · 3 min ago", in the panel's language.</summary>
    public string CauseText(int i) {
        Cause c = causes[i];
        int minutes = (int)Math.Max(0, (Clock() - c.At).TotalMinutes);
        string size = (c.Delta > 0 ? "+" : "\u2212") + Math.Abs(c.Delta).ToString(Math.Abs(c.Delta) < 1 ? "0.#" : "0", CultureInfo.InvariantCulture);
        return Ev.Names[c.Ev] + (c.Count > 1 ? " ×" + c.Count : "") + " · " + effectNames[c.Field] + " " + size + " · " + (minutes < 1 ? "الآن" : minutes < 60 ? "منذ " + minutes + " د" : "منذ " + minutes / 60 + " س");
    }

    // ------------------------------------------------------------------ how it shows

    // A cheerful temperament needs more to be called happy and a gloomy one less: otherwise one is "happy" all day and the other never.
    double Shift { get { return .75 * (T(TBase) - 55); } }

    bool Enters(int b) {
        double w = b == wearBand ? 12 * wear : 0, s = Shift;
        switch (b) {
            case Band.Cross: return irk >= 45 + w;
            case Band.Tired: return Level(Energy) <= 30 - w;
            case Band.Sad: return Level(Joy) <= 35 + s - w;
            case Band.Lonely: return company >= 65 + w && bond >= 15;
            case Band.Bored: return boredom >= 60 + w;
            case Band.Excited: return Level(Joy) >= 74 + s + w && Level(Energy) >= 55;
            case Band.Happy: return Level(Joy) >= 63 + s + w;
        }
        return false;
    }
    bool Stays(int b) {         // a little past the way in, so the word does not flicker
        double w = b == wearBand ? 12 * wear : 0, s = Shift;
        switch (b) {
            case Band.Cross: return irk >= 35 + w;
            case Band.Tired: return Level(Energy) <= 38 - w;
            case Band.Sad: return Level(Joy) <= 42 + s - w;
            case Band.Lonely: return company >= 55 + w && bond >= 15;
            case Band.Bored: return boredom >= 50 + w;
            case Band.Excited: return Level(Joy) >= 66 + s + w && Level(Energy) >= 47;
            case Band.Happy: return Level(Joy) >= 56 + s + w;
        }
        return false;
    }

    /// <summary>
    /// How she feels right now, as one of the bands. A stronger feeling takes over at once; a feeling that merely
    /// fades is kept for three minutes of her time, unless something happened: the word must not flicker.
    /// </summary>
    public int Feeling {
        get {
            int found = Band.Calm;
            for (int b = Band.Cross; b > Band.Calm; b--)
                if (Enters(b) || (band == b && Stays(b))) { found = b; break; }
            if (found == band) return band;
            if (found < band && !lifted && alive - bandSince < 180) return band;
            band = found; bandSince = alive; lifted = false;
            return band;
        }
    }

    bool ShadeIs(int k, double slack) {
        double v = Level(Joy), basis = T(TBase);
        switch (k) {
            case Shade.Drowsy: return Level(Energy) <= 50 + slack;
            case Shade.Missing: return company >= 52 - slack;      // above where it settles with the user there: simply being left in peace is not missing someone
            case Shade.Restless: return boredom >= 40 - slack;
            case Shade.Low: return v <= basis - 6 + slack;
            case Shade.Content: return v >= basis + 4 - slack;
        }
        return false;
    }

    /// <summary>The shade of calm she is in (Shade.Plain when she is not calm).</summary>
    public int Mild {
        get {
            if (Feeling != Band.Calm) { shade = Shade.Plain; return shade; }
            for (int k = Shade.Drowsy; k <= Shade.Content; k++)
                if (ShadeIs(k, 0) || (shade == k && ShadeIs(k, 3))) { shade = k; return k; }
            shade = Shade.Plain;
            return shade;
        }
    }

    /// <summary>The colour her words take from her feeling: "up", "low", "lonely", "sleepy", "cross", or none.</summary>
    public string Tone { get { int f = Feeling; return f != Band.Calm ? Band.Tone[f] : Shade.Tone[Mild]; } }

    // ------------------------------------------------------------------ why, for the panel

    int LastCause(bool good, int field) {
        for (int k = 0; k < causeCount; k++) if ((field < 0 || causes[k].Field == field) && (good ? causes[k].Delta > 0 : causes[k].Delta < 0) && causes[k].Field != 4 && causes[k].Field != 3) return causes[k].Ev;
        return -1;
    }

    /// <summary>Which explanation the panel gives, as a short key: "tired.load", "cross.fail", "calm.drowsy" ...</summary>
    public string WhyKey {
        get {
            int f = Feeling;
            switch (f) {
                case Band.Tired: return loadMin >= 45 ? "tired.load" : fatigue >= 45 ? "tired.day" : "tired.night";
                case Band.Cross: { int e = -1; for (int k = 0; k < causeCount && e < 0; k++) if (causes[k].Field == 2 && causes[k].Delta > 0) e = causes[k].Ev; return e == Ev.TaskFail ? "cross.fail" : e == Ev.TooMany ? "cross.taps" : e == Ev.Shaken ? "cross.shaken" : "cross"; }
                case Band.Sad: { int e = LastCause(false, -1); return e == Ev.Lost ? "sad.lost" : e == Ev.TaskFail ? "sad.fail" : "sad"; }
                case Band.Lonely: return "lonely";
                case Band.Bored: return "bored";
                case Band.Excited: case Band.Happy: { int e = LastCause(true, -1); return e == Ev.TaskDone ? "up.done" : e == Ev.Won ? "up.won" : e == Ev.Stroke || e == Ev.Tap || e == Ev.DoubleTap || e == Ev.TapPlay ? "up.touch" : e == Ev.Back ? "up.back" : e == Ev.Video || e == Ev.Music ? "up.together" : "up"; }
            }
            return "calm." + Shade.English[Mild];
        }
    }

    static string Minutes(double minutes) { int n = (int)Math.Round(minutes); return n < 90 ? n + " د" : (n / 60) + " س" + (n % 60 >= 10 ? " و" + n % 60 + " د" : ""); }

    /// <summary>Why she feels as she does, in a line of the panel's language.</summary>
    public string Why() {
        switch (WhyKey) {
            case "tired.load": return Minutes(loadMin) + " من العمل واللعب بلا استراحة";
            case "tired.day": return "يوم طويل: تعب تراكم ولم يُعوَّض";
            case "tired.night": return "الوقت متأخر والنعاس يغلبها";
            case "cross.fail": return "مهام فشلت في وقت قصير";
            case "cross.taps": return "نقرات كثيرة متتالية";
            case "cross.shaken": return "هززتها وهي محمولة";
            case "cross": return "شيء أزعجها";
            case "sad.lost": return "خسرنا المباراة";
            case "sad.fail": return "فشلت المهمة";
            case "sad": return "يوم ثقيل عليها";
            case "lonely": return "لم تلتفت إليها منذ " + Minutes(touchMin);
            case "bored": return "لا شيء يحدث منذ " + Minutes(Math.Max(quietMin, 1));
            case "up.done": return "المهام تنجح";
            case "up.won": return "فزنا بالمباراة!";
            case "up.touch": return "دلّلتها";
            case "up.back": return "رجعت إليها";
            case "up.together": return "تستمتع معك";
            case "up": return "يوم جميل";
            case "calm.drowsy": return "طاقتها تنخفض (" + Get(Energy) + "%)";
            case "calm.missing": return "لم تلتفت إليها منذ " + Minutes(touchMin);
            case "calm.restless": return "الهدوء طال قليلاً";
            case "calm.low": return "شيء عكّر خاطرها قبل قليل";
            case "calm.content": return "كل شيء على ما يرام";
        }
        return "يوم هادئ";
    }

    /// <summary>What the user can do about it.</summary>
    public string Help() {
        string key = WhyKey;
        int dot = key.IndexOf('.');
        switch (key.StartsWith("calm", StringComparison.Ordinal) ? key : dot < 0 ? key : key.Substring(0, dot)) {
            case "tired": return "خذ استراحة حقيقية، أو دعها تنام";
            case "cross": return "امسح على رأسها بهدوء، وتهدأ وحدها";
            case "sad": return "مسحة على رأسها، أو 3 نقرات لتلعب";
            case "lonely": return "ربّت على رأسها أو امسح عليه";
            case "bored": return "3 نقرات للعب، احملها، أو موسيقى";
            case "up": return "استمر هكذا";
            case "calm.drowsy": return "استراحة قريبة تفيدها";
            case "calm.missing": return "ربّتة صغيرة تكفي";
            case "calm.restless": return "العب معها قليلاً";
            case "calm.low": return "مسحة على رأسها تفيد";
        }
        return "لا تحتاج شيئاً الآن";
    }

    /// <summary>How fast her energy moves right now, and why: "تنقص ~33/س (عمل)".</summary>
    public string EnergyNote() {
        double rate = drain[lastDoing];
        if (rate > 0) rate *= T(TTire); else if (lastDoing == Doing.Resting && personality == Sleepy) rate *= .8;
        DateTime t = Clock();
        double night = 35 * Math.Max(0, Math.Cos(2 * Math.PI * (t.Hour + t.Minute / 60.0 - 3.5 - T(TOwl)) / 24));
        return (rate > 0 ? "تنقص" : "تعود") + " ~" + Math.Round(Math.Abs(rate)) + "/س (" + Doing.Names[lastDoing] + ")" + (night >= 10 ? " + ليل" : "");
    }

    /// <summary>Whether a level rose (1) or fell (-1) noticeably in the last ten minutes or so.</summary>
    public int Trend(int level) { double d = Level(level) - trendOld[level]; return d >= 3 ? 1 : d <= -3 ? -1 : 0; }

    /// <summary>"3 أيام معاً": the days together, in the number's own grammar.</summary>
    public static string Together(int days) {
        if (days <= 1) return "أول يوم معاً";
        if (days == 2) return "يومان معاً";
        return days + (days % 100 >= 3 && days % 100 <= 10 ? " أيام معاً" : " يوماً معاً");
    }

    /// <summary>What yesterday left in her mood today, in points.</summary>
    public double Echo { get { return echo; } }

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
            case Act.Sit: fatigue = Clamp(fatigue - 2, 0, 100); break;
            case Act.Coffee: fatigue = Clamp(fatigue - 3, 0, 100); break;
            case Act.Drag: boredom = Clamp(boredom - 10, 0, 100); break;
            case Act.Dance: case Act.Victory: fatigue = Clamp(fatigue + 1, 0, 100); break;
        }
    }

    /// <summary>A helper started (3), finished (4) or failed (5) a task.</summary>
    public int TaskEvent(int kind, int finished, long now) {
        if (kind == Agents.Started) { Feel(Ev.TaskStart); return Act.Think; }
        if (kind == Agents.Failed) { Feel(Ev.TaskFail); return irk >= 40 && T(TBlame) >= .5 ? Act.Scold : Act.Error; }      // the gentle ones are sorry, never cross about it
        bool relief = failedLately && (Clock() - failedAt).TotalMinutes < 30;
        Relieved = relief;
        Feel(Ev.TaskDone);
        if (finished % 5 == 0) return Act.Dance;
        if (finished % 3 == 0 && !relief) return Act.Victory;             // every third: she points to the sky and takes her bow
        if (relief) return Act.Glad;                                      // it works again: gladness, not a party
        // One task after another within minutes: no hop for each. A glad sway, or a cheer when she is in high spirits.
        if (novelty[Ev.TaskDone] >= 4.5) return Feeling == Band.Happy || Feeling == Band.Excited ? Act.Cheer : Act.Glad;
        return Act.Celebrate;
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
        int feeling = Feeling, mild = Mild;
        bool worn = feeling == Band.Tired || mild == Shade.Drowsy, longing = feeling == Band.Lonely || mild == Shade.Missing;
        if (zone == Zone.Head) return Pick(now, Act.Pat, Act.Pat, personality == Caring || (longing && bond >= 40) ? Act.Heart : Act.Shy);      // a pat on the head
        if (worn) return Pick(now, Act.Curious, Act.Shy);                  // worn out: no jokes and no dancing
        if (zone == Zone.Legs) return personality == Timid ? Pick(now, Act.Shy, Act.Curious) : Pick(now, Act.Joke, Act.Butterfly, Act.Dance, Act.Victory);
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
    public int Shaken() { Feel(Ev.Shaken); return Dizzy(); }
    /// <summary>How she shows that she was handled roughly: upset, or cross when she has had enough of it.</summary>
    public int Dizzy() { return irk > 50 && !Gentle ? Act.Scold : Act.Error; }
    /// <summary>Whether being whirled about is fun for her right now: in high spirits, or cheerful by nature and not cross.</summary>
    public bool Thrilled { get { int f = Feeling; return irk < 20 && (f == Band.Excited || f == Band.Happy || personality == Cheerful); } }

    /// <summary>The hello for someone who was away: a wave, or open arms when she missed them.</summary>
    public int Welcome() { return company >= 50 ? Act.Glad : Act.Greet; }

    /// <summary>The first hello of a new day strengthens the bond; days apart weaken it a little.</summary>
    public void NewDay(int daysAway) {
        if (daysAway <= 1) Feel(Ev.NewDay);
        else bond = Clamp(bond - Math.Min(12, 2 * daysAway), 0, 100);
        // Yesterday colours today a little: only after a real night apart, so midnight in a running evening changes nothing.
        if (!rested) { pendingDays = Math.Max(pendingDays, Math.Max(1, daysAway)); return; }
        rested = false;
        LayEcho(daysAway);
    }

    void LayEcho(int daysAway) {
        echo = Clamp(.8 * ledger, -6, 6) * Math.Pow(.5, Math.Max(0, daysAway - 1));
        ledger = ledgerDone = ledgerTouch = 0;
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
        double[] values = { joy, irk, mood, fatigue, company, boredom, bond, bondToday, echo, ledger };
        var parts = new string[values.Length + 3];
        parts[0] = "3";
        for (int i = 0; i < values.Length; i++) parts[i + 1] = values[i].ToString("0.##", CultureInfo.InvariantCulture);
        parts[values.Length + 1] = bondDay.ToString(CultureInfo.InvariantCulture);
        parts[values.Length + 2] = Unix().ToString(CultureInfo.InvariantCulture);
        return string.Join(" ", parts);
    }

    /// <summary>
    /// Takes up where she left off; the time the program was closed counts as rest. A damaged entry is ignored whole.
    /// Read: the present format (13 parts, "3"), the one before it (11 parts, "2") and the first one (5 parts: only the bond).
    /// </summary>
    public void Restore(string text) {
        string[] parts = (text ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        double old;
        if (parts.Length == 5 && parts[0] != "2" && parts[0] != "3") {        // the earliest format: only the bond means the same thing now (a cut-off later entry is not one)
            if (double.TryParse(parts[4], NumberStyles.Float, CultureInfo.InvariantCulture, out old) && old >= 0 && old <= 100) bond = old;
            return;
        }
        bool before = parts.Length == 11 && parts[0] == "2";
        if (!before && !(parts.Length == 13 && parts[0] == "3")) return;
        var read = new double[before ? 8 : 10];
        double[] low = { -50, 0, 0, 0, 0, 0, 0, 0, -6, -50 }, high = { 50, 100, 100, 100, 100, 100, 100, 3, 6, 50 };
        for (int i = 0; i < read.Length; i++)
            if (!double.TryParse(parts[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out read[i]) || !(read[i] >= low[i] && read[i] <= high[i])) return;     // also refuses NaN
        int day; long saved;
        if (!int.TryParse(parts[read.Length + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out day) || !long.TryParse(parts[read.Length + 2], NumberStyles.Integer, CultureInfo.InvariantCulture, out saved)) return;
        joy = read[0]; irk = read[1]; mood = read[2]; fatigue = read[3]; company = read[4]; boredom = read[5]; bond = read[6]; bondToday = read[7]; bondDay = day;
        if (before) { echo = ledger = 0; mood = T(TBase) + .5 * (mood - T(TBase)); joy *= .5; }      // the mood used to creep up with every finished task: half of that is taken back once
        else { echo = read[8]; ledger = read[9]; }
        ClosedSeconds = Math.Max(0, Unix() - saved);
        Advance(ClosedSeconds, Doing.Resting);
        lifted = true; Snapshot();
    }
}
