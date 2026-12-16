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
/// Her inner state: five levels that drift toward the chosen personality and react to what happens.
/// It decides which clip answers a tap, a stroke, a finished task or a quiet moment.
/// </summary>
sealed class Mind {
    public const int Energy = 0, Joy = 1, Annoyance = 2, Sleepiness = 3, Bond = 4, Levels = 5;
    public static readonly string[] LevelNames = { "الطاقة", "السعادة", "الانزعاج", "النعاس", "الأُلفة" };
    public static readonly string[] Personalities = "ديناميكية|خجولة|مرحة|حنونة|مزاجية|مجتهدة|نعسانة".Split('|');
    public const int Dynamic = 0, Timid = 1, Cheerful = 2, Caring = 3, Moody = 4, Diligent = 5, Sleepy = 6;

    // Resting energy, joy, annoyance and sleepiness of each personality.
    static readonly int[,] rest = { { 68, 64, 8, 24 }, { 55, 55, 10, 35 }, { 85, 80, 5, 15 }, { 65, 75, 5, 25 }, { 55, 45, 30, 30 }, { 75, 60, 12, 20 }, { 40, 60, 8, 70 } };
    static readonly int[] patience = { 4, 3, 6, 5, 2, 4, 4 };            // taps in a row before she protests
    static readonly double[] calm = { 1, 1.15, .8, 1, 1.05, 1.35, .65 };  // how slowly she gets bored
    // What she does on her own between two standing loops.
    static readonly int[][] repertoire = {
        new[] { Act.Butterfly, Act.Think, Act.Bored, Act.Coffee, Act.Sit, Act.Curious, Act.Shy, Act.Joke, Act.WalkRight, Act.WalkLeft, Act.Mirror },
        new[] { Act.Shy, Act.Curious, Act.Sit, Act.Butterfly, Act.Mirror },
        new[] { Act.Joke, Act.Butterfly, Act.Dance, Act.WalkRight, Act.WalkLeft, Act.Glad, Act.Mirror },       // not the wave: by herself it would look like "a helper needs you"
        new[] { Act.Heart, Act.Glad, Act.Shy, Act.Butterfly, Act.Mirror },
        new[] { Act.Scold, Act.Bored, Act.Joke, Act.Think },
        new[] { Act.Think, Act.Work, Act.Coffee },
        new[] { Act.Bored, Act.Sit, Act.Coffee } };

    readonly double[] level = new double[Levels];
    readonly int[] recent = new int[5];
    readonly long[] readyAt = new long[Act.Count + 1];
    readonly Random random;
    int personality, boredom;       // boredom: 0 fresh, 1 fidgeted, 2 sat down, 3 fell asleep
    long lastStroke = long.MinValue / 2;

    public Mind(Random random) { this.random = random; level[Bond] = 20; }
    public int Personality { get { return personality; } }
    public int Get(int i) { return (int)Math.Round(level[i]); }
    public int[] Repertoire { get { return repertoire[personality]; } }

    int Target(int i) {
        int hour = DateTime.Now.Hour;
        if (personality == Dynamic && (hour < 6 || hour >= 22)) return new[] { 47, 60, 8, 60 }[i];   // late: winding down
        return rest[personality, i];
    }

    public void Select(int kind) {
        personality = Math.Max(0, Math.Min(Personalities.Length - 1, kind)); boredom = 0;
        for (int i = 0; i < 4; i++) level[i] = Target(i);
    }

    void Change(double energy, double joy, double annoyance, double sleepiness, double bond = 0) {
        double[] delta = { energy, joy, annoyance, sleepiness, bond };
        for (int i = 0; i < Levels; i++) level[i] = Math.Min(100, Math.Max(0, level[i] + delta[i]));
    }

    /// <summary>Called every two seconds: drift toward the personality, and the effect of what she is doing.</summary>
    public void Tick(int action, uint idleMs) {
        for (int i = 0; i < 4; i++) level[i] += (Target(i) - level[i]) * .035;
        if (action == Act.Sleep) Change(2, 0, -1, -3);
        else if (action == Act.Work || action == Act.Think) Change(-.5, 0, -.2, .4);
        else if (idleMs > 20000) Change(-.35, -.18, -.35, .7);
        else Change(0, 0, -.25, 0);
    }

    /// <summary>Notes that a clip started, so it is not repeated at once, and applies how it feels.</summary>
    public void Record(int action, long now) {
        if (action == Act.Idle) return;
        Array.Copy(recent, 0, recent, 1, recent.Length - 1); recent[0] = action;
        readyAt[action] = now + (action == Act.Curious ? 45000 : 20000);
        switch (action) {
            case Act.Wake: Change(10, 4, -4, -25); break;
            case Act.Heart: Change(0, 8, -6, 0, .6); break;
            case Act.Pat: Change(1, 5, -5, 0, .4); break;
            case Act.Watch: Change(2, 3, -3, 0); break;
            case Act.Cheer: Change(-2, 6, -4, -2); break;
            case Act.Laugh: Change(-1, 6, -6, 0); break;
            case Act.Glad: Change(0, 5, -3, -2); break;
            case Act.Mirror: Change(0, 2, -1, 0); break;
            case Act.Butterfly: case Act.Joke: Change(-2, 4, 0, -2); break;
            case Act.Drag: Change(0, 0, 3, 0); break;
            case Act.Sit: case Act.Coffee: Change(4, 1, -2, -3); break;
            case Act.Dance: case Act.WalkLeft: case Act.WalkRight: Change(-3, 1, 0, -1); break;
        }
    }

    /// <summary>A helper started (3), finished (4) or failed (5) a task.</summary>
    public int TaskEvent(int kind, int finished, long now) {
        boredom = 0;
        if (kind == 3) { Change(-2, 0, 0, 1); return Act.Think; }
        if (kind == 5) { Change(0, -8, 15, 0); return Get(Annoyance) > 45 ? Act.Scold : Act.Error; }
        Change(4, 12, -12, -3, .3);
        return finished % 5 == 0 ? Act.Dance : Act.Celebrate;
    }

    /// <summary>True when this many quick taps is more than she puts up with.</summary>
    public bool TooMuch(int taps) { return taps > patience[personality]; }

    /// <summary>The answer to quick taps on one part of the figure.</summary>
    public int Tap(int taps, Zone zone, long now) {
        if (TooMuch(taps)) { Change(0, -9, 20, 0, -1); return Pick(now, Act.Scold, Act.Error); }
        if (taps == 2) { Change(0, 4, -2, 0, .4); return recent[0] == Act.Heart ? Act.Dance : Act.Heart; }
        if (taps >= 3) return Pick(now, Act.Joke, Act.Laugh, Act.Butterfly);
        Change(0, 3, 0, 0, .15);
        if (personality == Moody && Get(Annoyance) > 42) return Pick(now, Act.Scold, Act.Error);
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
        Change(1, 7, -10, 0, 1.2);
        return again && recent[0] == Act.Pat ? Act.Heart : Act.Pat;
    }

    /// <summary>She was shaken about while being carried.</summary>
    public int Shaken() { Change(-2, -5, 14, 0, -.5); return Get(Annoyance) > 50 ? Act.Scold : Act.Error; }

    /// <summary>The first hello of a new day strengthens the bond; days apart weaken it a little.</summary>
    public void NewDay(int daysAway) { Change(0, 3, 0, 0, daysAway <= 1 ? 2 : -Math.Min(12, 2 * daysAway)); }

    /// <summary>A weighted choice that avoids what she just did and follows her mood.</summary>
    public int Pick(long now, params int[] pool) {
        double sum = 0; int choice = 0;
        for (int pass = 0; pass < 2 && choice == 0; pass++)
            foreach (int k in pool) {
                if (k == recent[0] || (pass == 0 && readyAt[k] > now)) continue;
                double weight = 1;
                if (k == Act.Scold || k == Act.Error) weight += Get(Annoyance) / 30.0;
                if (k == Act.Butterfly || k == Act.Dance || k == Act.Joke || k == Act.Heart) weight *= (Get(Joy) + 25) * (Get(Energy) + 25) / 6400.0;
                if (k == Act.Bored || k == Act.Sit || k == Act.Coffee) weight += (Get(Sleepiness) + 100 - Get(Energy)) / 100.0;
                if (k == Act.Heart) weight *= .6 + Get(Bond) / 60.0;
                if (Array.IndexOf(recent, k) >= 0) weight *= .28;
                sum += weight;
                if (random.NextDouble() * sum < weight) choice = k;
            }
        return choice == 0 ? Act.Idle : choice;
    }

    /// <summary>What the user's absence leads to: fidgeting, then sitting down, then sleep. 0 = nothing new.</summary>
    public int IdleAction(uint awayMs, long now) {
        if (awayMs < 2000) { boredom = 0; return 0; }
        double seconds = awayMs / (1000 * calm[personality] * (1.22 - Get(Sleepiness) / 160.0));
        if (boredom < 3 && seconds >= 120) { boredom = 3; return Act.Sleep; }
        if (boredom < 2 && seconds >= 65) { boredom = 2; return Pick(now, Act.Sit, Act.Butterfly, personality == Cheerful ? Act.Butterfly : Act.Sit); }
        if (boredom == 0 && seconds >= 28) { boredom = 1; return Pick(now, Act.Bored, Act.Bored, Act.Coffee); }
        return 0;
    }

    public string Serialize() {
        var parts = new string[Levels];
        for (int i = 0; i < Levels; i++) parts[i] = level[i].ToString("0.#", CultureInfo.InvariantCulture);
        return string.Join(" ", parts);
    }

    public void Restore(string text) {
        string[] parts = (text ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != Levels) return;
        var read = new double[Levels];
        for (int i = 0; i < Levels; i++)
            if (!double.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out read[i]) || read[i] < 0 || read[i] > 100) return;
        read.CopyTo(level, 0);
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
        { "done5", new[] { "Five tasks in a row! Time to dance \u266A" } },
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

    public static string Greeting(Random random) {
        int hour = DateTime.Now.Hour;
        return Pick(hour >= 5 && hour < 12 ? "morning" : hour >= 12 && hour < 17 ? "noon" : hour >= 17 && hour < 23 ? "evening" : "night", random);
    }
}