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
        // The first and last half second of the popcorn clip were drawn in another style (a join made for looping): they are left out.
        else if (clip == Watch) { first = 12; end = Math.Min(212, count); }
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
            case Watch: from = 36; to = 204; break;       // two calm moments; between them she never changes her look
            case Read: from = 26; to = 234; break;        // over her book beside a reader: the two calmest frames of the clip
            case Sit: from = 21; to = count - 1; break;   // on the shelf, legs swinging, for as long as she waits for an answer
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
