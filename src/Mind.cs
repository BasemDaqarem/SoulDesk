using System;
using System.Globalization;

/// <summary>Where on the figure the pointer is.</summary>
enum Zone { Head, Body, Legs }

/// <summary>
/// Her inner state. Feelings of the moment fade over minutes, the mood under them moves over hours,
/// three needs (rest, company, something to do) grow with time and are met by what happens, and the
/// bond grows over days. Everything that happens to her goes through Feel, which also remembers why.
/// She has a life of her own as well: small moments that nobody caused (Moment) and a slow wave in her energy.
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

    /// <summary>How she feels, in a word. The strongest wins; of two about as strong, the later one.</summary>
    public static class Band {
        public const int Calm = 0, Happy = 1, Excited = 2, Bored = 3, Lonely = 4, Sad = 5, Tired = 6, Cross = 7;
        public static readonly string[] Names = { "هادئة", "سعيدة", "متحمسة", "ضجرانة", "مشتاقة", "حزينة", "متعبة", "منزعجة" };
        public static readonly string[] English = { "calm", "happy", "excited", "bored", "lonely", "sad", "tired", "cross" };
        internal static readonly string[] Tone = { null, "up", "up", "bored", "lonely", "low", "sleepy", "cross" };
    }

    /// <summary>The kinds of things she does by herself; her feelings decide which kind fits now.</summary>
    public static class Family {
        public const int Calm = 0, Playful = 1, Affectionate = 2, Restless = 3, Tired = 4, Sulky = 5, Focused = 6,
            Blues = 7,          // sad: not cross with anybody, only quiet and to herself
            Spirits = 8,        // excited: more than play
            Count = 9;
        public static readonly string[] Names = { "الهدوء", "اللعب", "القرب منك", "الحركة", "الراحة", "العزلة", "العمل", "الخلوة بنفسها", "الانطلاق" };
        public static readonly string[] English = { "calm", "playful", "affectionate", "restless", "tired", "sulky", "focused", "blues", "spirits" };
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
            "رمية أو أرجحة خفيفة", "رمية قوية", "ارتطمت بحافة الشاشة", "سحب سريع جداً" };
    }

    /// <summary>
    /// A small moment of her own: nobody did it, it came to her. It turns her towards one feeling at once and holds her there
    /// for a while (Take). "Force": how far it takes her; "Lift": what it does to her energy besides; "Who": how well it suits
    /// each personality, one digit each (0: never); "When": the same for morning, afternoon, evening and night.
    /// The name is what the panel gives as the reason, so it says what happened and never blames the user.
    /// </summary>
    public sealed class Moment {
        public readonly string Key, Name, Who, When; public readonly int Band; public readonly double Force, Lift;
        public Moment(string key, int band, string name, double force, double lift, string who, string when) { Key = key; Band = band; Name = name; Force = force; Lift = lift; Who = who; When = when; }
    }
    public static readonly Moment[] Moments = {
        //                                                                                    dynamic timid cheerful caring moody diligent sleepy
        new Moment("daydream", Band.Calm, "تسرح بأفكارها", 0, 0, "1211223", "1222"),
        new Moment("stillness", Band.Calm, "تستمتع بلحظة هدوء", 1, 0, "1212122", "2122"),
        new Moment("tidy", Band.Calm, "رتّبت أفكارها", 1, 0, "2111131", "2211"),
        new Moment("light", Band.Calm, "تتأمل الضوء من حولها", 0, 0, "1222212", "2121"),
        new Moment("warm_cup", Band.Calm, "كوب دافئ أراحها", 1, 4, "1122122", "2122"),
        new Moment("clouds", Band.Calm, "تتابع غيمة تمرّ بهدوء", 0, 0, "1222112", "2210"),
        new Moment("deep_breath", Band.Calm, "أخذت نفساً عميقاً", 1, 0, "2112221", "1221"),

        new Moment("funny_memory", Band.Happy, "تذكّرت موقفاً مضحكاً", 1, 0, "2232112", "1222"),
        new Moment("tune", Band.Happy, "لحن جميل يدور في رأسها", .9, 3, "2232222", "2221"),
        new Moment("hair_good", Band.Happy, "شعرها مرتّب كما تحب", .8, 0, "1221211", "3111"),
        new Moment("kind_story", Band.Happy, "قرأت قصة لطيفة", .9, 0, "1213121", "1122"),
        new Moment("small_win", Band.Happy, "أنهت شيئاً كانت تؤجّله", 1.1, 0, "2111131", "2211"),
        new Moment("sweet_smell", Band.Happy, "رائحة ذكّرتها بشيء حلو", 0.9, 0, "1212112", "2121"),
        new Moment("bird", Band.Happy, "عصفور غرّد قريباً منها", 1, 0, "1222112", "3210"),
        new Moment("kind_word", Band.Happy, "تذكّرت كلمة طيبة سمعتها", 1, 0, "2222211", "1122"),

        new Moment("idea", Band.Excited, "خطرت لها فكرة جديدة", 1, 8, "3121231", "2222"),
        new Moment("second_wind", Band.Excited, "دبّت فيها طاقة مفاجئة", .9, 22, "3121112", "1221"),
        new Moment("solved", Band.Excited, "حلّت لغزاً صعباً", 1.1, 6, "1212231", "1221"),
        new Moment("plan", Band.Excited, "تخطّط لشيء جميل", 1, 6, "2223111", "2221"),
        new Moment("dance_step", Band.Excited, "أتقنت خطوة رقص جديدة", 1.1, 8, "2231101", "1221"),
        new Moment("new_song", Band.Excited, "اكتشفت أغنية تحمّسها", 1, 6, "3131211", "1222"),
        new Moment("new_game", Band.Excited, "اخترعت لعبة جديدة", 1, 8, "3231111", "1221"),
        new Moment("surprise", Band.Excited, "تحضّر مفاجأة صغيرة", 1.1, 6, "1223111", "1221"),

        new Moment("seen_all", Band.Bored, "رأت كل ما حولها من قبل", 1, 0, "2131211", "1221"),
        new Moment("dull_book", Band.Bored, "كتابها صار مملاً", .9, 0, "2212122", "1122"),
        new Moment("slow_clock", Band.Bored, "الوقت يمشي ببطء شديد", 1.1, -3, "3121222", "1311"),
        new Moment("no_game", Band.Bored, "لا تجد لعبة تسلّيها", 1, 0, "2131101", "1221"),
        new Moment("same_song", Band.Bored, "الأغنية نفسها للمرة العاشرة", 1, 0, "2121211", "1221"),
        new Moment("blank_page", Band.Bored, "ورقة بيضاء ولا فكرة", 1, 0, "2111121", "2221"),
        new Moment("fidgets", Band.Bored, "لا تعرف ماذا تفعل بيديها", 0.9, 0, "3231111", "1221"),

        new Moment("wants_company", Band.Lonely, "تتمنى رفقة قريبة", 1, 0, "1222112", "1222"),
        new Moment("old_photo", Band.Lonely, "صورة قديمة أثارت حنينها", 1.1, 0, "1213211", "1121"),
        new Moment("old_song", Band.Lonely, "أغنية ذكّرتها بأيام مضت", 1, 0, "1222211", "1122"),
        new Moment("long_talk", Band.Lonely, "تحنّ إلى حديث طويل", .9, 0, "2122111", "1123"),
        new Moment("empty_chair", Band.Lonely, "كرسي فارغ بجانبها", 1, 0, "1212111", "1122"),
        new Moment("too_quiet", Band.Lonely, "هدوء أكثر مما تحب", 1, 0, "2131111", "1122"),
        new Moment("old_letter", Band.Lonely, "أعادت قراءة رسالة قديمة", 1.1, 0, "1213211", "1221"),

        new Moment("sad_story", Band.Sad, "قرأت قصة حزينة", 1, 0, "1213121", "1122"),
        new Moment("a_word", Band.Sad, "كلمة علقت في بالها", 1.1, 0, "1311321", "1221"),
        new Moment("lost_thing", Band.Sad, "ضاع منها شيء تحبه", 1, 0, "2222121", "2211"),
        new Moment("cloud", Band.Sad, "غيمة عابرة على خاطرها", .8, -3, "1211212", "1122"),
        new Moment("flower", Band.Sad, "ذبلت زهرتها الصغيرة", 1, 0, "1222111", "2210"),
        new Moment("sad_tune", Band.Sad, "لحن حزين علق في رأسها", 1, 0, "1212211", "1122"),
        new Moment("sad_dream", Band.Sad, "حلم حزين ما زال معها", 0.9, 0, "1211212", "3211"),

        new Moment("bad_night", Band.Tired, "لم تنم جيداً", 1.1, 0, "1111212", "4100"),
        new Moment("after_lunch", Band.Tired, "عيناها ثقيلتان بعد الغداء", 1, 0, "1111112", "0400"),
        new Moment("yawns", Band.Tired, "تثاؤب لا يتوقف", 1, 0, "1121113", "1123"),
        new Moment("late_book", Band.Tired, "سهرت على كتاب أمس", .9, 0, "1212131", "3210"),
        new Moment("heavy_head", Band.Tired, "رأسها ثقيل قليلاً", .9, 0, "1112221", "1222"),
        new Moment("stiff", Band.Tired, "كتفاها متعبتان", 0.9, 0, "2111121", "1221"),
        new Moment("warm_air", Band.Tired, "دفء الهواء ينعّسها", 1, 0, "1121113", "0211"),
        new Moment("many_dreams", Band.Tired, "أحلام كثيرة لم تدعها ترتاح", 1, 0, "1212212", "3100"),

        new Moment("hair_bad", Band.Cross, "شعرها لا ينضبط اليوم", .9, 0, "1121211", "3111"),
        new Moment("riddle", Band.Cross, "لغز لا تستطيع حلّه", 1.1, 0, "2111231", "1221"),
        new Moment("spilled", Band.Cross, "انسكبت قهوتها", 1, 0, "2112212", "3211"),
        new Moment("tangled", Band.Cross, "سمّاعتها متشابكة كالعادة", 0.9, 0, "2121211", "1221"),
        new Moment("lost_page", Band.Cross, "ضاعت منها صفحة كتابها", 1, 0, "1112121", "1122"),
        new Moment("sleeve", Band.Cross, "كمّها لا يثبت في مكانه", 0.9, 0, "1121211", "2211"),
        new Moment("noise", Band.Cross, "ضجيج لا يدعها تركّز", 1, 0, "1111332", "1222") };
    // How much of her time each personality would spend in each feeling if it were up to her (calm, happy, excited, bored,
    // lonely, sad, tired, cross). What she has had less of than this lately comes to her more easily (Choose).
    internal static readonly double[,] want = {
        { .12, .10, .34, .27, .03, .03, .06, .05 }, { .45, .09, .02, .02, .27, .10, .03, .02 }, { .12, .45, .10, .09, .10, .08, .03, .03 }, { .14, .46, .04, .02, .21, .08, .03, .02 },
        { .31, .08, .12, .05, .02, .12, .03, .27 }, { .54, .05, .01, .03, .04, .05, .05, .23 }, { .46, .09, .02, .11, .05, .03, .22, .02 } };
    // Left to herself she stays in one feeling for 13 to 16 minutes and then turns to the next one. By personality, the lively ones a
    // little sooner: at least, at most, counted up to the next whole minute (she looks at herself once a minute).
    static readonly double[,] between = { { 12, 15 }, { 13, 16 }, { 12, 15 }, { 13, 16 }, { 12, 15 }, { 13, 16 }, { 13, 16 } };
    const double AgainAfter = 90;                                   // the same moment not twice within so many minutes
    const double HeldOnce = 35, KeptOnce = 180;                     // what an entry written by the version before this one may hold in their place
    const double AfterEvent = 3, AfterHello = 3;                    // minutes without a moment after something strong, and after a hello
    // After good news no low moment for so long (at least, at most: not by the clock): "finished!" and then lonely would look
    // like an answer to it. One short task after another bars them only for a moment each.
    const double AfterGood = 5, AfterGoodMost = 9;
    const double AfterBad = 8;                                      // and after a loss, a failure or rough handling nothing merry comes to her by itself for so long
    const double Swing = 2;                                         // minutes in which a moment, or an answer, has gone half of its way, and half of its way back
    const double WearOver = 12;                                     // minutes after which a feeling is worn: from then on it is hardest to stay in
    const double AtLeast = 120, NotBack = 180;                      // seconds a feeling lasts when nothing happens, and before it gives way to the one it replaced

    // What each event does: joy of the moment, the slow mood, irritation, need for company, boredom, bond.
    // Boredom is met by what is done together (touch, play, music, a film); small things that merely happen hardly touch it.
    // The need for the user is not in points but in shares (eased): a pat takes a part of the longing, never all of it.
    static readonly double[,] effect = {
        { 0, 0, 0, 0, -5, 0 }, { 10, 1, -8, 0, -10, .2 }, { -8, -2.5, 12, 0, 0, 0 }, { 0, 0, 0, 0, -2, 0 }, { 3, .5, 0, 0, -6, .1 },
        { 5, 1, 0, 0, -10, .25 }, { 8, 1, 0, 0, -28, .1 }, { -6, -2, 18, 0, -5, -.5 }, { 10, 1.5, -3, 0, -8, .5 }, { -4, -.5, 9, 0, -5, -.1 },
        { -5, -2, 14, 0, 0, -.3 }, { 0, 0, 5, 0, 0, 0 }, { 4, 1, 0, 0, -15, 0 }, { 5, 0, 0, 0, -18, 0 }, { 5, 1, 0, 0, -22, 0 },
        { 1, 0, 0, 0, -5, 0 }, { 4, 0, 0, 0, -5, 0 }, { -5, -.5, 0, 0, 0, 0 }, { 0, 0, 3, 0, 0, 0 }, { 5, 0, 0, 0, -25, 0 }, { 4, .2, 0, 0, -3, 0 },
        { 1.5, 0, 0, 0, 0, 0 }, { 8, .5, 0, 0, -6, 0 }, { -3, -.5, 6, 0, 0, 0 }, { 1, 0, 0, 0, 0, 0 }, { -4, -1, 10, 0, 0, 0 }, { 12, 5, 0, 0, -20, 0 },
        { -16, -4, 9, 0, 0, 0 }, { 2, 0, 0, 0, 0, 0 }, { 12, 2, 0, 0, -10, 1 }, { 4, 0, 0, 0, 0, 1 },
        { 3, 0, 0, 0, -14, 0 }, { -6, -1.5, 12, 0, -8, -.3 }, { -4, -.5, 8, 0, 0, 0 }, { -2, 0, 6, 0, -8, 0 } };
    // The share of her need for the user that each thing done together takes away. A return is reckoned by how long she was alone (Eased).
    static readonly double[] eased = new double[Ev.Count];
    // What an event costs her in energy (a failure and a lost match wear her out, a win lifts her), and what it leaves for tomorrow.
    static readonly double[] tiring = new double[Ev.Count], lasting = new double[Ev.Count];
    static Mind() {
        tiring[Ev.TaskFail] = 3; tiring[Ev.TaskDone] = -1.5; tiring[Ev.Music] = -4; tiring[Ev.Special] = -4; tiring[Ev.GameStart] = -3; tiring[Ev.TapPlay] = 2; tiring[Ev.Tossed] = 1; tiring[Ev.Died] = 1; tiring[Ev.Aced] = 1; tiring[Ev.Lost] = 4.5; tiring[Ev.Shaken] = 3; tiring[Ev.Won] = -5; tiring[Ev.Hurled] = 2; tiring[Ev.Bumped] = 2; tiring[Ev.Rushed] = 1;
        for (int ev = 0; ev < Ev.Count; ev++) turns[ev] = brings[ev] = -1;
        eased[Ev.Stroke] = .15; eased[Ev.TapPlay] = .12; eased[Ev.DoubleTap] = .07; eased[Ev.Tap] = eased[Ev.Tossed] = .05; eased[Ev.Video] = .06; eased[Ev.Won] = eased[Ev.Special] = .1;
        Brings(Family.Affectionate, Ev.Stroke, Ev.DoubleTap, Ev.Back, Ev.Special, Ev.NewDay); Brings(Family.Playful, Ev.TapPlay, Ev.Tossed, Ev.Music, Ev.Good, Ev.GameStart);
        Brings(Family.Spirits, Ev.TaskDone, Ev.Won, Ev.Big); Brings(Family.Blues, Ev.TaskFail, Ev.Lost, Ev.Bad); Brings(Family.Calm, Ev.Video); Brings(Family.Sulky, Ev.TooMany);
        Turns(Band.Happy, 3, 6, Ev.TaskDone, Ev.TapPlay, Ev.Stroke, Ev.Music, Ev.Back, Ev.Big); Turns(Band.Happy, 2.5, 4.5, Ev.Tap, Ev.DoubleTap, Ev.Tossed, Ev.Kill); Turns(Band.Happy, 6, 10, Ev.Won, Ev.Special);
        Turns(Band.Sad, 3, 6, Ev.TaskFail, Ev.Aced); Turns(Band.Sad, 2, 3, Ev.Died); Turns(Band.Sad, 5, 9, Ev.Lost);
        lasting[Ev.TaskDone] = 1; lasting[Ev.TaskFail] = -1.5; lasting[Ev.Won] = 4; lasting[Ev.Lost] = -3; lasting[Ev.TooMany] = -2; lasting[Ev.Shaken] = -2; lasting[Ev.Hurled] = -1.5; lasting[Ev.Special] = 3;
        lasting[Ev.Tap] = lasting[Ev.DoubleTap] = lasting[Ev.TapPlay] = .5; lasting[Ev.Stroke] = 1;
    }
    // Which way each event turns her, whatever she felt before (Stir), and for how many minutes: at least, at most. -1: it only
    // moves her levels. A failure makes her sad, or cross once she has had enough of it (Fed).
    static readonly int[] turns = new int[Ev.Count];
    // The kind of story each event brings after its answer (-1: none), as long as it suits what she feels.
    static readonly int[] brings = new int[Ev.Count];
    static void Brings(int family, params int[] events) { foreach (int ev in events) brings[ev] = family; }
    const double BroughtFor = 480;                                  // seconds in which such a story still belongs to what happened
    int brought = -1; double broughtAt;
    /// <summary>Counts what has happened that brings a story, so that whoever tells her stories can let the next one come soon.</summary>
    public int BroughtCount { get; private set; }
    static readonly double[,] stays = new double[Ev.Count, 2];
    static void Turns(int band, double least, double most, params int[] events) { foreach (int ev in events) { turns[ev] = band; stays[ev, 0] = least; stays[ev, 1] = most; } }
    // By personality: how long what happens keeps her in the feeling it turned her to, good and bad, and how far above
    // the word "glad" a good thing takes her: the dynamic and the moody one into high spirits, the others stay glad.
    static readonly double[] glows = { .9, .7, 1.4, 1.4, .6, .65, .65 }, hurts = { .8, 1.3, .6, 1, 1.4, 1, .8 }, lifts = { 3.9, -1, 0, 0, 3.9, -1, -1 };
    static readonly string[] effectNames = { "سعادة", "مزاج", "انزعاج", "حاجة إليك", "ملل", "أُلفة", "طاقة" };

    // A personality is one row: resting mood, how strongly good and bad things land, how easily and how long she is
    // irritated (half-life in minutes), how fast she tires (a factor on every drain of energy), how late her night is (hours),
    // how slowly she gets bored (hours of nothing happening), taps she puts up with, how slowly she drifts off when left alone,
    // how much she blames a failed task, the irritation from which she is cross, and plain drowsiness.
    const int TBase = 0, TJoyGain = 1, THurt = 2, TIrkGain = 3, TIrkHalf = 4, TTire = 5, TOwl = 6, TBore = 7, TPatience = 8, TCalm = 9, TBlame = 10, TCrossAt = 11, TDrowsy = 12;
    static readonly double[,] trait = {
        { 55, 1.00, 1.00, 1.00, 5.0, 1.00, 0, 1.9, 4, 1.00, 1.00, 50, 0 },
        { 50, 0.87, 1.40, 0.52, 2.6, 1.05, -.3, 3.3, 3, 1.20, 0.30, 68, 0 },
        { 57, 1.30, 0.60, 0.52, 1.7, 0.87, .7, 1.0, 6, 0.74, 0.75, 66, 0 },
        { 60, 1.13, 1.05, 0.42, 2.6, 1.00, 0, 3.3, 5, 1.00, 0.20, 66, 0 },
        { 43, 0.75, 1.45, 1.70, 16, 1.05, .3, 2.2, 2, 1.07, 1.70, 38, 0 },
        { 52, 1.00, 0.95, 1.00, 6.5, 0.80, -1.3, 4.8, 4, 1.47, 1.25, 50, 0 },
        { 51, 0.86, 0.85, 0.75, 3.8, 1.15, 1.3, 6.0, 4, 0.57, 0.75, 58, 6 } };
    // Energy per hour by what is going on (drains are multiplied by the personality's factor). A session of an hour or two
    // must show; a few minutes away must not undo it: only a real rest gives much back.
    // The tiredness each thing leads to in the end: within Slowing of it she tires more and more slowly, so a long day does
    // not end at the floor; and after hard work, easy hours with the user let her recover slowly down to theirs.
    static readonly double[] drain = { 32, -22, -45, 33, 31, 32, -20, 31 }, tiredTo = { 55, 0, 0, 72, 55, 54, 0, 56 };
    const double Slowing = 11;
    // The wave of her own in her energy: how far it goes either way, and how many minutes it takes, by personality. None of
    // these divides a day, so it stands elsewhere at the same hour of the next day.
    const double WaveSize = 20;
    static readonly double[] wavePeriod = { 52, 59, 46, 61, 49, 64, 57 };
    // The need for the user settles towards this, over so many minutes. With the user there but never touching her it grows
    // slowly, and after an hour and a quarter she longs: her company is met by touch, and by a film together. A match
    // is something the two do together, if less so than a film: she fights beside the player, and is not lonely over it.
    static readonly double[] companyTo = { 90, 100, 100, 70, 40, 50, 90, 90 }, companyOver = { 80, 75, 75, 95, 90, 90, 240, 80 };
    // How much each personality leans to each family (calm, playful, affectionate, restless, tired, sulky, focused, blues, high spirits).
    static readonly double[,] lean = {
        { 1, 1.1, 1, 1.1, 1, 1, 1, .9, 1.35 }, { 1.3, .7, 1.1, .7, 1, 1, 1, 1.3, .85 }, { .7, 1.5, 1.1, 1.2, .8, .6, .9, .7, 1.7 }, { 1, .9, 1.6, .8, 1, .7, 1, 1.1, 1.05 },
        { .9, .8, .7, 1, 1.1, 1.6, 1, 1.3, .95 }, { 1, .7, .8, .8, .9, 1, 1.6, .9, .85 }, { 1.1, .7, 1, .6, 1.6, 1, .8, 1, .85 } };
    static readonly int[][] members = {
        new[] { Act.Curious, Act.Mirror, Act.Read, Act.Sit },
        new[] { Act.Butterfly, Act.Joke, Act.Dance, Act.Glad, Act.Mirror, Act.Victory },
        new[] { Act.Heart, Act.Shy, Act.Glad },
        new[] { Act.WalkRight, Act.WalkLeft, Act.Butterfly, Act.Curious, Act.Coffee },
        new[] { Act.Sit, Act.Coffee, Act.Bored },
        new[] { Act.Bored, Act.Sit },
        new[] { Act.Read, Act.Work, Act.Coffee },
        new[] { Act.Sit, Act.Read, Act.Bored },
        new[] { Act.Dance, Act.Victory, Act.Laugh, Act.Cheer, Act.Joke } };
    /// <summary>One thing that moved her, for the panel. "Ev" is -1 for a moment of her own, and "Own" then says which.</summary>
    public struct Cause { public DateTime At; public int Ev, Own, Field, Count; public double Delta, Cheer; }      // "Cheer": what it did to her mood, whatever else it did more of

    /// <summary>
    /// Whether she has a life of her own: the moments and the wave in her energy. Off, only what happens to her moves her;
    /// the checks of single events and the trial need that.
    /// </summary>
    public bool OwnLife = true;

    double joy, irk, mood = 55, fatigue = 15, company = 30, boredom = 20, bond = 20;
    double heat, wins;              // recent failures and successes, fading
    double echo, ledger, ledgerDone, ledgerTouch;      // what yesterday left in her mood, and what today will leave
    readonly double[] novelty = new double[Ev.Count];  // how often each thing happened in the last twenty minutes or so
    double longed;                   // how much she longed for the user when the last touch or return came, 0 to 1
    double aloneMin, hereMin;        // minutes of the last absence, and since it ended
    double alive, bandSince, restRun, loadMin, quietMin, touchMin, trendAt;     // in seconds and minutes of time that passed for her (never the clock: tests freeze it)
    double liftedBy;               // whether that was good (above 0) or bad (below 0)
    double liftedAt;                // when something last happened to her that may change the word at once, on the scale of "alive"
    bool rested;                    // a long rest was had in the last two hours
    bool laid;                      // the rest going on has already laid yesterday's trace down
    int pendingDays;                // a new day began with no rest behind it: yesterday's trace waits for the night's rest
    double sinceRest, easeMin;      // minutes awake since that rest; minutes without work or play
    readonly double[] trendMid = new double[6];
    /// <summary>The task that just ended was the first to work after a failure.</summary>
    public bool Relieved { get; private set; }
    int wearBand, shade, lastDoing;
    // Her own life. "sway" is what a moment adds to a level (joy, energy, irritation, company, boredom) on top of what events
    // made of it; it moves towards "rest" while the moment holds and back to nothing afterwards.
    const int Swayed = 5;
    readonly double[] sway = new double[Swayed], rest = new double[Swayed];
    int moment = -1;                // the moment that holds her now, or the last one that did
    double holds, momentSince, lastHeld;        // she is held until then; it began then; it let her go then (all on the scale of "alive")
    const double Undrawn = -1e6;
    double untilNext = Undrawn;     // minutes of her time until she turns to her next feeling; below nothing: it is due and waits for a quiet minute
    bool spell;                     // until then she keeps the feeling she is in, with no moment behind it: it grew out of her day
    double strongAt = -1e9, helloAt = -1e9, goodUntil = -1e9, badAt = -1e9;
    double roughAt = -1e9; int roughBy = -1;                 // when she was last handled roughly, and what that was
    /// <summary>For some minutes after it that is what is on her mind: not that she misses a pat, or has nothing to do.</summary>
    bool Sore { get { return alive - roughAt < 240; } }
    /// <summary>Something bad happened not long ago (AfterBad).</summary>
    bool Hurt { get { return alive - badAt < AfterBad * 60; } }
    readonly double[] lately = new double[8];       // the share of her time she spent in each feeling over the last hours
    readonly double[] cameAt = new double[Moments.Length];      // when each moment last came to her
    int leftBand;                   // the feeling before this one
    readonly double[] leftAt = new double[8];       // when she last left each feeling
    /// <summary>She was in this feeling within the last hour: by herself she hardly goes back to it. Calm lies between the others and does not count.</summary>
    bool JustHad(int b) { return b != Band.Calm && alive - leftAt[b] < 3600; }
    int stirred = -1, stirredBy;    // the feeling that something real has just turned her to, and what that was (-1: none)
    bool stirredLow;                // she was low before it: then it makes her glad, not wild with joy
    double stirredUntil;            // it lasts until then, on the scale of "alive"
    uint dice;                      // her own chances, apart from the choice of clips: kept over a restart
    double mark, marked, behind, unmet;     // the next minute mark and the last one; how far the clock is ahead of the time being lived through; needs unmet, in points of mood
    bool look = true;               // something changed: how she feels is looked at anew
    int pastime;                    // the clip that being left alone has just led to
    double wear;                    // how long she has been in wearBand: a feeling held long is harder to stay in
    readonly double[] trendOld = new double[6];
    /// <summary>How long the program was closed before it was started now, in seconds.</summary>
    public double ClosedSeconds { get; private set; }
    double bondToday; int bondDay;  // the bond grows by a few points a day at most
    bool failedLately; DateTime failedAt;
    int band;
    readonly Cause[] causes = new Cause[12];
    int causeCount;
    readonly int[] recent = new int[5];
    readonly long[] readyAt = new long[Act.Count + 1];
    readonly Random random;
    int personality, stage;         // stage: 0 fresh, 1 fidgeted, 2 sat down, 3 fell asleep
    long lastStroke = long.MinValue / 2;

    /// <summary>The local time. Replaced by the trial and the simulation, so results do not depend on when they run.</summary>
    public Func<DateTime> Clock = () => DateTime.Now;

    public Mind(Random random) { this.random = random; ForgetStories(); ForgetLife(); Snapshot(); }

    DateTime Now { get { DateTime t = Clock(); return behind > 0 ? t.AddSeconds(-behind) : t; } }

    void Snapshot() { trendAt = alive; for (int i = 0; i < trendOld.Length; i++) trendOld[i] = trendMid[i] = Level(i); }
    public int Personality { get { return personality; } }
    double T(int column) { return trait[personality, column]; }
    static double Clamp(double v, double low, double high) { return v < low ? low : v > high ? high : v; }

    /// <summary>The six levels the panel shows, 0 to 100.</summary>
    public int Get(int i) { return (int)Math.Round(Level(i)); }
    double Level(int i) {
        switch (i) {
            case Joy: return Clamp(mood + joy + sway[Joy], 0, 100);
            case Energy: return Clamp(Awake(Now) + sway[Energy], 5, 100);
            case Irk: return Clamp(irk + sway[Irk], 0, 100);
            case Company: return Clamp(company + sway[Company], 0, 100);
            case Boredom: return Clamp(boredom + sway[Boredom], 0, 100);
            default: return bond;
        }
    }

    /// <summary>Her energy by her tiredness, the hour and her own wave. The lower she is, the less the wave takes: a long day does not end at the floor.</summary>
    double Awake(DateTime t) {
        double left = 100 - Clamp(fatigue + Night(t) + T(TDrowsy), 0, 100), wave = Wave(t);
        return left + (wave < 0 ? wave * Clamp(left / 40, .3, 1) : wave);
    }

    /// <summary>What the hour takes from her energy: most at half past three.</summary>
    double Night(DateTime t) { return 35 * Math.Max(0, Math.Cos(2 * Math.PI * (t.Hour + t.Minute / 60.0 - 3.5 - T(TOwl)) / 24)); }

    /// <summary>The slow wave in her energy, by the clock and by who she is. By universal time: summer time or a journey must not throw her energy about.</summary>
    internal double Wave(DateTime t) { double p = wavePeriod[personality]; return OwnLife ? WaveSize * Math.Sin(2 * Math.PI * (t.ToUniversalTime().Ticks / (double)TimeSpan.TicksPerMinute % p) / p + 1.7 * personality) : 0; }

    public void Select(int kind) {
        int old = personality;
        personality = Math.Max(0, Math.Min(Personalities.Length - 1, kind)); stage = 0;
        mood = Clamp(mood + trait[personality, TBase] - trait[old, TBase], 0, 100);     // the feelings stay; the temperament under them changes
        for (int b = 0; b < lately.Length; b++) lately[b] = want[personality, b];
        look = true;
    }

    /// <summary>For the checks: back to this personality's rest, keeping the bond.</summary>
    public void Settle() {
        joy = irk = heat = wins = 0; mood = T(TBase); fatigue = 15; company = 30; boredom = 20; band = 0; stage = 0; failedLately = false;
        echo = ledger = ledgerDone = ledgerTouch = wear = loadMin = quietMin = touchMin = restRun = 0; wearBand = shade = 0; liftedAt = alive; rested = laid = false; pendingDays = 0; sinceRest = easeMin = 0;
        Array.Clear(novelty, 0, novelty.Length); Snapshot();
        causeCount = 0; Array.Clear(recent, 0, recent.Length); Array.Clear(readyAt, 0, readyAt.Length);
        ForgetStories(); ForgetLife(); Snapshot();
    }

    /// <summary>For the checks: sets one level directly (Energy is set through tiredness).</summary>
    public void Put(int level, double value) {
        liftedAt = alive; look = true; stirred = -1;
        if (level < Swayed) sway[level] = rest[level] = 0;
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

    /// <summary>
    /// Lets this much time pass. The result is the same whether it comes in two-second ticks or as one night: what fades does
    /// so by a formula that does not care, and all that is decided (how she feels, a moment of her own) is decided on marks a
    /// minute of her time apart, ten while nobody is there. The clock is taken to stand at the end of the time that passes.
    /// </summary>
    public void Advance(double seconds, int doing) {
        if (!(seconds > 0)) return;
        if (doing < 0 || doing >= Doing.Count) doing = Doing.Present;
        seconds = Math.Min(seconds, 30 * 86400.0);
        double apart = doing == Doing.Resting || doing == Doing.Away ? 600 : 60;
        if (doing != lastDoing) { mark = Math.Min(mark, alive + apart); lastDoing = doing; behind = seconds; Unmet(); }
        while (seconds > 1e-9) {
            double step = Math.Min(seconds, Math.Max(1e-3, mark - alive));
            Step(step, doing); seconds -= step;
            behind = seconds > 1e-9 ? seconds : 0;
            if (alive < mark - 1e-6) continue;
            mark = alive + apart;
            Unmet(); look = true;
            Live(doing, (alive - marked) / 60);
            marked = alive;
            int felt = Feeling;     // followed whether or not anybody looks
        }
        behind = 0;
    }

    /// <summary>Needs that go unmet for long lower her mood.</summary>
    void Unmet() { unmet = Math.Min(15, .2 * Math.Max(0, company - 72) + .15 * Math.Max(0, boredom - 55) + .25 * Math.Max(0, 35 - Level(Energy))); }

    void Step(double dt, int doing) {
        double hours = dt / 3600, minutes = dt / 60;
        bool resting = doing == Doing.Resting, asleep = resting || doing == Doing.Napping;
        alive += dt;
        joy *= Math.Exp(-dt * .6931 / 360);                               // a feeling of the moment is half gone in six minutes
        irk *= Math.Exp(-dt * .6931 / (T(TIrkHalf) * 60));
        heat *= Math.Exp(-dt / 900); wins *= Math.Exp(-dt / 3600);
        double older = Math.Exp(-dt / 1200);
        for (int i = 0; i < novelty.Length; i++) novelty[i] *= older;
        fatigue = Tire(fatigue, hours, doing);
        // Alone, she comes to miss the user over a few hours; with the user there, the need settles by itself, lowest when they do something together.
        if (doing == Doing.Away || resting) { if (hereMin >= 2) aloneMin = 0; aloneMin += minutes; hereMin = 0; } else hereMin += minutes;
        company = companyTo[doing] + (company - companyTo[doing]) * Math.Exp(-minutes / companyOver[doing]);
        if (asleep) boredom = 20 + (boredom - 20) * Math.Exp(-minutes / 30);
        else if (doing == Doing.Playing) boredom *= Math.Exp(-dt / 300);
        else if (doing == Doing.Watching) boredom = 12 + (boredom - 12) * Math.Exp(-minutes / 15);
        else if (doing == Doing.Working) boredom = 50 + (boredom - 50) * Math.Exp(-minutes / 45);      // work beside her is something to look at, not something to do
        else if (doing != Doing.Away) boredom = 80 + (boredom - 80) * Math.Exp(-minutes / (T(TBore) * (doing == Doing.Reading ? 60 : 36)));      // nothing happening; with nobody there she is lonely, not bored
        // The mood returns to her temperament: lifted or lowered a little by yesterday, lifted by a film or a match together,
        // lowered by needs that go unmet for long.
        double home = Home(doing) - unmet;
        mood = home + (mood - home) * Math.Exp(-minutes / (personality == Moody ? 45 : 75));
        double turn = Math.Exp(-minutes * .6931 / Swing);                 // a moment has her, and lets her go, within minutes
        for (int i = 0; i < Swayed; i++) sway[i] = rest[i] + (sway[i] - rest[i]) * turn;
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
        // Two marks ten minutes apart: the arrow compares with the older, so it does not vanish each time a mark is taken.
        if (alive - trendAt >= 600) { trendAt = alive; for (int i = 0; i < trendOld.Length; i++) { trendOld[i] = trendMid[i]; trendMid[i] = Level(i); } }
    }

    /// <summary>Her tiredness after so many hours of this. Exact: two halves of a time give what the whole gives.</summary>
    double Tire(double from, double hours, int doing) {
        double rate = drain[doing], end = tiredTo[doing];
        if (rate <= 0) return Clamp(from + hours * (doing == Doing.Resting && personality == Sleepy ? rate * .8 : rate), 0, 100);
        rate *= T(TTire); end = Math.Min(100, end + 20 * (T(TTire) - 1));
        double knee = end - Slowing;
        if (from < knee) { double until = (knee - from) / rate; if (hours <= until) return from + hours * rate; hours -= until; from = knee; }
        return Clamp(end + (from - end) * Math.Exp(-hours * rate / Slowing * (from > end ? .35 : 1)), 0, 100);
    }

    // ------------------------------------------------------------------ a life of her own

    double Chance() {               // the next of her own chances, 0 to 1
        if (dice == 0) dice = (uint)random.Next(1, int.MaxValue);
        dice ^= dice << 13; dice ^= dice >> 17; dice ^= dice << 5;
        return dice / 4294967296.0;
    }
    double Chance(double low, double high) { return low + (high - low) * Chance(); }

    void ForgetLife() {
        Array.Clear(sway, 0, Swayed); Array.Clear(rest, 0, Swayed);
        moment = stirred = -1; holds = 0; untilNext = Undrawn; spell = false; strongAt = helloAt = goodUntil = badAt = roughAt = -1e9; roughBy = -1; leftBand = 0; look = true; pastime = 0; unmet = 0;
        for (int i = 0; i < cameAt.Length; i++) cameAt[i] = -1e9;
        for (int b = 0; b < leftAt.Length; b++) leftAt[b] = -1e9;
        for (int b = 0; b < lately.Length; b++) lately[b] = want[personality, b];
    }

    /// <summary>On every mark: how long she has felt what she feels, the end of a moment, and the beginning of the next.</summary>
    void Live(int doing, double minutes) {
        // A feeling held for long wears: its way in and its way out both move away, so no mild state lasts all afternoon.
        int feeling = Feeling;
        if (feeling != Band.Calm && feeling == wearBand) wear = Math.Min(1, wear + minutes / WearOver);
        else {
            wear *= Math.Exp(-minutes / WearOver);
            if (feeling != Band.Calm && wear < .2) { wearBand = feeling; wear = 0; }
        }
        bool there = doing != Doing.Away && doing != Doing.Resting && doing != Doing.Napping;
        if (there) for (int b = 0; b < lately.Length; b++) lately[b] += ((b == feeling ? 1 : 0) - lately[b]) * minutes / 120;
        bool free = OwnLife && there && doing != Doing.Playing;         // she can turn by herself
        if (doing == Doing.Resting || doing == Doing.Playing) spell = false;       // a few minutes away, or a nap, do not end what she feels
        if (Held && doing == Doing.Playing && (Moments[moment].Band == Band.Bored || Moments[moment].Band == Band.Lonely)) Release(1);       // beside the player she is neither
        // The moment holds her until the next one takes over, also when the user is just away for a few minutes: there is no gap between the two.
        if (Held && (doing == Doing.Resting || alive >= holds + (OwnLife && doing != Doing.Playing ? 600 : 0))) Release(1);
        if (stirred >= 0 && (alive >= stirredUntil || doing == Doing.Resting)) { stirred = -1; Release(1); }
        if (!OwnLife || !there) return;
        // Her own wave goes on under a moment: it must not leave her in high spirits with no strength, nor yawning wide awake.
        if (Held && Moments[moment].Band == Band.Excited) rest[Energy] = Math.Max(rest[Energy], 42 - Awake(Now));
        if (Held && Moments[moment].Band == Band.Tired) rest[Energy] = Math.Min(rest[Energy], 34 - Awake(Now));
        if (untilNext <= Undrawn) { untilNext = Chance(4, 9); spell = !Held; }        // the first of a sitting comes sooner
        untilNext = Math.Max(-600, untilNext - minutes);
        if (!free || stirred >= 0) return;
        // What happened has run its course, or her last feeling was cut short by it: the next one is due. Made angry, she calms down first.
        int day = Native();
        if (Hurt && (day == Band.Happy || day == Band.Excited)) day = Band.Calm;
        if (feeling == Band.Cross && irk >= CrossAt) return;
        if (!Held && !spell) untilNext = Math.Min(untilNext, 0);
        if (untilNext > 0 || alive - strongAt < AfterEvent * 60 || alive - helloAt < AfterHello * 60 || alive - bandSince < AtLeast) return;
        // Often it is the day itself that speaks: long work has tired her, or nothing has happened for hours. The more of it she had lately, the less often.
        bool grown = day != Band.Calm && day != feeling && !Leap(feeling, day) && !(day >= Band.Bored && alive < goodUntil) && Chance() < (.25 + .5 * nativeStrength) * Clamp((want[personality, day] + .1) / (lately[day] + .02), 0, 1) * (JustHad(day) ? .02 : 1);
        int next = grown ? -1 : Choose();
        if (!grown && next < 0) { if (feeling == Band.Calm) return; day = Band.Calm; grown = true; }       // no moment is left for now: simply calm
        untilNext = Chance(between[personality, 0], between[personality, 1]);
        if (!grown) { Take(next, untilNext); return; }
        Release(0); moment = -1; spell = true; look = true;
        Become(day);
    }

    double nativeStrength;
    /// <summary>The strongest feeling her day alone would give her, without what a moment adds to it; its strength is left in nativeStrength.</summary>
    int Native() {
        var kept = (double[])sway.Clone(); Array.Clear(sway, 0, Swayed);
        int found = Band.Calm; nativeStrength = 0;
        for (int b = Band.Cross; b > Band.Calm; b--) {
            if (!Enters(b) || (b == Band.Happy && found == Band.Excited)) continue;
            double strong = b == Band.Cross ? 1 : Strength(b);
            if (found == Band.Calm || strong > nativeStrength) { found = b; nativeStrength = strong; }
        }
        Array.Copy(kept, sway, Swayed);
        return found;
    }

    /// <summary>
    /// Two feelings nobody passes between without a calm one in the middle, unless something happens: merry and hurt, and high spirits
    /// and worn out. From fun to boredom or a yawn, and back, is a step like any other.
    /// </summary>
    internal static bool Leap(int from, int to) {
        bool merryFrom = from == Band.Happy || from == Band.Excited, merryTo = to == Band.Happy || to == Band.Excited;
        bool hurtFrom = from == Band.Lonely || from == Band.Sad || from == Band.Cross, hurtTo = to == Band.Lonely || to == Band.Sad || to == Band.Cross;
        return (merryFrom && hurtTo) || (hurtFrom && merryTo) || (from == Band.Excited && to == Band.Tired) || (from == Band.Tired && to == Band.Excited);
    }

    void Become(int b) {
        if (b == band) return;
        leftAt[band] = alive; leftBand = band; band = b; bandSince = alive; liftedAt = -1e9;
    }

    /// <summary>For the checks and the trial: this moment comes to her now, by its key.</summary>
    public void Come(string key) { int i = FindMoment(key); if (i >= 0) Take(i, Chance(between[personality, 0], between[personality, 1])); }

    /// <summary>A moment holds her at this time.</summary>
    bool Held { get { return moment >= 0 && holds > 0; } }
    /// <summary>The moment of her own that holds her now, as an index into Moments (-1: none).</summary>
    public int OwnMoment { get { return Held ? moment : -1; } }

    /// <summary>The moment lets her go; "keep": how much of what it did to her fades by itself (1: all) and is not gone at once.</summary>
    void Release(double keep) {
        holds = 0; lastHeld = alive; Array.Clear(rest, 0, Swayed);
        for (int i = 0; i < Swayed; i++) sway[i] *= keep;
    }

    /// <summary>
    /// The moment that comes to her next: by who she is, by the hour, and by what she has not felt for long. The feeling she is
    /// in does not count and the one she just left hardly, and the same moment does not come twice within an hour and a half. -1: none.
    /// </summary>
    int Choose() {
        int hour = Now.Hour, part = hour >= 5 && hour < 12 ? 0 : hour >= 12 && hour < 17 ? 1 : hour >= 17 && hour < 22 ? 2 : 3, feeling = Feeling;
        double energy = Level(Energy), sum = 0;
        var fits = new double[Moments.Length]; var perBand = new double[lately.Length];
        for (int i = 0; i < fits.Length; i++) {
            if (alive - cameAt[i] < AgainAfter * 60) continue;
            fits[i] = (Moments[i].Who[personality] - '0') * (Moments[i].When[part] - '0');
            perBand[Moments[i].Band] += fits[i];
        }
        double lowWanted = 0, lowLately = .02;
        for (int b = Band.Bored; b <= Band.Cross; b++) { lowWanted += want[personality, b]; lowLately += lately[b]; }
        // Each low feeling has its share, and so has their sum: what tired her, or made her cross, leaves less room for a sad song.
        double room = Clamp(Math.Pow(lowWanted / lowLately, 3), 0, 1.5);
        for (int i = 0; i < fits.Length; i++) {
            if (fits[i] <= 0) continue;
            int b = Moments[i].Band; double w = want[personality, b];
            w *= Math.Pow(w / (lately[b] + .02), 1.6);
            if (b >= Band.Bored) w *= room;
            if (Hurt && (b == Band.Happy || b == Band.Excited)) { fits[i] = 0; continue; }       // a scare, a loss or rough hands: nothing merry by itself for a while
            if ((b == feeling && !(Hurt && b == Band.Calm)) || Leap(feeling, b)) { fits[i] = 0; continue; }        // more of the same is no change at all
            if (JustHad(b)) w *= .02;
            if (b == leftBand) w *= b == Band.Calm ? .6 : .06;       // calm lies between most of the others
            if (b >= Band.Bored && alive < goodUntil) { fits[i] = 0; continue; }      // good news is not answered with a low feeling
            if (b >= Band.Bored && feeling >= Band.Bored && leftBand >= Band.Bored) w *= .15;        // two low ones after each other are enough
            // High spirits do not come out of a low mood, nor a low mood out of high spirits, as easily as out of a calm one.
            if ((b == Band.Excited && feeling >= Band.Bored) || (feeling == Band.Excited && b >= Band.Bored)) w *= .2;
            // A moment that could not take her there is hardly worth having: no high spirits when worn out, no yawns when wide awake.
            if (b == Band.Excited && energy + Moments[i].Lift < 47) w = 0;
            if (b == Band.Tired && energy > 60) w = 0;             // from there nothing takes her to her yawns
            sum += fits[i] = fits[i] / perBand[b] * w;
        }
        double at = Chance() * sum;
        for (int i = 0; i < fits.Length; i++) if (fits[i] > 0 && (at -= fits[i]) <= 0) return i;
        return -1;
    }

    /// <summary>
    /// A moment comes to her. It is meant to take her well into its feeling, wherever she stood: most of the way at once, the
    /// rest within minutes. The other feelings step back meanwhile, or the strongest of them would hide it.
    /// </summary>
    void Take(int next, double minutes) {
        Moment m = Moments[next];
        double far = m.Force * Chance(.7, 1.3), at = mood + .3 * joy, e = Level(Energy) - sway[Energy];
        double low = Math.Min(50, 50 + .3 * (T(TBase) - 55));     // where a low mood that is not sadness puts the bar
        Array.Clear(rest, 0, Swayed);
        // Worn out late at night she still has her moments: for as long as one lasts, the tiredness steps back like the other feelings do.
        rest[Energy] = Math.Max(m.Lift, Math.Min(20, 32 - e));
        switch (m.Band) {
            case Band.Happy: rest[Joy] = HappyAt + 7 * far - at; break;
            case Band.Excited: rest[Joy] = ExcitedAt + 6 * far - at; break;
            case Band.Bored: rest[Boredom] = 60 + 14 * far - boredom; rest[Joy] = low - 5 * far - at; break;
            case Band.Lonely: company += .5 * Math.Max(0, 65 + 12 * far - company); rest[Company] = Math.Max(0, 65 + 12 * far - company);      // half of it is real: it does not vanish with the moment
                 rest[Joy] = low - 7 * far - at; break;
            case Band.Sad: rest[Joy] = SadAt - 8 * far - at; break;
            case Band.Tired: rest[Energy] = Clamp(27 - 5 * far - e, -34, -8); rest[Joy] = low - 4 * far - at; break;
            case Band.Cross: rest[Irk] = CrossAt + 16 * far - irk; rest[Joy] = low - 10 * far - at; break;
            default: rest[Joy] = T(TBase) + (m.Force > 0 ? 6 : 0) - at; break;
        }
        rest[Joy] = Clamp(rest[Joy], -34, 34);
        if (m.Band != Band.Bored) rest[Boredom] = Math.Min(0, 45 - boredom);
        stirred = -1;
        moment = next; momentSince = alive; cameAt[next] = alive; holds = alive + 60 * minutes; untilNext = minutes; spell = false;
        for (int i = 0; i < Swayed; i++) sway[i] += .75 * (rest[i] - sway[i]);
        look = true;
        int field = m.Band == Band.Tired ? 6 : m.Band == Band.Cross ? Irk : m.Band == Band.Lonely ? Company : m.Band == Band.Bored ? Boredom : Joy;
        Note(-1, next, field, m.Band == Band.Tired ? rest[Energy] : rest[field], rest[Joy]);
    }

    /// <summary>
    /// Something real happened. It is stronger than a moment: a good thing ends a low one and a bad thing a merry one. What has
    /// become routine, or was small to begin with, only loosens its hold.
    /// </summary>
    void Turn(int ev, double felt, double harm) {
        // Handled roughly, she does not go on as if nothing had happened: whatever she was feeling by herself is over.
        // One knock against the wall or one rush is soon over; the second one is not.
        if ((harm >= 5 && (ev == Ev.TooMany || ev == Ev.Shaken || ev == Ev.Hurled)) || ((ev == Ev.Bumped || ev == Ev.Rushed) && novelty[Ev.Bumped] + novelty[Ev.Rushed] >= 1.5)) {
            roughAt = badAt = strongAt = alive; roughBy = ev;
            if (brought >= 0 && Merry(brought)) brought = -1;           // a merry story that was about to come is not told now
            if (stirred == Band.Happy || stirred == Band.Excited) { stirred = -1; Release(0); }         // nor does the gladness of a moment ago hide it
            else if (stirred == Band.Cross || stirred == Band.Sad) stirredBy = ev;            // sad or cross over something else, now it is this
            if (band != Band.Cross) { spell = false; if (Held) Release(.3); return; }
        }
        if (!Held) return;
        int b = Moments[moment].Band;
        bool low = b == Band.Bored || b == Band.Lonely || b == Band.Sad || b == Band.Cross, merry = b == Band.Happy || b == Band.Excited;
        double by = low ? felt / 5 : merry ? Math.Max(-felt / 5, harm / 10) : 0;
        if (ev == Ev.TaskDone && (b == Band.Bored || b == Band.Lonely)) by *= .5;      // news, but nobody to sit with and nothing to play
        if (low && (ev == Ev.Stroke || ev == Ev.Back)) by = 1;          // always: this is what the user can do for her
        if (turns[ev] < 0 && harm < 5) by = Math.Min(by, .9);       // news loosens what she feels; only what turns her feeling ends it
        if (by <= .3) return;
        if (by >= 1) { Release(.3); return; }
        for (int i = 0; i < Swayed; i++) { rest[i] *= 1 - .4 * by; sway[i] *= 1 - .4 * by; }
    }

    /// <summary>
    /// What happens to her turns her feeling, and at once: whatever she felt, a stroke, a game, a song or a finished task makes
    /// her glad for some minutes, and a failure or a lost match sad or cross. "was": how she felt before it; "damp": how much it
    /// still counts (the same thing again and again within minutes ends up moving her levels only, so gladness cannot be farmed).
    /// Cross, or sad over something of a minute ago, she is comforted first and glad only the next time. Handled roughly, a game
    /// or a tap only comforts her too, but a stroke has made up for it (Feel) and may make her glad at once.
    /// </summary>
    void Stir(int ev, int was, double damp, double harm) {
        int to = turns[ev];
        if (harm >= 5) badAt = alive;
        if (harm >= 5 && stirred == Band.Sad && irk >= CrossAt) { stirred = -1; Release(0); if (to >= 0) return; }       // one thing too many: the sadness turns to anger
        if (to < 0) { if (harm >= 5 && stirred >= 0 && stirred <= Band.Excited) { stirred = -1; Release(0); } return; }       // handled roughly: no gladness hides that
        bool good = to == Band.Happy, played = ev == Ev.Tap || ev == Ev.DoubleTap || ev == Ev.TapPlay || ev == Ev.Tossed;
        double full = Clamp((damp - .3) / .4, 0, 1);
        if (!good) { badAt = alive; if (Fed) to = Band.Cross; }
        if (played && Level(Irk) >= 30) return;         // nor is all forgotten after one tap while she is still sore
        if (good ? was == Band.Happy || was == Band.Excited : was == to || was == Band.Cross) {      // she feels so already: it goes on a little
            if (stirred >= 0 && full >= .25) stirredUntil = Math.Max(stirredUntil, alive + 60 * full * 2);
            return;
        }
        if (good && was == Band.Cross) { if (played) return; to = Band.Calm; }     // cross, she wants no games; what soothes her makes her calm
        else if (good && (was == Band.Sad || Sore) && (played || ev == Ev.Stroke) && alive - badAt < 90) to = Band.Calm;
        if (full < .25) return;
        holds = 0; spell = false; Array.Clear(rest, 0, Swayed); Array.Clear(sway, 0, Swayed);
        double at = mood + joy, low = Math.Min(50, 50 + .3 * (T(TBase) - 55));
        switch (to) {
            case Band.Happy: rest[Joy] = Math.Max(0, HappyAt + 3 + 3 * full + lifts[personality] + (lifts[personality] > 0 ? 6 : 4) * longed - at); break;
            case Band.Calm: if (ev == Ev.Stroke && was == Band.Cross) irk = Math.Min(irk, CrossAt - 12);        // made up is made up: she is not cross again over it when the calm of the stroke ends
                rest[Joy] = T(TBase) + 3 - at; rest[Irk] = Math.Min(0, CrossAt - 16 - irk); break;
            case Band.Sad: rest[Joy] = Math.Min(0, SadAt - 5 * full - at); break;
            case Band.Cross: rest[Joy] = low - 6 - at; rest[Irk] = Math.Max(0, CrossAt + 8 - irk); break;
        }
        rest[Joy] = Clamp(rest[Joy], -45, 45);
        Array.Copy(rest, sway, Swayed);
        stirredLow = was >= Band.Bored; stirred = to; stirredBy = ev; stirredUntil = alive + 60 * full * (1 + .5 * longed) * Math.Max(2, (good ? glows : hurts)[personality] * Chance(stays[ev, 0], stays[ev, 1])); strongAt = alive;
    }

    double Home(int doing) { return T(TBase) + echo + (doing == Doing.Watching ? 3 : doing == Doing.Playing ? 1 : 0); }

    // ------------------------------------------------------------------ what happens to her

    /// <summary>The share of her longing that a return takes away: next to nothing after some minutes, half of it after hours.</summary>
    static double Eased(double minutes) { return .08 + .42 * (1 - Math.Exp(-Math.Max(0, minutes - 5) / 90)); }

    /// <summary>So close they become by the days alone. What is above it comes from what the user does with her.</summary>
    public const int ByItself = 60;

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
        int was = Feeling;
        double j = effect[ev, 0], m = effect[ev, 1], i = effect[ev, 2], c = effect[ev, 3], b = effect[ev, 4], g = effect[ev, 5], f = tiring[ev];
        // The same thing again within minutes moves her less: the third time on, each counts for less.
        double damp = 1 / (1 + .35 * Math.Max(0, novelty[ev] - 1));
        bool touch = ev == Ev.Tap || ev == Ev.DoubleTap || ev == Ev.TapPlay || ev == Ev.Stroke;
        if (touch) damp = 1 / (1 + .35 * Math.Max(0, novelty[Ev.Tap] + novelty[Ev.DoubleTap] + novelty[Ev.TapPlay] + novelty[Ev.Stroke] - 1));     // one touch after another, of whatever kind
        if (ev == Ev.Stroke || ev == Ev.Died) damp *= damp;               // stroking on and on within minutes counts for less and less; and to deaths in a match she gets used
        novelty[ev]++;
        // What the panel shows of her need is partly the moment that holds her (sway). A touch takes its share of all of it, and the rest fades slowly.
        double pull = touch || ev == Ev.Back ? Math.Max(0, sway[Company]) : 0;
        longed = touch || ev == Ev.Back ? Clamp((Level(Company) - 45) / 35, 0, 1) : 0;
        if (eased[ev] > 0) c = -company * eased[ev] * damp;
        // Longing, she is far gladder of a touch than when she had one a while ago.
        if (ev == Ev.Stroke || ev == Ev.DoubleTap || ev == Ev.Tap) j *= Clamp(.8 + (Level(Company) - 40) / 50, .7, 1.6);
        if (OwnLife && brings[ev] >= 0 && damp >= .5) { brought = brings[ev]; broughtAt = alive; BroughtCount++; }
        look = true; if (ev != Ev.Small && ev != Ev.TaskStart) { quietMin = 0; liftedAt = alive; liftedBy = effect[ev, 0] + effect[ev, 1]; }
        switch (ev) {
            case Ev.TaskStart: stage = 0; break;
            case Ev.TaskDone: NextDoneWord(wins >= .7, !failedLately && heat < .4); stage = 0; j /= 1 + .3 * wins; wins++; failedLately = false; break;         // the tenth success of the hour is less of a thrill than the first
            case Ev.TaskFail: stage = 0; i = i * T(TBlame) * Math.Pow(1.3, Math.Min(6, heat)) / Math.Max(.01, T(TIrkGain)); heat++; failedLately = true; failedAt = Clock(); break;
            case Ev.Tap: if (Level(Irk) >= 30) { j = 0; g = 0; c = 0; } break;     // a poke while she is cross is no comfort
            case Ev.Stroke: irk *= 1 - .4 * damp; roughAt = -1e9; roughBy = -1; break;       // soothing: it makes up for what was rough
            case Ev.Woken: if (Level(Energy) >= 30) i = 0; break;
            case Ev.Back: j = 4 * Level(Company) / 50; c = -company * Eased(aloneMin); aloneMin = 0; helloAt = alive; break;      // the more she missed the user, the happier the return; the longer she was alone, the more of the longing it takes away
            case Ev.Won: irk *= .7; break;
            case Ev.NewDay: case Ev.Special: g = Math.Min(g, Math.Max(0, ByItself - bond)); break;
        }
        if (ev == Ev.Tap || ev == Ev.DoubleTap || ev == Ev.TapPlay || ev == Ev.Stroke || ev == Ev.Back) touchMin = 0;
        j *= j > 0 ? T(TJoyGain) * damp : T(THurt);
        b *= damp;
        // The slow mood has a ceiling and a floor: the higher it is, the less a good thing adds, so a run of finished tasks cannot lift it for hours.
        double basis = T(TBase);
        if (m > 0) m *= damp * Clamp((100 - mood) / (100 - basis), 0, 1.5);
        else if (m < 0) m *= T(THurt) * Clamp(mood / basis, 0, 1.5);
        if (i > 0) i *= T(TIrkGain) * (ev == Ev.TaskFail || ev == Ev.Lost || ev == Ev.Died || ev == Ev.Aced || ev == Ev.Battery ? damp : 1);      // what is nobody's doing irritates less when it keeps happening; what the user does to her does not
        if (f > 0) f *= T(TTire); else f *= damp;
        // What today leaves for tomorrow: a little, and neither many finished tasks nor many pats count without end.
        double left = lasting[ev];
        if (ev == Ev.TaskDone) { left = Math.Min(left, 6 - ledgerDone); ledgerDone += Math.Max(0, left); }
        else if (ev == Ev.Tap || ev == Ev.DoubleTap || ev == Ev.TapPlay || ev == Ev.Stroke) { left = Math.Min(left, 3 - ledgerTouch); ledgerTouch += Math.Max(0, left); }
        ledger = Clamp(ledger + Math.Max(left, lasting[ev] < 0 ? lasting[ev] : 0), -50, 50);
        double before = bond;
        double remains = company > 0 ? 1 + c / company : 1;
        joy = Clamp(joy + j, -50, 50);
        mood = Clamp(mood + m, 0, 100);
        fatigue = Clamp(fatigue + f, 0, 100);
        irk = Clamp(irk + i, 0, 100);
        company = Clamp(company + c, 0, 100);
        boredom = Clamp(boredom + b, 0, 100);
        Grow(g);
        if (Math.Abs(j) >= 5 || i >= 5) strongAt = alive;
        if (j > 0 && effect[ev, 0] >= 3 && (!touch || damp >= .4)) goodUntil = Math.Max(goodUntil, alive + 60 * (damp >= .4 || ev != Ev.TaskDone ? Chance(AfterGood, AfterGoodMost) : Chance(1.5, 2.5)));
        Turn(ev, j, i);
        Stir(ev, was, damp, i);
        if (pull > 0) sway[Company] = pull * remains;
        // Why she feels as she does: the strongest of the effects, remembered for the panel.
        double[] moved = { j, m, i, c, b, bond - before, -f };
        int field = 0;
        for (int k = 1; k < moved.Length; k++) if (Math.Abs(moved[k]) * (k == 5 ? 8 : 1) > Math.Abs(moved[field]) * (field == 5 ? 8 : 1)) field = k;
        if (Math.Abs(moved[field]) < .05) return;
        Note(ev, -1, field, moved[field], j + m);
    }

    void Note(int ev, int own, int field, double delta, double cheer) {
        DateTime at = Now;
        if (own < 0 && causeCount > 0 && causes[0].Ev == ev && causes[0].Field == field && (at - causes[0].At).TotalMinutes < 3) {
            causes[0].Count++; causes[0].Delta += delta; causes[0].Cheer += cheer; causes[0].At = at;
            return;
        }
        Array.Copy(causes, 0, causes, 1, causes.Length - 1);
        causes[0] = new Cause { At = at, Ev = ev, Own = own, Field = field, Count = 1, Delta = delta, Cheer = cheer };
        if (causeCount < causes.Length) causeCount++;
    }

    public int CauseCount { get { return causeCount; } }
    /// <summary>What the i-th latest thing that moved her was (-1: nothing, or a moment of her own).</summary>
    public int CauseEv(int i) { return i >= 0 && i < causeCount ? causes[i].Ev : -1; }
    public Cause CauseAt(int i) { return causes[i]; }
    /// <summary>"task finished · joy +10 · 3 min ago", in the panel's language.</summary>
    public string CauseText(int i) {
        Cause c = causes[i];
        int minutes = (int)Math.Max(0, (Clock() - c.At).TotalMinutes);
        string size = (c.Delta > 0 ? "+" : "\u2212") + Math.Abs(c.Delta).ToString(Math.Abs(c.Delta) < 1 ? "0.#" : "0", CultureInfo.InvariantCulture);
        string when = minutes < 1 ? Tongue.T("الآن") : Tongue.English ? (minutes < 60 ? minutes + " min ago" : minutes / 60 + " h ago") : minutes < 60 ? "منذ " + minutes + " د" : "منذ " + minutes / 60 + " س";
        return Tongue.Cap(c.Ev < 0 ? Moments[c.Own].Name : Ev.Names[c.Ev]) + (c.Count > 1 ? " ×" + c.Count : "") + " · " + Tongue.T(effectNames[c.Field]) + " " + size + " · " + when;
    }

    // ------------------------------------------------------------------ how it shows

    // A cheerful temperament needs more to be called happy and a gloomy one less: otherwise one is "happy" all day and the other never.
    double Shift { get { return .75 * (T(TBase) - 55); } }
    double HappyAt { get { return 64 + Shift; } }
    double ExcitedAt { get { return 74 + Shift; } }
    double SadAt { get { return 37 + .8 * Shift; } }
    /// <summary>The irritation from which she is cross: one threshold for the word, for her answers and for what she does.</summary>
    public double CrossAt { get { return T(TCrossAt); } }

    /// <summary>Somebody she hardly knows is not missed. A lonely moment of her own is another matter: it needs nobody in particular.</summary>
    bool Close { get { return bond >= 15 || (Held && Moments[moment].Band == Band.Lonely); } }

    bool Enters(int b) {
        double w = b == wearBand ? (b == Band.Tired ? 22 : 12) * wear : 0;
        switch (b) {
            case Band.Cross: return Level(Irk) >= CrossAt + w;
            case Band.Tired: return Level(Energy) <= 30 - w;
            case Band.Sad: return Level(Joy) <= SadAt - w;
            case Band.Lonely: return Level(Company) >= 65 + w && Close && lastDoing != Doing.Playing;       // beside the player she is not alone
            case Band.Bored: return Level(Boredom) >= 60 + w;
            case Band.Excited: return Level(Joy) >= ExcitedAt + w && Level(Energy) >= 45;
            case Band.Happy: return Level(Joy) >= HappyAt + w;
        }
        return false;
    }
    bool Stays(int b) {         // a little past the way in, so the word does not flicker
        double w = b == wearBand ? (b == Band.Tired ? 22 : 12) * wear : 0;
        switch (b) {
            case Band.Cross: return Level(Irk) >= CrossAt - 10 + w;
            case Band.Tired: return Level(Energy) <= 38 - w;
            case Band.Sad: return Level(Joy) <= SadAt + 7 - w;
            case Band.Lonely: return Level(Company) >= 55 + w && Close && lastDoing != Doing.Playing;
            case Band.Bored: return Level(Boredom) >= 50 + w;
            case Band.Excited: return Level(Joy) >= ExcitedAt - 8 + w && Level(Energy) >= 37;
            case Band.Happy: return Level(Joy) >= HappyAt - 7 + w;
        }
        return false;
    }
    /// <summary>How strong a feeling is: how far past the way out of it she stands, 0 to 1.</summary>
    double Strength(int b) {
        double v = 0;
        switch (b) {
            case Band.Cross: v = (Level(Irk) - CrossAt + 10) / 35; break;
            case Band.Tired: v = (38 - Level(Energy)) / 36; break;
            case Band.Sad: v = (SadAt + 7 - Level(Joy)) / 25; break;
            case Band.Lonely: v = (Level(Company) - 62) / 32; break;      // with nothing going on she is bored first, and longs after that
            case Band.Bored: v = (Level(Boredom) - 50) / 35; break;
            case Band.Excited: case Band.Happy: v = (Level(Joy) - HappyAt + 7) / 26; break;     // one feeling in two sizes: which of the two is a matter of the way in
        }
        return Clamp(v, 0, 1);
    }

    /// <summary>
    /// How she feels right now, as one of the bands. A stronger feeling takes over at once; a feeling that merely
    /// fades is kept for two minutes of her time (AtLeast), unless something happened: the word must not flicker.
    /// </summary>
    public int Feeling { get { if (look) Look(); return band; } }

    /// <summary>
    /// Finds the strongest feeling and, when it is calm, its shade. Two feelings about as strong are settled by their order;
    /// well past its threshold, being cross comes before everything.
    /// </summary>
    void Look() {
        look = false;
        int found = Band.Calm; double top = 0;
        for (int b = Band.Cross; b > Band.Calm; b--) {
            if (Sore && b != Band.Sad && b != Band.Cross) continue;
            if (!Enters(b) && !(band == b && Stays(b))) continue;
            double s = Strength(b);
            if (band == b) s += .08;
            if (b == Band.Cross && Level(Irk) >= CrossAt + 3) s = 2;
            if (b == Band.Happy && found == Band.Excited) continue;
            if (found == Band.Calm || s > top + .08) { found = b; top = s; }
        }
        bool moved = alive - liftedAt < 60, wasLow = band >= Band.Bored, wasMerry = band == Band.Happy || band == Band.Excited;
        if (stirred >= 0) {     // what something real has turned her to comes before all that; of gladness there are two sizes here too
            found = stirred;
            if (stirred == Band.Happy && Level(Energy) >= 45 && Level(Joy) >= ExcitedAt - (band == Band.Excited ? 8 : 0) && (band == Band.Excited || alive - strongAt < 45) && (!(wasLow || stirredLow) || stirredBy == Ev.Won || stirredBy == Ev.Special)) found = Band.Excited;      // which size it is shows at once, not minutes later
        }
        // A moment of her own is what she feels, for as long as it holds her; only being made angry is stronger.
        else if (OwnLife && Held && !(found == Band.Cross && irk >= CrossAt)) found = Moments[moment].Band;
        else if (found == Band.Excited && wasLow) found = moved ? Band.Happy : Band.Calm;        // nobody goes from sad to high spirits in one step
        else if (moved && liftedBy > 0 && wasMerry && found >= Band.Bored && found != Band.Cross) found = band;         // good news does not turn her glad face into a yawn: she stays glad for as long as it is news
        else if (!moved && ((wasLow && found == Band.Happy) || (wasMerry && found >= Band.Bored))) found = Band.Calm;      // left to herself she comes by way of calm
        bool held = !moved && alive - bandSince < (found == leftBand ? NotBack : AtLeast);
        if (OwnLife && stirred < 0) {       // a feeling of her own keeps its time, and one that has run out stays until the next one comes (Live)
            bool free = lastDoing != Doing.Away && lastDoing != Doing.Resting && lastDoing != Doing.Napping && lastDoing != Doing.Playing;
            if (Held) held = false;
            else if (!(found == Band.Cross && irk >= CrossAt) && (spell || (free && !moved))) held = true;
        }
        if (found != band && !held) { if (OwnLife && Held && found != Moments[moment].Band) Release(0); spell = false; Become(found); }
        if (band != Band.Calm) { shade = Shade.Plain; return; }
        int kind = Shade.Plain; double most = -1;
        for (int k = Shade.Drowsy; k <= Shade.Content; k++) {
            if (Sore) { kind = Shade.Low; break; }          // hurt just now, she is not simply calm
            if (!ShadeIs(k, 0) && !(shade == k && ShadeIs(k, 3))) continue;
            double s = ShadeStrength(k) + (shade == k ? .15 : 0);
            if (s > most) { kind = k; most = s; }
        }
        shade = kind;
    }

    bool ShadeIs(int k, double slack) {
        double v = Level(Joy), basis = T(TBase);
        switch (k) {
            case Shade.Drowsy: return Level(Energy) <= 45 + slack;
            case Shade.Missing: return lastDoing != Doing.Playing && Level(Company) >= 59 - slack;      // on the way to longing: an hour with the user there but never touching her
            case Shade.Restless: return Level(Boredom) >= 44 - slack;
            case Shade.Low: return v <= basis - 6 + slack;
            case Shade.Content: return v >= basis + 4 - slack;
        }
        return false;
    }
    double ShadeStrength(int k) {
        double v = Level(Joy) - T(TBase);
        switch (k) {
            case Shade.Drowsy: return (48 - Level(Energy)) / 18;
            case Shade.Missing: return (Level(Company) - 56) / 16;
            case Shade.Restless: return (Level(Boredom) - 41) / 19;
            case Shade.Low: return (-3 - v) / 12;
            default: return (v - 1) / 8;
        }
    }

    /// <summary>The shade of calm she is in (Shade.Plain when she is not calm).</summary>
    public int Mild { get { if (look) Look(); return shade; } }

    /// <summary>Time hangs heavy on her: bored, or calm and looking for something to do.</summary>
    public static bool Dull(int feeling, int mild) { return feeling == Band.Bored || (feeling == Band.Calm && mild == Shade.Restless); }

    /// <summary>The colour her words take from her feeling: "up", "low", "lonely", "sleepy", "cross", or none.</summary>
    public string Tone { get { int f = Feeling; return f != Band.Calm ? Band.Tone[f] : Shade.Tone[Mild]; } }

    // ------------------------------------------------------------------ why, for the panel

    /// <summary>What she is glad about: what turned her to it, while that lasts; otherwise the last good thing.</summary>
    int GladOver { get { int newer; return stirred == Band.Happy ? stirredBy : (newer = NewerGlad) >= 0 ? newer : LastCause(true); } }
    /// <summary>Something real that made her glad since her last moment of her own began, for as long as that moment could still be the reason (-1: nothing).</summary>
    int NewerGlad {
        get {
            if (moment < 0 || (!Held && alive - Math.Max(momentSince, lastHeld) > 900)) return -1;
            for (int k = 0; k < causeCount; k++)
                if (causes[k].Ev >= 0 && turns[causes[k].Ev] == Band.Happy && causes[k].Cheer >= .5 && (Clock() - causes[k].At).TotalSeconds < alive - momentSince) return causes[k].Ev;
            return -1;
        }
    }
    /// <summary>The latest event that moved her this way: of the last three quarters of an hour, or failing that of the last hours (-1: none).</summary>
    int LastCause(bool good) { int e = LastCause(good, 45); return e >= 0 ? e : LastCause(good, 240); }
    int LastCause(bool good, double within) {
        DateTime now = Clock();
        for (int k = 0; k < causeCount; k++)
            if (causes[k].Ev >= 0 && (good ? causes[k].Cheer >= .5 : causes[k].Cheer <= -.5) && (now - causes[k].At).TotalMinutes <= within) return causes[k].Ev;
        return -1;
    }

    /// <summary>What made her sad: what turned her so, or having been handled roughly minutes ago, or else the last bad thing.</summary>
    int Saddened { get { return stirred == Band.Sad ? stirredBy : Sore && roughBy >= 0 ? roughBy : LastCause(false); } }

    /// <summary>What irritated her last (-1: nothing that is remembered). Handled roughly minutes ago, it is that, whatever has happened since.</summary>
    int Angered {
        get {
            if (stirred == Band.Cross) return stirredBy;
            if (Sore && roughBy >= 0) return roughBy;
            DateTime now = Clock();
            for (int k = 0; k < causeCount; k++) if (causes[k].Ev >= 0 && (now - causes[k].At).TotalMinutes <= 45 && (causes[k].Ev == roughBy || (causes[k].Field == Irk && causes[k].Delta > 0))) return causes[k].Ev;
            return -1;
        }
    }

    /// <summary>The moment of her own that explains how she feels now, also for a while after it let her go; -1: something else does.</summary>
    int Explains {
        get {
            if (moment < 0 || stirred >= 0 || (!Held && alive - Math.Max(momentSince, lastHeld) > 900)) return -1;
            int b = Moments[moment].Band, f = Feeling;
            // Something newer and real that makes her glad is the better reason, and so is having been handled roughly since.
            if ((f == Band.Happy || f == Band.Excited) && NewerGlad >= 0) return -1;
            if (f >= Band.Bored && roughAt >= momentSince) return -1;
            if (Held && b == Band.Calm && Moments[moment].Force > 0 && f == Band.Happy && LastCause(true, 45) < 0) return moment;       // a contented one lifted her a little further than it was meant to
            if (f == Band.Sad && b >= Band.Bored && LastCause(false, 45) < 0) return moment;       // and a dull or a tiring one can take her further down
            if (f != Band.Calm) return b == f || ((f == Band.Happy || f == Band.Excited) && (b == Band.Happy || b == Band.Excited)) ? moment : -1;
            if (!Held) return -1;
            switch (shade) {
                case Shade.Plain: return b == Band.Calm ? moment : -1;
                case Shade.Drowsy: return b == Band.Tired ? moment : -1;
                case Shade.Missing: return b == Band.Lonely || b == Band.Calm ? moment : -1;      // what she is at, rather than the same longing hour after hour; the word and the advice still say it
                case Shade.Restless: return b == Band.Bored ? moment : -1;
                case Shade.Low: return b != Band.Calm && b != Band.Happy && b != Band.Excited ? moment : -1;
                default: return b == Band.Calm || b == Band.Happy || b == Band.Excited ? moment : -1;
            }
        }
    }

    /// <summary>
    /// Which explanation the panel gives, as a short key: "tired.load", "cross.fail", "calm.drowsy" ... It ends in ".own" when a
    /// moment of her own is the reason: "sad.own", "calm.low.own".
    /// </summary>
    public string WhyKey {
        get {
            int f = Feeling;
            if (Explains >= 0) return (f == Band.Calm ? "calm." + Shade.English[shade] : f == Band.Happy || f == Band.Excited ? "up" : Band.English[f]) + ".own";
            switch (f) {
                case Band.Tired: return loadMin >= 45 ? "tired.load" : Wave(Clock()) <= -10 ? "tired.wave" : fatigue >= 45 ? "tired.day" : "tired.night";
                case Band.Cross: { int e = Angered; return e == Ev.TaskFail ? "cross.fail" : e == Ev.TooMany ? "cross.taps" : e == Ev.Shaken ? "cross.shaken" : e >= 0 ? "cross.event" : "cross"; }
                case Band.Sad: { int e = Saddened; return e == Ev.Lost ? "sad.lost" : e == Ev.TaskFail ? "sad.fail" : e >= 0 ? "sad.event" : "sad"; }
                case Band.Lonely: return "lonely";
                case Band.Bored: return quietMin >= 10 ? "bored" : "bored.small";
                case Band.Excited: case Band.Happy: { int e = GladOver; return e == Ev.TaskDone ? "up.done" : e == Ev.Won ? "up.won" : e == Ev.Stroke || e == Ev.Tap || e == Ev.DoubleTap || e == Ev.TapPlay ? "up.touch" : e == Ev.Back ? "up.back" : e == Ev.Video || e == Ev.Music ? "up.together" : e >= 0 ? "up.event" : lastDoing == Doing.Watching || lastDoing == Doing.Playing ? "up.together" : "up"; }
            }
            return "calm." + Shade.English[shade];
        }
    }

    // One success after another: the feeling is the same, the words take turns. They move on with the event, never while the panel is open.
    static readonly string[] doneWords = { "تفرح بما أنجزته", "انتهت مهمة أخرى", "المهام تنجح", "سعيدة بهذا التقدم", "خطوة أخرى إلى الأمام", "العمل يسير بسلاسة" };
    const string doneNeeds = "012012";      // for each: 0 it is true of any task, 1 only when it was not the first, 2 only when none failed lately either
    int doneWord = -1;
    void NextDoneWord(bool another, bool smooth) { do doneWord = (doneWord + 1) % doneWords.Length; while (doneNeeds[doneWord] > (another ? smooth ? '2' : '1' : '0')); }

    /// <summary>What happened, as a reason: the same words whether it made her sad, cross or only low.</summary>
    static string Told(int ev) { return ev == Ev.TooMany ? Tongue.T("نقرات كثيرة متتالية") : ev == Ev.Shaken ? Tongue.T("هززتها وهي محمولة") : Tongue.Cap(Ev.Names[ev]); }

    /// <summary>Why she feels as she does, in a line of the panel's language.</summary>
    public string Why() {
        string key = WhyKey;
        if (key.EndsWith(".own", StringComparison.Ordinal)) return Tongue.Cap(Moments[moment].Name);
        switch (key) {
            case "tired.load": return Tongue.Minutes(loadMin) + (Tongue.English ? " of work and play without a break" : " من العمل واللعب بلا استراحة");
            case "tired.day": return Tongue.T("يوم طويل: تعب تراكم ولم يُعوَّض");
            case "tired.night": return Tongue.T("الوقت متأخر والنعاس يغلبها");
            case "tired.wave": return Tongue.T("هبوط عابر في طاقتها، وتعود بعده");
            case "cross.fail": return heat > 1 ? Tongue.T("مهام فشلت في وقت قصير") : Tongue.T("فشلت المهمة");
            case "cross.taps": return Told(Ev.TooMany);
            case "cross.shaken": return Told(Ev.Shaken);
            case "cross": return Tongue.T("شيء أزعجها");
            case "sad.lost": return Tongue.T("خسرنا المباراة");
            case "sad.fail": return Tongue.T("فشلت المهمة");
            case "sad": return Tongue.T("يوم ثقيل عليها");
            case "lonely": case "calm.missing": if (touchMin < 15) return Tongue.T("ما زال فيها شيء من الحنين"); return (Tongue.English ? "Longing for a pat; the last was " : "تشتاق إلى تربيتة، آخرها قبل ") + Tongue.Minutes(touchMin) + (Tongue.English ? " ago" : "");
            case "bored": return (Tongue.English ? "Nothing has happened for " : "لا شيء يحدث منذ ") + Tongue.Minutes(Math.Max(quietMin, 1));
            case "bored.small": return Tongue.T("أشياء صغيرة تحدث ولا تسلّيها");
            case "up.done": return Tongue.T(doneWords[Math.Max(0, doneWord)]);
            case "up.won": return Tongue.T("فزنا بالمباراة!");
            case "up.touch": return Tongue.T("دلّلتها");
            case "up.back": return Tongue.T("رجعت إليها");
            case "up.together": return Tongue.T("تستمتع معك");
            case "up.event": return Tongue.Cap(Ev.Names[GladOver]);
            case "sad.event": return Told(Saddened);
            case "cross.event": return Tongue.Cap(Ev.Names[Angered]);
            case "up": return Tongue.Cap("يوم جميل");
            case "calm.drowsy": return (Tongue.English ? "Her energy is getting low (" : "طاقتها تنخفض (") + Get(Energy) + "%)";
            case "calm.restless": return Tongue.T("الهدوء طال قليلاً");
            case "calm.low":
                if (Sore && Angered >= 0) return Told(Angered);
                return Tongue.T("شيء عكّر خاطرها قبل قليل");
            case "calm.content": return Tongue.T("كل شيء على ما يرام");
        }
        return Tongue.T("يوم هادئ");
    }

    /// <summary>What the user can do about it.</summary>
    public string Help() {
        string key = WhyKey;
        if (key.EndsWith(".own", StringComparison.Ordinal)) key = key.Substring(0, key.Length - 4);
        int dot = key.IndexOf('.');
        switch (key.StartsWith("calm", StringComparison.Ordinal) ? key : dot < 0 ? key : key.Substring(0, dot)) {
            case "tired": return Tongue.T("خذ استراحة حقيقية، أو دعها تنام");
            case "cross": return Tongue.T("امسح على رأسها بهدوء، وتهدأ وحدها");
            case "sad": return Tongue.T(TooMuch(3) || Level(Irk) >= 30 ? "مسحة على رأسها تفيد" : "مسحة على رأسها، أو 3 نقرات لتلعب");        // sore, she does not want to be tapped; and three taps would annoy one with little patience
            case "lonely": return Tongue.T(Level(Irk) >= 30 ? "مسحة على رأسها تفيد" : "ربّت على رأسها أو امسح عليه");
            case "bored": return Tongue.T(TooMuch(3) ? "نقرتان، احملها قليلاً، أو موسيقى" : "3 نقرات للعب، احملها، أو موسيقى");
            case "up": return Tongue.T("استمر هكذا");
            case "calm.drowsy": return Tongue.T("استراحة قريبة تفيدها");
            case "calm.missing": return Tongue.T(Level(Irk) >= 30 ? "مسحة على رأسها تفيد" : "ربّتة صغيرة تكفي");
            case "calm.restless": return Tongue.T("العب معها قليلاً");
            case "calm.low": return Tongue.T("مسحة على رأسها تفيد");
        }
        return Tongue.T("لا تحتاج شيئاً الآن");
    }

    /// <summary>
    /// How fast her energy moves right now, and why: "تنقص ~33/س (عمل)". What goes on and her own wave are added up, and the
    /// larger of the two is named.
    /// </summary>
    public string EnergyNote() {
        DateTime t = Clock();
        double rate = (Tire(fatigue, 1 / 60.0, lastDoing) - fatigue) * 60;
        double wave = OwnLife ? (Awake(t.AddMinutes(-1)) - Awake(t.AddMinutes(1))) * 30 : 0, all = rate + wave;
        return Tongue.T(all > 0 ? "تنقص" : "تعود") + " ~" + Math.Round(Math.Abs(all)) + (Tongue.English ? "/h (" : "/س (") + Tongue.T(Math.Abs(wave) > Math.Abs(rate) ? "موجة نشاطها" : Doing.Names[lastDoing]) + ")" + (Night(t) >= 10 ? " + " + Tongue.T("ليل") : "");
    }

    /// <summary>Whether a level rose (1) or fell (-1) noticeably in the last ten minutes or so.</summary>
    public int Trend(int level) { double d = Level(level) - trendOld[level]; return d >= 3 ? 1 : d <= -3 ? -1 : 0; }

    /// <summary>"3 أيام معاً": the days together, in the number's own grammar.</summary>
    public static string Together(int days) {
        if (days <= 1) return Tongue.T("أول يوم معاً");
        return Tongue.English ? days + " days together" : days == 2 ? "يومان معاً" : days + (days % 100 >= 3 && days % 100 <= 10 ? " أيام معاً" : " يوماً معاً");
    }

    /// <summary>What yesterday left in her mood today, in points.</summary>
    public double Echo { get { return echo; } }

    /// <summary>How well a kind of self-chosen behaviour fits her now, 0 to 1.</summary>
    public double Fit(int family, bool working) { return Clamp(Rank(family, working), 0, 1); }

    /// <summary>The same before it is cut off at 1: a personality's leaning still tells two full fits apart.</summary>
    double Rank(int family, bool working) {
        double e = Level(Energy), j = Level(Joy), k = Level(Irk), v;
        switch (family) {
            case Family.Tired: v = (45 - e) / 30; break;
            case Family.Sulky: v = (k - 20) / Math.Max(20, CrossAt - 15); break;
            case Family.Blues: v = (SadAt + 10 - j) / 20 * Clamp((CrossAt + 10 - k) / 20, 0, 1); break;
            case Family.Spirits: v = Clamp((j - ExcitedAt + 10) / 10, 0, 1) * Clamp((e - 35) / 20, 0, 1) * Clamp((45 - k) / 25, 0, 1); break;
            case Family.Restless: v = e < 25 ? 0 : (Level(Boredom) - 35) / 40; break;
            case Family.Affectionate: v = (Feeling == Band.Lonely ? Math.Max(0, (Level(Company) - 40) / 40) * .8 : .1) + bond / 250; break;      // a need that grows quietly must not crowd out every other story
            case Family.Playful: v = Clamp((j - 50) / 25, 0, 1) * Clamp((e - 35) / 30, 0, 1) * Clamp((45 - k) / 25, 0, 1); break;      // nobody plays while cross
            case Family.Focused: v = working && k < 40 ? 1.2 : .25; break;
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
        look = true;
        if (family == Family.Playful || family == Family.Restless) { if (!Held || Moments[moment].Band != Band.Bored) boredom = Clamp(boredom - 15, 0, 100); }      // a dull moment of her own is not over with one stroll
        else if (family == Family.Affectionate && answered) company *= .94;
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
        readyAt[action] = now + (action == Act.Thrilled ? 300000 : action == Act.Curious ? 45000 : 20000);
        if (Sways(action)) swayFree = now + SwayRestMs;
        // Sitting down or having a coffee because the user is not doing anything is no rest either: it happens at every short pause.
        bool idled = action == pastime;
        pastime = 0; look = true;
        if (own || idled) return;
        switch (action) {
            case Act.Sit: fatigue = Clamp(fatigue - 2, 0, 100); break;
            case Act.Coffee: fatigue = Clamp(fatigue - 3, 0, 100); break;
            case Act.Drag: boredom = Clamp(boredom - 10, 0, 100); break;
            case Act.Dance: case Act.Victory: fatigue = Clamp(fatigue + 1, 0, 100); break;
        }
    }

    // ------------------------------------------------------------------ her answers, by how she feels

    /// <summary>How she takes what happens: the feelings in five groups, one column each in the table of answers.</summary>
    public static class Side {
        public const int Good = 0, Calm = 1, Low = 2, Worn = 3, Cross = 4, Count = 5;       // happy or excited; calm; sad or lonely; tired or bored; cross
        public static readonly string[] English = { "good", "calm", "low", "worn", "cross" };
    }

    /// <summary>What she answers: one row each in the table.</summary>
    public static class On {
        public const int Done = 0, Failed = 1, Two = 2, Three = 3, One = 4, Stroke = 5, Music = 6, GoodNews = 7, BadNews = 8, NewThing = 9,
            Kill = 10, Streak = 11, Team = 12, Won = 13, Lost = 14, Funny = 15, Back = 16, Limit = 17, Count = 18;
        public static readonly string[] English = { "task done", "task failed", "two taps", "three taps", "one tap", "stroke", "music", "good news", "bad news", "new thing",
            "kill", "streak", "team", "won", "died or lost", "died again", "welcome back", "limit reached" };
    }

    static int[] P(params int[] clips) { return clips; }
    // One row for each kind of event (On), one column for each group of feelings (Side); the sixth column is what the gentle
    // ones do when they are cross: they never scold. A cell is a small pool, and of two clips the one just given is not given
    // again. An empty cell: a word is the whole answer. Low and worn out she is glad in small; cross she never throws a party.
    // The shy clip and its smile are never here: that clip answers the long press alone (and has its place in her own stories).
    static readonly int[][][] answers = {
        new[] { P(Act.Cheer, Act.Victory, Act.Dance, Act.Celebrate, Act.Thrilled), P(Act.Celebrate, Act.Glad, Act.Thrilled), P(Act.Warm, Act.Tilt, Act.GladBrief), P(Act.GladBrief, Act.Pleased, Act.Tilt, Act.Warm), P(Act.Pleased, Act.Away), P(Act.Pleased, Act.Glance) },
        new[] { P(Act.Error), P(Act.Error), P(Act.Sulk), P(Act.Sigh), P(Act.Scold), P(Act.Sulk) },
        new[] { P(Act.Heart), P(Act.Heart), P(Act.Warm, Act.PatBrief), P(Act.Warm), P(Act.Pout), P(Act.Glance) },
        new[] { P(Act.Laugh, Act.Butterfly, Act.Dance), P(Act.Joke, Act.Butterfly, Act.Laugh), P(Act.Chuckle), P(Act.Wink), P(Act.Scold), P(Act.Error) },
        new[] { P(Act.Joke, Act.Wink, Act.Butterfly, Act.Giggle), P(Act.Greet, Act.Curious, Act.Wink, Act.Joke), P(Act.Glance, Act.Warm), P(Act.Glance, Act.Aside), P(Act.Scold, Act.Pout, Act.Huff), P(Act.Glance, Act.Aside) },
        new[] { P(Act.Pat, Act.Heart, Act.Contented), P(Act.Pat, Act.Contented), P(Act.Pat), P(Act.Pat), P(Act.Pout), P(Act.PatBrief) },
        new[] { P(Act.Dance), P(Act.Dance, Act.DanceBrief), P(Act.Tilt, Act.DanceBrief), P(Act.Tilt), P(), P() },
        new[] { P(Act.Glad, Act.Heart, Act.Thrilled), P(Act.Glad, Act.Heart), P(Act.Warm), P(Act.Pleased), P(Act.Away), P(Act.Glance) },
        new[] { P(Act.Error), P(Act.Error), P(Act.Sulk), P(Act.Sigh), P(Act.Pout), P(Act.Sulk) },
        new[] { P(Act.Curious), P(Act.Curious), P(Act.CuriousBrief), P(Act.Aside), P(Act.Away), P(Act.Glance) },
        new[] { P(Act.Dance, Act.Cheer, Act.Victory), P(Act.Dance, Act.Cheer), P(Act.Glad, Act.Cheer), P(Act.Glad, Act.GladBrief), P(Act.Cheer), P(Act.Cheer) },
        new[] { P(Act.Cheer, Act.Victory), P(Act.Cheer, Act.Victory), P(Act.Glad, Act.Cheer), P(Act.Glad), P(Act.Cheer), P(Act.Cheer) },
        new[] { P(Act.Glad, Act.GladBrief), P(Act.Glad, Act.GladBrief), P(Act.GladBrief, Act.Warm), P(Act.GladBrief, Act.Pleased), P(Act.GladBrief), P(Act.GladBrief) },
        new[] { P(Act.Victory, Act.Dance, Act.Thrilled), P(Act.Victory, Act.Thrilled), P(Act.Glad, Act.Cheer), P(Act.Glad), P(Act.Cheer), P(Act.Cheer) },
        new[] { P(Act.Error), P(Act.Error), P(Act.Sulk), P(Act.Sigh), P(Act.Scold), P(Act.Sulk) },
        new[] { P(Act.Laugh), P(Act.Laugh), P(Act.Chuckle), P(Act.Chuckle), P(Act.Chuckle), P(Act.Chuckle) },
        new[] { P(Act.Glad), P(Act.Greet), P(Act.Glad), P(Act.GreetBrief), P(Act.Away), P(Act.Glance) },
        // Claude's allowance is used up: she is sad about it whatever her mood, and cross with nobody.
        new[] { P(Act.Downcast, Act.Tearful, Act.Sulk), P(Act.Downcast, Act.Tearful, Act.Sulk), P(Act.Downcast, Act.Tearful, Act.Sulk), P(Act.Downcast, Act.Tearful, Act.Sulk), P(Act.Downcast, Act.Tearful, Act.Sulk), P(Act.Downcast, Act.Tearful, Act.Sulk) } };
    readonly int[] answered = new int[On.Count];       // the answer she gave last to each kind of event

    /// <summary>The clips she may answer this with, in this group of feelings.</summary>
    public static int[] Pool(int on, int side, bool gentle) { return answers[on][side == Side.Cross && gentle ? Side.Count : side]; }

    /// <summary>The group her present feeling belongs to. It goes by the same feeling as the colour of her words (Tone), so the two always agree.</summary>
    public int Taking {
        get {
            switch (Feeling) {
                case Band.Happy: case Band.Excited: return Side.Good;
                case Band.Sad: case Band.Lonely: return Side.Low;
                case Band.Tired: case Band.Bored: return Side.Worn;
                case Band.Cross: return Side.Cross;
            }
            int mild = Mild;
            return mild == Shade.Drowsy ? Side.Worn : mild == Shade.Low ? Side.Low : Side.Calm;
        }
    }

    /// <summary>The colour of the words that go with the answer just given: that of her feeling before the event moved her.</summary>
    public string AnswerTone { get; private set; }
    /// <summary>What she does after the answer just given, when it has a second half (0: none).</summary>
    public int Then { get; private set; }
    /// <summary>Taken once for each event, before it is felt: clip and words both go by it.</summary>
    /// <summary>A look at the user is shy in words with the timid one, and with the gentle ones when they are cross.</summary>
    public bool Shyly { get { return personality == Timid || Gentle && Taken == Side.Cross; } }
    int Take() { AnswerTone = Tone; Then = 0; return Taken = Taking; }
    /// <summary>The group of feelings the last answer was chosen by.</summary>
    public int Taken { get; private set; }

    int From(int on, long now, int[] pool) {
        if (pool.Length == 0) return Act.Idle;
        if (pool.Length > 1 && Array.IndexOf(pool, answered[on]) >= 0) pool = Array.FindAll(pool, k => k != answered[on]);
        int choice = Pick(now, pool);
        return answered[on] = choice == Act.Idle ? pool[0] : choice;
    }

    /// <summary>Her answer to something on the computer or in a match. The event itself is felt when its words are said. Idle: a word is all.</summary>
    public int Answer(int on, long now) { int side = Take(); return From(on, now, Pool(on, side, Gentle)); }

    /// <summary>What has happened to her lately is enough to lose patience over the next failure: the clip and the feeling go by the same.</summary>
    bool Fed { get { return irk >= CrossAt - 8 && T(TBlame) >= .5; } }

    /// <summary>A helper started (3), finished (4) or failed (5) a task.</summary>
    public int TaskEvent(int kind, int finished, long now) {
        int side = Take();
        if (kind == Agents.Started) { Feel(Ev.TaskStart); return side >= Side.Low ? Act.Puzzled : Act.Think; }        // the thinking ends in a broad smile: low, worn out or cross she only ponders
        if (kind == Agents.Failed) {
            Feel(Ev.TaskFail);
            // One failure after another makes her lose patience on the spot; the gentle ones are sorry, never cross about it.
            return side <= Side.Low && Fed ? Act.Scold : From(On.Failed, now, Pool(On.Failed, side, Gentle));
        }
        bool relief = failedLately && (Clock() - failedAt).TotalMinutes < 30;
        Relieved = relief;
        Feel(Ev.TaskDone);
        if (relief && side <= Side.Low && (side == Side.Low || finished % 5 != 0)) return answered[On.Done] = Act.Glad;      // it works again: gladness, not a party
        if (side <= Side.Calm) {                                              // the parties are for when she is in the mood for one
            if (finished % 5 == 0) return answered[On.Done] = Act.Dance;
            if (finished % 3 == 0) return answered[On.Done] = Act.Victory;             // every third: she points to the sky and takes her bow
            // One task after another within minutes: no hop for each. A glad sway, or a cheer when she is in high spirits.
            if (novelty[Ev.TaskDone] >= 4.5) return From(On.Done, now, side == Side.Good ? P(Act.Cheer, Act.Glad, Act.GladBrief) : P(Act.Glad, Act.GladBrief));
        }
        return From(On.Done, now, Pool(On.Done, side, Gentle));
    }

    /// <summary>Taps in a row before she protests: one more for a close friend, one less when cross or worn out.</summary>
    public int Patience { get { return (int)Clamp(T(TPatience) + (bond >= 70 ? 1 : 0) - (Level(Irk) >= 30 ? 1 : 0) - (Level(Energy) < 30 ? 1 : 0), 2, 8); } }
    public bool TooMuch(int taps) { return taps > Patience; }
    /// <summary>The timid and the caring one: they never scold.</summary>
    public bool Gentle { get { return personality == Timid || personality == Caring; } }

    /// <summary>The answer to quick taps on one part of the figure.</summary>
    public int Tap(int taps, Zone zone, long now) {
        int side = Take();
        if (TooMuch(taps)) { Feel(Ev.TooMany); return Gentle ? Act.Error : Act.Scold; }
        if (taps == 2) {
            Feel(Ev.DoubleTap);
            if (side <= Side.Calm && recent[0] == Act.Heart) return answered[On.Two] = Act.Dance;         // the dance comes after a heart, and its words say so
            return From(On.Two, now, Pool(On.Two, side, Gentle));
        }
        if (taps >= 3) { Feel(Ev.TapPlay); return From(On.Three, now, Pool(On.Three, side, Gentle)); }
        bool longing = side == Side.Low || Mild == Shade.Missing;
        Feel(Ev.Tap);
        if (side == Side.Cross) return From(On.One, now, Pool(On.One, side, Gentle));      // still cross: a tap does not make it better
        if (zone == Zone.Head) return side == Side.Worn ? From(On.One, now, P(Act.Pat, Act.PatBrief)) : From(On.One, now, P(Act.Pat, Act.PatBrief, personality == Caring || (longing && bond >= 40) ? Act.Heart : Act.Warm));      // a pat on the head
        if (side >= Side.Low) return From(On.One, now, Pool(On.One, side, Gentle));        // low or worn out: no jokes and no dancing
        if (zone == Zone.Legs && personality != Timid) return From(On.One, now, P(Act.Joke, Act.Butterfly, Act.Dance, Act.Victory));
        if (side == Side.Good && personality != Timid) return From(On.One, now, Pool(On.One, side, false));
        switch (personality) {
            case Timid: return From(On.One, now, side == Side.Good ? P(Act.Glance, Act.Curious, Act.Chuckle) : P(Act.Glance, Act.Curious, Act.Warm));
            case Cheerful: return From(On.One, now, P(Act.Joke, Act.Butterfly, Act.Greet));
            case Caring: return From(On.One, now, P(Act.Heart, Act.Warm, Act.Greet));
            default: return From(On.One, now, Pool(On.One, side, false));
        }
    }

    /// <summary>The pointer stroked her head back and forth. Low, it brings a smile; cross, she pouts first and then lets herself be stroked.</summary>
    public int Stroke(long now) {
        int side = Take();
        bool again = now - lastStroke < 20000;
        lastStroke = now;
        Feel(Ev.Stroke);
        if (side == Side.Low) Then = Act.Warm;
        else if (side == Side.Cross) { if (recent[0] == Act.Pat) return Act.Pat; Then = Act.Pat; }      // she has given in already: no second pout
        else if (again && recent[0] == Act.Pat && side != Side.Worn) return answered[On.Stroke] = Act.Heart;
        return From(On.Stroke, now, Pool(On.Stroke, side, Gentle));
    }

    /// <summary>She was shaken about while being carried.</summary>
    public int Shaken() { Feel(Ev.Shaken); return Dizzy(); }
    /// <summary>How she shows that she was handled roughly: upset, or cross when she has had enough of it.</summary>
    public int Dizzy() { return Level(Irk) >= CrossAt && !Gentle ? Act.Scold : Act.Error; }
    /// <summary>Whether being whirled about is fun for her right now: in high spirits, or cheerful by nature and not cross.</summary>
    public bool Thrilled { get { int f = Feeling; return Level(Irk) < 20 && (f == Band.Excited || f == Band.Happy || personality == Cheerful); } }

    /// <summary>The hello for someone who was away: a wave, or open arms when she missed them. Cross, she looks aside first, and then waves a little after all.</summary>
    public int Welcome(long now) {
        int side = Take();
        if (side == Side.Cross) Then = Act.GreetBrief;
        else if (side == Side.Calm && Level(Company) >= 58) return Act.Glad;
        return From(On.Back, now, Pool(On.Back, side, Gentle));
    }

    // Between two stories she does not only stand there: a short look now and then, of a kind that suits her feeling. None that
    // smiles when she is low or cross.
    static readonly int[][] looks = {
        P(Act.Tilt, Act.Pleased, Act.Glance, Act.DanceBrief, Act.Giggle, Act.Contented), P(Act.Glance, Act.Tilt, Act.Aside, Act.Hair, Act.Quiet, Act.Contented), P(Act.Stare, Act.Sigh, Act.Glance, Act.Quiet, Act.Breath),
        P(Act.Drowsy, Act.Stare, Act.Aside, Act.Sigh, Act.Hair, Act.Quiet, Act.Breath), P(Act.Stare, Act.Pout, Act.Away, Act.Quiet, Act.Huff, Act.Folded) };
    // Sad is not lonely and bored is not tired, though they answer alike: left to herself, standing, each has looks of its own.
    static readonly int[][] ownLooks = { null, null, P(Act.DanceBrief, Act.Giggle, Act.Wink, Act.Tilt, Act.Thrilled), P(Act.Aside, Act.Puzzled, Act.Hair, Act.Sigh, Act.Quiet, Act.Dull), P(Act.Longing, Act.Glance, Act.Stare, Act.Quiet, Act.Breath, Act.Sorrow), P(Act.Tearful, Act.Stare, Act.Sigh, Act.Quiet, Act.Downcast, Act.Breath, Act.Sorrow), null, null };
    /// <summary>The short looks of one feeling (Band), standing.</summary>
    public static int[] LooksOf(int feeling, int side) { return ownLooks[feeling] ?? looks[side]; }
    static readonly int[] gentleCross = P(Act.Stare, Act.Away, Act.Quiet, Act.Breath, Act.Sorrow);       // the gentle ones do not glare
    /// <summary>The short looks of a group of feelings, standing. (At her laptop there are none: the film of her work is not cut into.)</summary>
    public static int[] Looks(int side) { return looks[side]; }
    public int Glimpse(long now) {
        int[] pool = Gentle && Taking == Side.Cross ? gentleCross : LooksOf(Feeling, Taking);
        if (now < swayFree) pool = Array.FindAll(pool, k => !Sways(k));
        int choice = Pick(now, pool);
        return choice == Act.Idle ? pool[0] : choice;
    }

    // The dance and her joy are two films of the same thing, swaying on the spot, and each has a short form: four clips that
    // look alike. In high spirits all four suit her, so one followed the other within a minute. After any of them she does
    // not begin another by herself for a while. An answer to the user (a finished task, a song) is not held back by this.
    public static bool Sways(int clip) { return clip == Act.Dance || clip == Act.DanceBrief || clip == Act.Glad || clip == Act.GladBrief; }
    public const long SwayRestMs = 3 * 60000;
    long swayFree;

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
        if (k == Act.Scold || k == Act.Error) weight += Level(Irk) / 30;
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
    const long MetGapMs = 30 * 60000;
    int lastScene, runFamily, runLength, toldDay;
    readonly long[] toldAt = new long[Scenes.All.Length], clipFree = new long[Act.Count + 2], metAt = new long[Family.Count];
    readonly int[] toldToday = new int[Scenes.All.Length];

    void ForgetStories() {
        lastScene = runFamily = -1; runLength = 0; toldDay = 0;
        for (int i = 0; i < toldAt.Length; i++) toldAt[i] = LongAgo;
        for (int i = 0; i < metAt.Length; i++) metAt[i] = LongAgo;
        Array.Clear(clipFree, 0, clipFree.Length); Array.Clear(toldToday, 0, toldToday.Length); swayFree = 0;
    }

    /// <summary>
    /// This story can be told now: it suits who she is and how she feels, and it has rested. "sooner": nothing that has rested
    /// long enough is left, so a shorter rest will do, for the story and for the everyday clips in it.
    /// </summary>
    bool CanTell(int i, long now, bool room, bool sooner) {
        Scene s = Scenes.All[i];
        if (i == lastScene || now - toldAt[i] < Scenes.Again(toldToday[i], sooner)) return false;
        if (s.Steps[0].Clip == recent[0]) return false;         // the clip she showed last does not open the next story
        if ((s.Only != 0 && (s.Only & 1 << personality) == 0) || (s.Never & 1 << personality) != 0) return false;
        if (bond < s.MinBond || Level(Energy) < s.MinEnergy || !s.Suits(Feeling)) return false;
        foreach (Step step in s.Steps) {
            if (step.Clip == Scenes.Walk && !room) return false;
            if (now < swayFree && Sways(step.Clip)) return false;
            if (now < clipFree[step.Clip + 1] && !(sooner && Scenes.Common(step.Clip) && step.Clip != Act.Joke)) return false;        // a gag is only funny when it is not told again at once
        }
        return true;
    }

    static bool Glum(int family) { return family == Family.Sulky || family == Family.Blues; }
    static bool Merry(int family) { return family == Family.Playful || family == Family.Spirits; }

    /// <summary>
    /// The story she is in no longer suits what she feels: a merry one now that she is low, or a gloomy one now that she is glad.
    /// She does not go on with it; what is on screen plays out first.
    /// </summary>
    public bool Jars(int scene) {
        Scene s = Scenes.All[scene]; int f = Feeling; bool glad = f == Band.Happy || f == Band.Excited;
        return ((Scenes.Low & 1 << f) != 0 && (Merry(s.Family) || !s.Suits(f))) || (glad && (!s.Suits(f) || s.Family == Family.Tired || Glum(s.Family)));
    }

    bool AnyOf(int family, long now, bool room, bool sooner) {
        for (int i = 0; i < Scenes.All.Length; i++) if (Scenes.All[i].Family == family && CanTell(i, now, room, sooner)) return true;
        return false;
    }

    /// <summary>
    /// How likely each kind of story is now. Every kind that fits at least half as well as the best one is in the draw, by its
    /// fit squared, so her feeling shows and a long afternoon is still not all of one colour. The kind just told counts for less,
    /// and after two in a row for less again. Nothing merry while she is cross, sad or worn out.
    /// "reach": how far from the best a kind may be; 0 lets in every kind that fits at all.
    /// </summary>
    double[] Chances(double reach) {
        var chance = new double[Family.Count];
        int feeling = Feeling; double top = 0;
        bool glad = feeling == Band.Happy || feeling == Band.Excited, low = (Scenes.Low & 1 << feeling) != 0 || (Sore && !glad);
        for (int f = 0; f < Family.Count; f++) { chance[f] = low && Merry(f) ? 0 : Math.Max(glad && f == Family.Playful ? .5 * lean[personality, f] * Clamp((45 - Level(Irk)) / 25, 0, 1) : 0, Rank(f, false)); top = Math.Max(top, chance[f]); }
        // What has just happened sets the kind of the next story, if it suits her feeling: after a pat something near, after a song a dance.
        int after = brought >= 0 && alive - broughtAt < BroughtFor ? brought : -1;
        if (after >= 0 && !((low || feeling == Band.Lonely) && Merry(after)) && (!Glum(after) || feeling == Band.Cross || (after == Family.Blues && feeling == Band.Sad))) chance[after] = Math.Max(chance[after], top); else after = -1;
        for (int f = 0; f < Family.Count; f++) {
            bool glumNow = feeling == Band.Cross || (f == Family.Blues && (feeling == Band.Sad || Mild == Shade.Low));
            if (glad && (f == Family.Tired || f == Family.Blues || (f == Family.Sulky && Level(Irk) < CrossAt))) { chance[f] = 0; continue; }       // a stroke can make her glad when she is worn out: she does not yawn over it
            if (chance[f] < Math.Max(.1, reach * top) || (Glum(f) && !glumNow && chance[f] < top)) { chance[f] = 0; continue; }     // a little sadness or irritation under another feeling is not told
            chance[f] *= chance[f];
            if (f == runFamily) chance[f] *= runLength >= 2 ? .25 : .5;
            if (f == after) chance[f] *= 4;
        }
        return chance;
    }

    /// <summary>The kind of story that is likeliest next (-1: none, she just stands). For the panel; Plan draws among all that fit.</summary>
    public int Leaning(long now, bool room) {
        for (int pass = 0; pass < 4; pass++) {
            double[] chance = Chances(pass < 2 ? .5 : 0);
            int best = -1;
            for (int f = 0; f < chance.Length; f++) if (chance[f] > 0 && (best < 0 || chance[f] > chance[best] + 1e-9) && AnyOf(f, now, room, pass % 2 == 1)) best = f;
            if (best >= 0) return best;
        }
        return -1;
    }

    /// <summary>
    /// The story she tells now, as an index into Scenes.All; -1: none. First the kind (Chances), then in it a story not told
    /// today, or else one of those told longest ago. When everything that suits her has been told lately a story comes round
    /// sooner, and only then does she reach for a kind that suits her less.
    /// </summary>
    public int Plan(long now, bool room) {
        DateTime today = Clock().Date;
        int day = today.Year * 10000 + today.Month * 100 + today.Day;
        if (day != toldDay) { toldDay = day; Array.Clear(toldToday, 0, toldToday.Length); }
        for (int pass = 0; pass < 4; pass++) {
            bool sooner = pass % 2 == 1;
            double[] chance = Chances(pass < 2 ? .5 : 0);
            int family = -1; double sum = 0;
            for (int f = 0; f < chance.Length; f++) {
                if (chance[f] <= 0 || !AnyOf(f, now, room, sooner)) continue;
                sum += chance[f];
                if (random.NextDouble() * sum < chance[f]) family = f;
            }
            if (family >= 0) return Within(family, now, room, sooner);
        }
        return -1;
    }

    int Within(int family, long now, bool room, bool sooner) {
        var fresh = new System.Collections.Generic.List<int>(); var told = new System.Collections.Generic.List<int>();
        for (int i = 0; i < Scenes.All.Length; i++) if (Scenes.All[i].Family == family && CanTell(i, now, room, sooner)) (toldToday[i] == 0 ? fresh : told).Add(i);
        if (fresh.Count > 0) return fresh[random.Next(fresh.Count)];
        told.Sort((x, y) => toldAt[x].CompareTo(toldAt[y]));
        return told[random.Next(Math.Min(told.Count, 1 + told.Count / 3))];       // one of the oldest, not always the oldest: no fixed round
    }

    /// <summary>She begins this story.</summary>
    public void Begin(int scene, long now) {
        Scene s = Scenes.All[scene];
        lastScene = scene; toldAt[scene] = now; toldToday[scene]++;
        if (s.Family == brought) brought = -1;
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
        double scale = T(TCalm) * Clamp(.65 + Level(Energy) / 200 - Level(Boredom) / 400, .6, 1.4) * (hour >= 23 || hour < 6 ? .8 : 1);
        return new[] { 28, 65, 120 }[n] * 1000 * scale;
    }

    /// <summary>What the user's absence leads to: fidgeting, then sitting down, then sleep. 0 = nothing new.</summary>
    public int IdleAction(uint awayMs, long now) {
        if (awayMs < 2000) { stage = 0; return 0; }
        if (stage < 3 && awayMs >= StageAfterMs(2)) { stage = 3; return Act.Sleep; }
        if (stage < 2 && awayMs >= StageAfterMs(1)) { stage = 2; return pastime = Taking >= Side.Low ? Pick(now, Act.Stare, Act.Sigh) : Pick(now, Act.Sit, Act.Butterfly, personality == Cheerful ? Act.Butterfly : Act.Sit); }
        if (stage == 0 && awayMs >= StageAfterMs(0)) { stage = 1; return pastime = Taking == Side.Good ? Pick(now, Act.Coffee, Act.Hair, Act.Tilt) : Taking >= Side.Low ? Pick(now, Act.Bored, Act.Bored, Act.CoffeeQuiet) : Mild == Shade.Restless ? Pick(now, Act.Bored, Act.Bored, Act.Coffee) : Pick(now, Act.Coffee, Act.Hair, Act.Glance); }        // with nothing the matter she does not droop on her stool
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
        liftedAt = helloAt = alive; look = true; Snapshot();
    }

    // Her own life and the stories already told are kept in an entry of their own ("life"): the "mood" entry stays readable by
    // the versions before it. What she sways by is not in "mood", so such a version finds her as events left her.

    static string List(double[] values) {
        var parts = new string[values.Length];
        for (int i = 0; i < parts.Length; i++) parts[i] = values[i].ToString("0.###", CultureInfo.InvariantCulture);
        return string.Join(",", parts);
    }
    static uint Sum(string text) { uint h = 2166136261; foreach (char c in text) h = unchecked((h ^ c) * 16777619); return h; }

    /// <summary>
    /// Her own life and the memory of her stories, in one line. "now": the clock the stories are told by (milliseconds).
    /// Version, time saved, chances, minutes to the next moment, the moment and the minutes it still holds, where it leads and
    /// where she stands, the shares of her feelings, the moments of the last hours, the stories, and a check sum.
    /// </summary>
    public string SerializeLife(long now) {
        // A moment is let go only on the next mark (Live), up to ten minutes late while nobody is there: until then nothing is left of it, never less.
        var came = new System.Collections.Generic.List<string>(); var told = new System.Collections.Generic.List<string>();
        for (int i = 0; i < cameAt.Length; i++) { double ago = (alive - cameAt[i]) / 60; if (ago < AgainAfter) came.Add(Moments[i].Key + ":" + ago.ToString("0.#", CultureInfo.InvariantCulture)); }
        for (int i = 0; i < toldAt.Length; i++) {
            if (toldAt[i] <= LongAgo) continue;
            told.Add(Scenes.All[i].Name + ":" + Math.Max(0, (now - toldAt[i]) / 1000).ToString(CultureInfo.InvariantCulture) + ":" + toldToday[i].ToString(CultureInfo.InvariantCulture));
        }
        string text = string.Join(" ", new[] { "1", Unix().ToString(CultureInfo.InvariantCulture), dice.ToString(CultureInfo.InvariantCulture), untilNext.ToString("0.#", CultureInfo.InvariantCulture),
            Held ? Moments[moment].Key : "-", (Held ? Math.Max(0, (holds - alive) / 60) : 0).ToString("0.##", CultureInfo.InvariantCulture), List(rest), List(sway), List(lately),
            came.Count > 0 ? string.Join(",", came.ToArray()) : "-", toldDay.ToString(CultureInfo.InvariantCulture), told.Count > 0 ? string.Join(",", told.ToArray()) : "-" });
        return text + " " + Sum(text).ToString("x8", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// What still hurts, and which feelings she had within the hour, by how long ago (seconds). An entry of its own: an older
    /// version reads the one of her life only in the form it knows.
    /// </summary>
    public string SerializeHurt() {
        var ago = new double[leftAt.Length];
        for (int b = 0; b < ago.Length; b++) ago[b] = Math.Min(Forgotten, alive - leftAt[b]);
        return string.Join(" ", new[] { "1", Unix().ToString(CultureInfo.InvariantCulture), roughBy.ToString(CultureInfo.InvariantCulture),
            Math.Min(Forgotten, alive - roughAt).ToString("0", CultureInfo.InvariantCulture), Math.Min(Forgotten, alive - badAt).ToString("0", CultureInfo.InvariantCulture), List(ago) });
    }
    const double Forgotten = 86400;

    /// <summary>Takes that up again, after RestoreLife. A missing or damaged entry changes nothing: false.</summary>
    public bool RestoreHurt(string text) {
        string[] parts = (text ?? "").Trim().Split(' ');
        long saved; int by; double rough, bad; var ago = new double[leftAt.Length];
        if (parts.Length != 6 || parts[0] != "1" || !long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out saved) || !int.TryParse(parts[2], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out by)
            || !Read(parts[3], 0, Forgotten, out rough) || !Read(parts[4], 0, Forgotten, out bad) || !Read(parts[5], 0, Forgotten, ago)) return false;
        double closed = Math.Max(0, Unix() - saved);
        bool known = by == Ev.TooMany || by == Ev.Shaken || by == Ev.Hurled || by == Ev.Bumped || by == Ev.Rushed;
        roughBy = known ? by : -1; roughAt = known ? alive - rough - closed : -1e9; badAt = alive - bad - closed;
        for (int b = 0; b < ago.Length; b++) leftAt[b] = alive - ago[b] - closed;
        if (moment >= 0) momentSince = Math.Min(momentSince, cameAt[moment]);        // before or after what hurt: that decides which of them is the reason
        if (Sore) { if (!Held) spell = false; liftedAt = alive; }            // and it shows, as it did before
        look = true; Look(); Snapshot();
        return true;
    }

    static bool Read(string text, double low, double high, out double value) { return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value >= low && value <= high; }
    static bool Read(string text, double low, double high, double[] into) {
        string[] parts = text.Split(',');
        if (parts.Length != into.Length) return false;
        for (int i = 0; i < parts.Length; i++) if (!Read(parts[i], low, high, out into[i])) return false;
        return true;
    }
    static int FindMoment(string key) { for (int i = 0; i < Moments.Length; i++) if (Moments[i].Key == key) return i; return -1; }

    /// <summary>
    /// Takes up her own life where it was, after Restore. A missing or damaged entry changes nothing at all: false. Moments and
    /// stories that this version does not know are passed over.
    /// </summary>
    public bool RestoreLife(string text, long now) {
        text = (text ?? "").Trim();
        int end = text.LastIndexOf(' ');
        if (end < 0 || text.Substring(end + 1) != Sum(text.Substring(0, end)).ToString("x8", CultureInfo.InvariantCulture)) return false;
        string[] parts = text.Substring(0, end).Split(' ');
        if (parts.Length != 12 || parts[0] != "1") return false;
        long saved; uint chances; double next, left; int day;
        double[] to = new double[Swayed], at = new double[Swayed], share = new double[lately.Length];
        if (!long.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out saved) || !uint.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out chances)
            || !Read(parts[3], Undrawn, 60, out next) || !Read(parts[5], 0, HeldOnce, out left) || !Read(parts[6], -100, 100, to) || !Read(parts[7], -100, 100, at) || !Read(parts[8], 0, 1, share)
            || !int.TryParse(parts[10], NumberStyles.Integer, CultureInfo.InvariantCulture, out day)) return false;
        double[] ago = new double[Moments.Length]; long[] told = new long[toldAt.Length]; int[] times = new int[toldAt.Length];
        for (int i = 0; i < ago.Length; i++) ago[i] = -1;
        for (int i = 0; i < told.Length; i++) told[i] = -1;
        if (parts[9] != "-") foreach (string item in parts[9].Split(',')) {
            string[] pair = item.Split(':'); double minutes;
            if (pair.Length != 2 || !Read(pair[1], 0, KeptOnce, out minutes)) return false;
            int i = FindMoment(pair[0]); if (i >= 0) ago[i] = minutes;
        }
        if (parts[11] != "-") foreach (string item in parts[11].Split(',')) {
            string[] three = item.Split(':'); long seconds; int count;
            if (three.Length != 3 || !long.TryParse(three[1], NumberStyles.None, CultureInfo.InvariantCulture, out seconds) || !int.TryParse(three[2], NumberStyles.None, CultureInfo.InvariantCulture, out count)) return false;
            int i = Scenes.Find(three[0]); if (i >= 0) { told[i] = seconds; times[i] = count; }
        }
        double closed = Math.Max(0, Unix() - saved) / 60;
        next = Math.Min(next, between[personality, 1]); left = Math.Min(left, between[personality, 1]);      // an entry from before is taken up at today's pace
        dice = chances;
        untilNext = next <= Undrawn ? Undrawn : Math.Max(AfterHello, next);
        for (int i = 0; i < Swayed; i++) { rest[i] = to[i]; sway[i] = at[i] * Math.Exp(-closed * .6931 / Swing); }
        moment = parts[4] == "-" ? -1 : FindMoment(parts[4]); momentSince = alive;
        if (moment >= 0 && left > closed) holds = alive + 60 * (left - closed); else { moment = -1; Release(1); }
        Array.Copy(share, lately, share.Length);
        for (int i = 0; i < ago.Length; i++) cameAt[i] = ago[i] < 0 ? -1e9 : alive - 60 * (ago[i] + closed);
        ForgetStories();
        toldDay = day;
        for (int i = 0; i < told.Length; i++) {
            if (told[i] < 0) continue;
            toldAt[i] = now - 1000 * Math.Min(told[i] + (long)(closed * 60), 1000000000L); toldToday[i] = times[i];
            foreach (Step step in Scenes.All[i].Steps) { long pause = Scenes.Rest(step.Clip); if (pause > 0) clipFree[step.Clip + 1] = Math.Max(clipFree[step.Clip + 1], toldAt[i] + pause); }
        }
        liftedAt = alive; Look(); spell = !Held && untilNext > 0; Snapshot();
        return true;
    }
}
