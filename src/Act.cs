using System;
using System.Globalization;

/// <summary>The clips, by what they show. The numbers are the asset file names.</summary>
static class Act {
    public const int Idle = 1, Work = 2, Think = 3, Celebrate = 4, Error = 5, Scold = 6, Heart = 7, Drag = 8,
        Bored = 9, Sleep = 10, Wake = 11, WalkRight = 12, Coffee = 13, Butterfly = 14, Sit = 15, Curious = 16,
        Greet = 17, Dance = 18, WalkLeft = 19, Shy = 20, Joke = 21, Pat = 22, Watch = 23, Cheer = 24,
        Copy = 25, Paste = 26, Read = 27, Mirror = 28, Laugh = 29, Glad = 30, Fight = 31, Victory = 32;
    public const int Count = 32;
    public static readonly string[] Names = ("|وقوف|عمل|تفكير|احتفال|خطأ|عتاب|قلب|سحب|ملل|نوم|استيقاظ|مشي يمين|قهوة|فراشة|جلوس|فضول|ترحيب|رقصة|مشي يسار|خجل|مزح|تربيت|مشاهدة|تشجيع|نسخ|لصق|قراءة|مرآة|ضحك|فرحة|تدريب بالسيف|رقصة النصر").Split('|');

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
        switch (clip) {
            case Sleep: from = 93; to = 145; break;
            case Drag: from = 40; to = 152; break;
            case Sit: from = 21; to = count - 1; break;   // on the shelf, legs swinging, for as long as she waits for an answer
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
        return clip == Drag || clip == Watch || clip == Work;
    }

    /// <summary>Standing passes these frames in a calm pose: moments to decide what to do next, besides the end of its loop.</summary>
    static readonly int[] idleCalm = { 204, 300, 372 };       // none earlier: between two things she does, she stands a while
    public static int CalmPassed(int frame) { int n = 0; foreach (int c in idleCalm) if (frame >= c) n++; return n; }

    /// <summary>
    /// The long loops (watching, working) are left as soon as their reason ends. Shown for no lasting reason
    /// (a step of one of her stories) they last this many frames; 0: the clip is simply played to its end.
    /// </summary>
    public static int Unheld(int clip) { return clip == Watch ? 240 : clip == Work ? 480 : 0; }

    /// <summary>How many frames a clip shows when nothing holds it (as a step of one of her stories).</summary>
    public static int Shown(int clip, int count) {
        int first, end, f, n = 0;
        Range(clip, count, out first, out end);
        int brief = Unheld(clip);
        if (brief > 0) return Math.Min(brief, end - first);
        for (f = first; f < end; f++, n++) { int skip = Skip(clip, f, false); if (skip >= 0) f = skip; }
        return n;
    }

    /// <summary>
    /// The reading clip has a beginning (glasses on, book out), a middle that repeats and an end (book and
    /// glasses away). When nothing holds her over the book the middle is left out: at "frame" she goes on at
    /// the frame returned, or -1 to play on. "released": she was held over it and no longer is.
    /// </summary>
    public static int Skip(int clip, int frame, bool released) {
        if (clip != Read) return -1;
        if (released) return frame < 100 ? 1000 : frame < 880 ? 880 : -1;      // before the book is out only the glasses come off again
        return frame >= 240 && frame < 880 ? 880 : -1;
    }
}
