using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// The clips, by what they show. Up to Files the numbers are the asset file names; the ones after that are short
/// movements: a stretch of one of those files under a number of its own (see "pieces").
/// </summary>
static class Act {
    public const int Idle = 1, Work = 2, Think = 3, Celebrate = 4, Error = 5, Scold = 6, Heart = 7, Drag = 8,
        Bored = 9, Sleep = 10, Wake = 11, WalkRight = 12, Coffee = 13, Butterfly = 14, Sit = 15, Curious = 16,
        Greet = 17, Dance = 18, WalkLeft = 19, Shy = 20, Joke = 21, Pat = 22, Watch = 23, Cheer = 24,
        Copy = 25, Paste = 26, Read = 27, Mirror = 28, Laugh = 29, Glad = 30, Fight = 31, Victory = 32,
        Quiet = 33, Longing = 34, Drowsy = 35,        // standing with a calm face and no smile; looking out for somebody who does not come; her eyes fall shut and her head sinks
        Faces = 36;                                   // four looks of low feelings, standing; only its pieces are used (Breath, Huff, Dull, Downcast)
    public const int Folded = 37, Sorrow = 38;        // on her feet for as long as she likes: arms folded and her face turned away, pouting; her hands together and her eyes on the ground
    public const int Sweets = 39, Thrilled = 40;       // three glad looks, standing (only its pieces are used: Contented, Giggle, Demure); she claps, bounces and holds her fists to her cheeks
    // In a match of League of Legends, and two of them outside it too:
    public const int Flashed = 41,      // she claps and laughs: the player used Flash and died all the same
        Tense = 42,                     // she follows something anxiously, her hands together
        EmptyHand = 43,                 // she looks at her empty hand, as if something should be in it
        Bow = 44,                       // she draws a bow of light and lets an arrow fly: a kill
        Tut = 45,                       // she wags her finger: the third death, the sixth, ...
        Potion = 46,                    // she drinks a potion: the player is back at the base with full health
        Ribbons = 47,                   // she dances with two ribbons: the player is going home
        Defeat = 48,                    // she is struck down and falls to the ground: the player died
        Hourglass = 49;                 // lying there she watches an hourglass until the player is alive again; a true loop
    /// <summary>The number of clip files. The edition that has no film of the shield ends at 49: then Shield is 0 and nothing ever chooses it.</summary>
    public const int Files = 50;
    public const int Shield = Files >= 50 ? 50 : 0;       // she kneels behind a shield, arrows strike it, and she breaks out with her sword

    // The short movements. Looks between two things she does, and answers too small for a whole clip:
    public const int Glance = Files + 1, Hair = Files + 2, Tilt = Files + 3, Pleased = Files + 4, Warm = Files + 5, Startled = Files + 6, Bashful = Files + 7, Wink = Files + 8,
        Aside = Files + 9, Chuckle = Files + 10, CuriousBrief = Files + 11, DanceBrief = Files + 12, PatBrief = Files + 13, GladBrief = Files + 14, GreetBrief = Files + 15;
    // Low moods that stay low: none of these ends in a smile, and Stare is the pose she rests in. The one exception is
    // Perch: on the shelf she smiles softly in every frame, so it is a seat for calm hours and for missing the user, never for
    // being sad, tired or cross.
    public const int Sulk = Files + 16, Pout = Files + 17, Away = Files + 18, Puzzled = Files + 19, Tearful = Files + 20, Sigh = Files + 21, Stare = Files + 22, Perch = Files + 23,
        CoffeeQuiet = Files + 24, ReadQuiet = Files + 25;
    // A whole reading with something funny in it. (None is cut out of the working or the watching film: those run on without a
    // cut for as long as she is at them. A jump to another of their frames shows two heads for a moment, and another face after it.)
    public const int ReadAmused = Files + 26;
    // The low feelings on her feet: each begins and ends in the calm face of Quiet. She lets out a breath, frowns with her head on one side,
    // rolls her eyes for want of something to do, is near to tears.
    public const int Breath = Files + 27, Huff = Files + 28, Dull = Files + 29, Downcast = Files + 30;
    // Glad and small, from the smile she stands with: her eyes close for a moment, she giggles with closed lips, she looks down shyly.
    public const int Contented = Files + 31, Giggle = Files + 32, Demure = Files + 33;
    public const int Count = Files + 33;

    /// <summary>
    /// A stretch of a file. From, To: two frames between which it can swing while it is held (0, 0: it cannot be held).
    /// Linger: how long (ms) it lasts when nobody says otherwise; 0: just once through. Cuts: pairs of frames that look
    /// alike; after the first she goes on at the second.
    /// </summary>
    sealed class Piece {
        public readonly int Source, First, Last, From, To, Linger; public readonly string Name; public readonly int[] Cuts;
        public Piece(int source, int first, int last, int from, int to, int linger, string name, params int[] cuts) {
            Source = source; First = first; Last = last; From = from; To = to; Linger = linger; Name = name; Cuts = cuts;
        }
    }

    // The frames were chosen by looking at them, both ends included: a piece begins and ends in a pose from which the short
    // cross-fade to standing (or to the seat it belongs to) is clean, and it swings between two moments of hardly any movement.
    // Left out on purpose: every stretch in which the skirt lifts (standing 236-284, the sword 36-60, 88-126 and 184-206) or
    // the hem slides up with a raised leg (on the shelf from 19 on, on the stool 64-87).
    static readonly Piece[] pieces = {
        new Piece(Idle, 54, 107, 0, 0, 0, "نظرة جانبية"),
        new Piece(Idle, 108, 190, 0, 0, 0, "تعدّل شعرها"),              // her arm is down from 188; from 197 her eyes close and at 200 her mouth opens for the puff
        new Piece(Idle, 314, 371, 0, 0, 0, "تميل برأسها"),
        new Piece(Scold, 0, 27, 15, 26, 2000, "رمشة رضا"),              // the clip of her protest begins with a pleased face
        new Piece(Heart, 0, 25, 13, 21, 2000, "ابتسامة دافئة"),
        new Piece(Shy, 0, 20, 8, 17, 1500, "احمرار مفاجئ"),
        new Piece(Shy, 180, 219, 188, 212, 2600, "ابتسامة خجولة"),
        new Piece(Joke, 0, 16, 10, 15, 1100, "غمزة"),
        new Piece(Copy, 0, 37, 30, 36, 2200, "تلتفت جانباً"),
        new Piece(Laugh, 0, 33, 18, 32, 2200, "ضحكة خفيفة"),
        // These four clips run forward to their middle and then back the same way: a short form turns round sooner.
        new Piece(Curious, 14, 178, 0, 0, 0, "فضول قصير", 58, 135),
        new Piece(Dance, 4, 187, 0, 0, 0, "تمايل قصير", 46, 147),
        new Piece(Pat, 8, 239, 0, 0, 0, "تربيت قصير", 50, 190),
        new Piece(Glad, 4, 187, 0, 0, 0, "فرحة قصيرة", 46, 147),
        new Piece(Greet, 4, 196, 0, 0, 0, "تلويحة صغيرة", 20, 146),
        new Piece(Error, 48, 186, 0, 0, 0, "زعل"),
        new Piece(Scold, 108, 146, 135, 146, 3000, "عبوس"),
        new Piece(Scold, 106, 121, 111, 120, 2200, "تشيح بوجهها"),
        new Piece(Think, 4, 29, 17, 28, 2400, "حيرة"),
        new Piece(Bored, 0, 60, 18, 46, 4000, "توشك أن تبكي"),
        new Piece(Bored, 96, 149, 0, 0, 0, "تنهيدة"),
        new Piece(Bored, 150, 239, 160, 238, 8000, "شرود على الكرسي"),
        new Piece(Sit, 0, 16, 0, 7, 3000, "راحة على الرف"),              // almost still: not for much longer than five seconds
        new Piece(Coffee, 42, 157, 0, 0, 0, "قهوة صامتة"),
        new Piece(Read, 750, 884, 752, 882, 10000, "قراءة صامتة"),
        new Piece(Read, 12, 1055, 0, 0, 0, "قراءة مسلّية", 236, 564, 667, 896),
        new Piece(Faces, 10, 104, 0, 0, 0, "تنهيدة واقفة"),
        new Piece(Faces, 104, 229, 160, 174, 4500, "تكشيرة واقفة"),
        new Piece(Faces, 229, 293, 270, 278, 0, "زهق"),
        new Piece(Faces, 293, 333, 310, 318, 5000, "على وشك البكاء واقفة"),
        new Piece(Sweets, 12, 102, 0, 0, 0, "لحظة رضا"),
        new Piece(Sweets, 102, 171, 0, 0, 0, "ضحكة مكتومة"),             // in the next frame of the film her face is another all at once
        new Piece(Sweets, 172, 237, 195, 208, 2200, "نظرة خجولة للأسفل"),
    };
    static Piece Of(int clip) { return clip > Files && clip <= Files + pieces.Length ? pieces[clip - Files - 1] : null; }

    /// <summary>The asset file a clip is played from (its own number, for the clips that are files).</summary>
    public static int Source(int clip) { Piece p = Of(clip); return p == null ? clip : p.Source; }

    public static readonly string[] Names = Named("|وقوف|عمل|تفكير|احتفال|خطأ|عتاب|قلب|سحب|ملل|نوم|استيقاظ|مشي يمين|قهوة|فراشة|جلوس|فضول|ترحيب|رقصة|مشي يسار|خجل|مزح|تربيت|مشاهدة|تشجيع|نسخ|لصق|قراءة|مرآة|ضحك|فرحة|تدريب بالسيف|رقصة النصر|وقوف هادئ|انتظار|نعاس|تعابير واقفة|تكتّف وتشيح|حزن هادئ|تعابير حلوة|متحمسة وتصفّق|تصفيق وضحك|متابعة بتوتر|يد فاضية|القوس السحري|تؤ تؤ|الجرعة|الشرايط|سقوط|الساعة الرملية|الدرع");
    static string[] Named(string files) {
        var names = new List<string>(files.Split('|'));
        if (names.Count > Files + 1) names.RemoveRange(Files + 1, names.Count - Files - 1);       // the edition without the last film
        foreach (Piece p in pieces) names.Add(p.Name);
        return names.ToArray();
    }

    public static bool IsWalk(int clip) { return clip == WalkRight || clip == WalkLeft; }

    /// <summary>The part of a clip that is played (walking clips have a run-up that is skipped). "count": the frames of its file.</summary>
    public static void Range(int clip, int count, out int first, out int end) {
        first = 0; end = count;
        Piece p = Of(clip);
        if (p != null) { end = Math.Min(p.Last + 1, count); first = Math.Min(p.First, end - 1); return; }
        if (IsWalk(clip)) { first = 41; end = Math.Min(205, count); }
        // These stand still before they begin: they start a quarter of a second before the first movement.
        else if (clip == Celebrate || clip == Heart) first = 22;
        // These two smile before the bad news or the anger reaches her face: they start where the smile is gone.
        // And both turn into a smile again: they end before it.
        else if (clip == Error) { first = 48; end = Math.Min(187, count); }
        else if (clip == Scold) { first = 104; end = Math.Min(147, count); }
        else if (clip == Pat) first = 8;
        else if (clip == Fight) end = Math.Min(238, count);
        // The reading clip opens and closes with a stray mark beside her hand: those frames are left out.
        else if (clip == Read) { first = 12; end = Math.Min(1056, count); }
        else if (clip == Cheer) end = Math.Min(160, count);      // after this the camera of the clip jumps closer and her feet leave the picture
        first = Math.Min(first, count - 1);
    }

    /// <summary>One full stride of the walking clips, in frames: after this many the pose is the same again.</summary>
    public const int StrideFrames = 109;

    /// <summary>
    /// Clips whose end does not match their beginning are not restarted when they repeat: they are played
    /// forward and then backward between two frames, so there is never a jump, for as long as they are held.
    /// (Standing, working and watching need none of this: their clips are true loops, the last frame leads into the first.)
    /// </summary>
    public static bool Swing(int clip, int count, out int from, out int to) {
        from = 0; to = 0;
        Piece p = Of(clip);
        if (p != null) { from = p.From; to = Math.Min(p.To, count - 1); return to > from; }
        switch (clip) {
            case Sleep: from = 93; to = 145; break;
            case Drag: from = 40; to = 152; break;
            case Scold: from = 135; to = 146; break;      // the pout itself, for as long as she protests (Linger)
            case Sit: from = 21; to = count - 1; break;   // on the shelf, legs swinging, for as long as she waits for an answer
            case Folded: from = 108; to = 125; break;     // looking away, arms folded; afterwards she glances at the user and lets her arms down
            case Thrilled: from = 167; to = 189; break;   // fists at her cheeks, her head on one side
            case Sorrow: from = 104; to = 150; break;     // eyes on the ground, one slow blink
            case Tense: from = 88; to = 112; break;       // her calm stand in the middle of it, for as long as she follows
            default: return false;
        }
        to = Math.Min(to, count - 1);
        return to > from;
    }

    /// <summary>The part that repeats while the clip is held (working, sleeping, being carried, dancing, watching).</summary>
    public static bool Loop(int clip, int count, out int from, out int to) {
        from = 0; to = count;
        if (clip == Read) { from = 405; to = Math.Min(791, count); return to > from; }      // the reading itself: these two frames show the same pose
        if (clip == Sleep) { from = 73; to = Math.Min(151, count); return true; }
        if (clip == Dance) { from = 40; to = Math.Min(152, count); return true; }      // the dancing itself, without the standing at both ends
        return clip == Drag || clip == Watch || clip == Work || clip == Quiet || clip == Hourglass;
    }

    /// <summary>True for a clip that can go on for as long as it is held, by swinging or by repeating a part.</summary>
    public static bool CanHold(int clip) { int from, to; return Swing(clip, int.MaxValue, out from, out to) || Loop(clip, int.MaxValue, out from, out to); }

    /// <summary>How long (ms) a clip lasts when nobody says otherwise. 0: just once through.</summary>
    public static int Linger(int clip) { Piece p = Of(clip); return p == null ? clip == Scold ? 3800 : 0 : p.Linger; }

    /// <summary>
    /// Standing begins at one of these frames, so that what she does while she stands is not always the same: arms down,
    /// eyes open, mouth closed, the same pose in all of them. After 0 she looks aside and tucks her hair back, after 302 and
    /// 372 she tilts her head, after 424 she stands still for a while first.
    /// </summary>
    public static readonly int[] StandFrom = { 0, 302, 372, 424 };
    /// <summary>Between two things she does, she stands at least this long (ms), wherever the clip began.</summary>
    public const int StandMs = 6000;

    /// <summary>Standing passes these frames in a calm pose: moments to decide what to do next, besides the end of its loop.</summary>
    // The first is the end of tucking her hair back, arm down and mouth closed: ten frames later her mouth opens for the puff,
    // and a cut there shows the beginning of it. None earlier: between two things she does, she stands a while.
    static readonly int[] idleCalm = { 190, 300, 372 };
    public static int CalmPassed(int frame) { int n = 0; foreach (int c in idleCalm) if (frame >= c) n++; return n; }

    /// <summary>
    /// The long loops (watching, working) are left as soon as their reason ends. Shown for no lasting reason
    /// (a step of one of her stories) they last this many frames; 0: the clip is simply played to its end.
    /// </summary>
    public static int Unheld(int clip) { return clip == Watch || clip == Hourglass ? 240 : clip == Work ? 480 : 0; }      // the hourglass: the player is alive again, her waiting is over at once

    /// <summary>How many frames a clip shows when nothing holds it (as a step of one of her stories).</summary>
    public static int Shown(int clip, int count) { return Shown(clip, count, 0); }
    /// <summary>The same when it is held for "holdMs" from its beginning (0: as long as it lasts by itself).</summary>
    public static int Shown(int clip, int count, int holdMs) { return Played(clip, count, holdMs).Count; }

    /// <summary>
    /// The frames a clip shows, in order, by the same rules as Azusa.Playhead: held, it swings or repeats its part;
    /// when the time is over it plays on to its end from where it is.
    /// </summary>
    public static List<int> Played(int clip, int count, int holdMs) {
        var frames = new List<int>();
        int first, end, low, high, from, to, way = 1, brief = Unheld(clip);
        Range(clip, count, out first, out end);
        bool swings = Swing(clip, count, out low, out high), loops = Loop(clip, count, out from, out to);
        if (!swings && !loops) holdMs = 0; else if (holdMs <= 0) holdMs = Linger(clip);
        for (int f = first; f < end;) {
            bool holds = frames.Count * 1000L / Clip.Fps < holdMs;
            if (brief > 0 && !holds && (holdMs > 0 || frames.Count >= brief)) break;
            if (!holds) way = 1;
            frames.Add(f); f += way;
            if (holds && swings) { if (f > high) { f = high - 1; way = -1; } else if (way < 0 && f < low) { f = low + 1; way = 1; } }
            else if (holds && loops && f >= to) f = from;
            if (!holds) { int skip = Skip(clip, f, holdMs > 0); if (skip >= 0) f = skip; }
        }
        return frames;
    }

    /// <summary>
    /// The reading clip has a beginning (glasses on, book out), a middle that repeats and an end (book and
    /// glasses away). When nothing holds her over the book the middle is left out: at "frame" she goes on at
    /// the frame returned, or -1 to play on. "released": she was held over it and no longer is.
    /// The short movements have their cuts here too (none of those that can be held has one).
    /// </summary>
    public static int Skip(int clip, int frame, bool released) {
        Piece p = Of(clip);
        if (p != null) {
            for (int i = 0; i + 1 < p.Cuts.Length; i += 2) if (frame > p.Cuts[i] && frame < p.Cuts[i + 1]) return p.Cuts[i + 1];
            return -1;
        }
        if (clip != Read) return -1;
        if (released) return frame < 100 ? 1000 : frame < 880 ? 880 : -1;      // before the book is out only the glasses come off again
        return frame >= 240 && frame < 880 ? 880 : -1;
    }
}
