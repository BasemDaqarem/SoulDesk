using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

/// <summary>
/// The long trial: with AZUSA_TRIAL=folder she is put through her interactions by a script and every
/// result is checked. The real window, player, input code and helper files are used; only the mouse,
/// the keyboard rhythm, the idle time and the device events are scripted, so the user's own mouse is
/// never moved and their settings are not changed. CLAUDE_CONFIG_DIR and CODEX_HOME must point at
/// empty test folders (with "projects\trial" inside the first), so that the helpers are scripted too.
/// The result is written to trial.txt in the folder, one line per check.
/// </summary>
sealed partial class Azusa {
    readonly string trialDir = Environment.GetEnvironmentVariable("AZUSA_TRIAL");
    IEnumerator<int> trial;
    long trialDue, trialLog;
    int trialIdle = -1, trialThing, trialPower, trialChecks, trialFails;
    bool trialScreen, trialTyping, trialLow;
    int trialState = Native.ScreenFull;     // what Windows would say about the screen while trialScreen is set
    string trialFront;                      // the program in front then (null: unknown)
    uint trialSeq, trialClipIdle; int trialKind;    // the pretended clipboard: its change counter, what it holds, how long nobody touched anything

    /// <summary>One of the watched keys goes down and up, through the same door the keyboard hook uses.</summary>
    void Keys(int key, int with) { long t = clock.ElapsedMilliseconds; clipWatch.KeyEvent(true, key, with, t); clipWatch.KeyEvent(false, key, with, t); }
    void Changed(int kind) { trialKind = kind; trialSeq++; clipWatch.Look(clock.ElapsedMilliseconds); }
    void ClipFresh() {
        nextStory = nextAnyClipLine = burstUntil = nextBurstLine = 0; storyAt = -1;
        Array.Clear(nextClipLine, 0, nextClipLine.Length); Array.Clear(clipTimes, 0, clipTimes.Length);
        bubble.Dismiss();
    }
    string said, trialSession;
    static readonly DateTime trialTime = new DateTime(2026, 1, 5, 14, 0, 0);        // her clock during the trial: an afternoon, whenever it is run
    Point hand;                                     // the scripted pointer, in screen pixels
    readonly StringBuilder trialReport = new StringBuilder();

    /// <summary>
    /// For the checks: orders of events around a locked computer and a busy hand, sent through the real TakeEvents and HeldBack of
    /// an instance that is never shown. "looks" is one entry per look: L lock, U unlock, + charger in, - charger out, f network
    /// gone, n network back, h headphones, d task finished, H in the hand, R let go. Returns what was told otherwise than expected.
    /// </summary>
    internal static List<string> TryHeld(string dir) {
        string before = Environment.GetEnvironmentVariable("AZUSA_TRIAL"), called = Tongue.Renamed ? Tongue.Name : null; bool english = Tongue.English;
        Environment.SetEnvironmentVariable("AZUSA_TRIAL", dir);
        var wrong = new List<string>();
        try {
            using (var her = new Azusa()) {
                her.settings.Frozen = true; her.link = false; her.events = her.evGame = her.evClip = her.evDevice = true;
                foreach (string[] row in new[] {
                    new[] { "L + -U", "hello,-" }, new[] { "L - +U", "hello,+" }, new[] { "L + U", "hello,+" }, new[] { "L f nU", "hello,n" }, new[] { "L n fU", "hello,f" }, new[] { "L f n U", "hello,n" },
                    new[] { "L h U", "hello,h" }, new[] { "L h + U", "hello,+,h|hello,h,+|hello,+h" }, new[] { "L hU", "hello,h" }, new[] { "L U", "hello" }, new[] { "H d R", "d" }, new[] { "H + - R", "-" }, new[] { "H f n R", "n" }, new[] { "+", "+" }, new[] { "f", "f" } }) {
                    her.heldEvt = her.heldPower = her.heldThing = 0; her.heldAsk = her.locked = her.dragging = her.answering = her.hiddenByQuiet = false;
                    var told = new List<string>(); long now = 1000; int busy = 0;
                    var looks = new List<string>(row[0].Split(' ')); for (int i = 0; i < 14; i++) looks.Add("");
                    foreach (string look in looks) {
                        now += 450; int task = 0;
                        foreach (char c in look) switch (c) {
                            case 'L': her.sessionEvent = 1; break; case 'U': her.sessionEvent = 2; break;
                            case '+': her.trialPower = Ambient.Plugged; break; case '-': her.trialPower = Ambient.Unplugged; break;
                            case 'f': her.trialThing = Happenings.Offline; break; case 'n': her.trialThing = Happenings.Online; break; case 'h': her.trialThing = Happenings.Headphones; break;
                            case 'd': task = Agents.Finished; break; case 'H': her.dragging = true; break; case 'R': her.dragging = false; break;
                        }
                        her.answering = busy > 0; if (busy > 0) busy--;
                        int evt, power, session, thing; ClipWatch.News news;
                        her.TakeEvents(now, out evt, out power, out session, out thing, out news);
                        if (task != 0) evt = task;
                        if (her.HeldBack(ref evt, ref power, ref thing, session, 0)) continue;
                        string said = (session == 2 ? "hello" : "") + (evt == Agents.Finished ? "d" : "") + (power == Ambient.Plugged ? "+" : power == Ambient.Unplugged ? "-" : "") + (thing == Happenings.Offline ? "f" : thing == Happenings.Online ? "n" : thing == Happenings.Headphones ? "h" : "");
                        if (said != "") { told.Add(said); busy = 3; }
                    }
                    string all = string.Join(",", told.ToArray());
                    if (Array.IndexOf(row[1].Split('|'), all) < 0) wrong.Add("[" + row[0] + "] told " + all + " instead of " + row[1]);
                }
                her.Shutdown();
            }
        } finally { Environment.SetEnvironmentVariable("AZUSA_TRIAL", before); Tongue.English = english; Tongue.Call(called); }
        return wrong;
    }

    // Windows wakes a waiting program only every 15.6 ms unless some program asks for finer steps (a browser playing a film
    // does). Without one, the trial's "16 ms" between two moves of the hand were 24 on average, and its throws and sweeps came
    // out slower than written: steps failed on one day and passed on another. The trial asks for 1 ms itself; she does not.
    [System.Runtime.InteropServices.DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);

    void StartTrial() {
        if (trialDir == null) return;
        timeBeginPeriod(1);
        string log = Path.Combine(dir, "azusa.log");
        trialLog = File.Exists(log) ? new FileInfo(log).Length : 0;
        trial = Trial().GetEnumerator();
        trialDue = clock.ElapsedMilliseconds + 300;
    }

    void RunTrial(long now) {
        if (trial == null || now < trialDue) return;
        try {
            if (trial.MoveNext()) { trialDue = now + trial.Current; return; }
        } catch (Exception error) { Expect("the trial ran to its end: " + error, false); }
        string log = Path.Combine(dir, "azusa.log");
        Expect("nothing was written to the error log", (File.Exists(log) ? new FileInfo(log).Length : 0) == trialLog);
        using (Process me = Process.GetCurrentProcess())
            trialReport.AppendLine(string.Format("{0} checks, {1} failed, {2} s, {3} MB in use", trialChecks, trialFails, now / 1000, me.WorkingSet64 >> 20));
        File.WriteAllText(Path.Combine(trialDir, "trial.txt"), trialReport.ToString());
        trial = null;
        Close();
    }

    void Expect(string what, bool ok) {
        trialChecks++;
        if (!ok) trialFails++;
        trialReport.AppendLine((ok ? "PASS  " : "FAIL  ") + what + (ok ? "" : "   [clip=" + clip + " said=" + said + " down=" + down + " carry=" + carry + " busy=" + agents.Busy +
            " asleep=" + asleep + " at=" + Left + "," + Top + " t=" + clock.ElapsedMilliseconds + "]"));
    }

    IEnumerable<int> Wait(string what, Func<bool> done, int maxMs) {
        long end = clock.ElapsedMilliseconds + maxMs;
        while (!done() && clock.ElapsedMilliseconds < end) yield return 50;
        Expect(what, done());
    }

    IEnumerable<int> Stay(string what, Func<bool> holds, int ms) {
        long end = clock.ElapsedMilliseconds + ms;
        bool ok = true;
        while (ok && clock.ElapsedMilliseconds < end) { ok = holds(); if (ok) yield return 100; }
        Expect(what, ok);
    }

    /// <summary>The clip on screen is one that her table of answers gives for this, by the feeling it was chosen by.</summary>
    bool Fits(int on) { return In(Mind.Pool(on, mind.Taken, mind.Personality == Mind.Timid || mind.Personality == Mind.Caring)); }
    /// <summary>A finished task was answered as it should be: by the table, or by the dance and the bow of every fifth and third.</summary>
    bool Pleased { get { return Fits(Mind.On.Done) || (mind.Taken <= Mind.Side.Calm && In(Act.Victory, Act.Dance, Act.Glad, Act.GladBrief, Act.Cheer)); } }
    bool In(params int[] set) { return Array.IndexOf(set, clip) >= 0; }
    /// <summary>The clips she played were the story's steps, in order (a walk is left out where there is no room).</summary>
    bool ToldInOrder(Scene s) {
        int n = 0;
        foreach (Step step in s.Steps) {
            bool walk = step.Clip == Scenes.Walk;
            if (n < sceneTrace.Count && (walk ? Act.IsWalk(sceneTrace[n]) : sceneTrace[n] == step.Clip)) n++;
            else if (!walk) return false;
        }
        return n == sceneTrace.Count;
    }
    bool Drawn(int k) { return painted >= 0 && painted >> 16 == k; }
    bool Inside() { Rectangle a = Reach(Screen.FromRectangle(Bounds).WorkingArea, Width, Height); return Left >= a.Left && Top >= a.Top && Right <= a.Right && Bottom <= a.Bottom; }
    void Section(string name) { trialReport.AppendLine().AppendLine("== " + name); }

    void Grab(Zone zone) {
        int y = zone == Zone.Head ? top + 6 : zone == Zone.Legs ? Height - 12 : (top + Height) / 2;
        hand = new Point(Left + Width / 2, Top + y);
        Press(new Point(Width / 2, y), hand);
    }
    void Pull(int dx, int dy) { hand.Offset(dx, dy); Drag(hand); }
    void TapOn(Zone zone, int times) { for (int i = 0; i < times; i++) { Grab(zone); Release(); } }
    void Centre() { Rectangle a = Screen.FromRectangle(Bounds).WorkingArea; Location = new Point(a.Left + (a.Width - Width) / 2, a.Top + (a.Height - Height) / 2); }

    void Entry(string body) { File.AppendAllText(trialSession, "{\"parentUuid\":\"x\",\"isSidechain\":false," + body + "\n"); }
    const string UserEntry = "\"type\":\"user\",\"message\":{}}";
    const string EndEntry = "\"message\":{\"content\":[],\"stop_reason\":\"end_turn\"},\"type\":\"assistant\"}";
    const string ErrorEntry = "\"isApiErrorMessage\":true,\"type\":\"assistant\"}";
    const string LimitEntry = "\"error\":\"rate_limit\",\"isApiErrorMessage\":true,\"type\":\"assistant\"}";
    const string StopEntry = "\"type\":\"user\",\"message\":{\"role\":\"user\",\"content\":[{\"type\":\"text\",\"text\":\"[Request interrupted by user]\"}]}}";

    static readonly string[] pulls = { "a slow level pull", "a long pull with a sinking hand", "a long pull with a rising hand", "a pull that starts on a slight slant and then goes level", "a turn round in the middle",
        "a pull right after a step of a story", "a pull right after a sad step of a story, from her stool", "a pull right after a stroke", "a pull right after two taps", "a pull that starts too steep and then goes level" };
    /// <summary>The moves of one pull to the right; to the left they are mirrored.</summary>
    static Point PullMove(int kind, int i) {
        switch (kind) {
            case 0: return new Point(i % 3 == 2 ? 0 : 3, 0);
            case 1: return new Point(8, i % 2 == 0 ? 5 : 0);
            case 2: return new Point(8, i % 2 == 0 ? -5 : 0);
            case 3: return i < 10 ? new Point(5, 2) : new Point(6, 0);
            case 4: return new Point(i < 45 ? 6 : -6, i % 5 == 0 ? 1 : 0);
            case 9: return i < 12 ? new Point(3, -4) : new Point(9, 0);
            default: return new Point(6, i % 4 == 0 ? 1 : 0);
        }
    }

    /// <summary>
    /// Led to the right and to the left with the same movements, mirrored: both ways she walks, she is not lifted, and she
    /// comes equally far. Also straight out of the clips of a story and of an answer, whichever they are.
    /// </summary>
    IEnumerable<int> BothWays(Rectangle area) {
        for (int kind = 0; kind < pulls.Length; kind++) {
            int[] went = new int[2], floated = new int[2]; bool[] walked = new bool[2]; string shown = "";
            for (int side = 0; side < 2; side++) {
                int way = side == 0 ? 1 : -1; string words;
                Play(Act.Idle, null); mind.Settle(); mind.Put(Mind.Bond, 20);
                Location = new Point(way > 0 ? area.Left + 60 : area.Right - Width - 60, area.Top + (area.Height - Height) / 2); yield return 150;
                if (kind == 5) Play(SceneStart(Scenes.Find("calm_breeze"), clock.ElapsedMilliseconds, out words), null);
                else if (kind == 6) { mind.Put(Mind.Joy, 14); Play(SceneStart(Scenes.Find("blue_sigh"), clock.ElapsedMilliseconds, out words), null); }
                else if (kind == 7) Answer(mind.Stroke(clock.ElapsedMilliseconds), "stroke");
                else if (kind == 8) { mind.Put(Mind.Joy, 14); TapOn(Zone.Body, 2); yield return TapMs + 60; }
                if (kind >= 5 && kind <= 8) yield return 600;
                shown = Act.Names[clip];
                int x0 = Left; Grab(Zone.Body);
                for (int i = 0; i < 90; i++) {
                    Point move = PullMove(kind, i); Pull(way * move.X, move.Y);
                    if (dragging && carry == Carry.Float) floated[side]++;
                    yield return 16;
                }
                int toward = kind == 4 ? -way : way;
                walked[side] = carry == Carry.Walk && clip == (toward > 0 ? Act.WalkRight : Act.WalkLeft);
                went[side] = Math.Abs(Left - x0);
                Release(); yield return 100;
                walked[side] &= (clip == Act.Idle || (mind.Taking >= Mind.Side.Low && In(Act.Quiet, Act.Folded, Act.Sorrow))) && scene == null;       // sad, and with a word about it, she does not smile
            }
            string numbers = " (moves in the air: right " + floated[0] + ", left " + floated[1] + "; went right " + went[0] + ", left " + went[1] + (kind >= 5 && kind <= 8 ? "; out of " + shown : "") + ")";
            bool steep = kind == 9;
            Expect(pulls[kind] + ": she walks to the right" + numbers, walked[0] && (steep || floated[0] == 0));
            Expect(pulls[kind] + ": she walks to the left", walked[1] && (steep || floated[1] == 0));
            // On a slant she is lifted first and set down after a fifth of a second, a matter of time: a few moves more or less.
            Expect(pulls[kind] + ": the same both ways", steep ? Math.Abs(floated[0] - floated[1]) <= 6 : went[0] == went[1]);
        }
        mind.Settle(); mind.Put(Mind.Bond, 20); said = null;
        Play(Act.Idle, null); yield return 300;
    }

    // ------------------------------------------------------------ a hand as it really moves

    /// <summary>
    /// One sweep of a hand: it starts gently, is fastest in the middle and draws an arc (a wrist turns, it does not slide).
    /// "far": pixels to the side; "arc": how far it strays up in the middle; "slant": where it ends, up or down; "stop": the
    /// share of the way after which it ends. By the clock, so a slow step of the trial does not change the speed.
    /// </summary>
    IEnumerable<int> Sweep(double far, double arc, double slant, int ms, double stop) {
        long from = clock.ElapsedMilliseconds; Point at = hand;
        for (;;) {
            double t = Math.Min(1, (clock.ElapsedMilliseconds - from) / (double)ms), s = t * t * t * (10 - 15 * t + 6 * t * t);
            if (s > stop) { t = 1; s = stop; }
            Rectangle all = Screen.FromRectangle(Bounds).Bounds;        // a pointer cannot leave the screen
            var next = new Point(Math.Max(all.Left, Math.Min(all.Right - 1, at.X + (int)Math.Round(far * s))), Math.Max(all.Top, Math.Min(all.Bottom - 1, at.Y + (int)Math.Round(slant * s - arc * Math.Sin(Math.PI * s)))));
            if (next != hand) { hand = next; Drag(hand); }
            if (t >= 1 || !down) yield break;
            yield return 8;
        }
    }

    /// <summary>The empty part of the picture on screen beside her figure, on the side she goes to (pixels). Measured, not taken from Room.</summary>
    int Margin(int way) {
        for (int i = 0; i < Width; i++) {
            int x = way > 0 ? Width - 1 - i : i;
            for (int y = 0; y < Height; y += 2) if (current[(y * Width + x) * 4 + 3] > 60) return i;
        }
        return Width;
    }

    void Afresh() { Play(Act.Idle, null); mind.Settle(); mind.Put(Mind.Bond, 20); Centre(); said = null; }

    /// <summary>Quick sweeps to and fro that are not perfectly level.</summary>
    IEnumerable<int> Sweeps(Rectangle area) {
        Section("swept to and fro like by a real hand");
        foreach (int ms in new[] { 220, 350, 600 }) foreach (int slant in new[] { 0, 60, -60, 130, -130 }) foreach (int way in new[] { 1, -1 }) {
            Play(Act.Idle, null); mind.Settle(); mind.Put(Mind.Bond, 20); Centre(); yield return 60;
            int air = 0, moves = 0; double far = area.Width * .22;
            Grab(Zone.Body);
            for (int turn = 0; turn < 3; turn++)
                foreach (int w in Sweep((turn % 2 == 0 ? way : -way) * far, 40, turn % 2 == 0 ? slant : -slant, ms, 1)) { moves++; if (dragging && carry == Carry.Float) air++; yield return w; }
            Expect("swept to and fro in " + ms + " ms with a slant of " + slant + " px, first to the " + (way > 0 ? "right" : "left") + ": she walks all the way (" + air + " of " + moves + " moves in the air)", air == 0 && down);
            yield return 120; Release(); yield return 40; gliding = false;
        }
        // The first pixels go steeply up, as they do when a hand sets off: she is lifted, and comes down to walk as soon as the hand goes sideways.
        foreach (double slope in new[] { .2, .4, .6 }) foreach (int way in new[] { 1, -1 }) {
            Afresh(); yield return 60;
            int air = 0, moves = 0; double far = area.Width * .2;
            Grab(Zone.Body); for (int i = 0; i < 4; i++) { Pull(way, -9); yield return 16; }
            bool lifted = carry == Carry.Float;
            for (int turn = 0; turn < 3; turn++)
                foreach (int w in Sweep((turn % 2 == 0 ? way : -way) * far, 20, (turn % 2 == 0 ? -slope : slope) * far, 400, 1)) { moves++; if (carry == Carry.Float) air++; yield return w; }
            Expect("a steep start and then sideways at a slope of " + slope + ": she comes down and walks (" + air + " of " + moves + " moves in the air)", lifted && carry == Carry.Walk && air < moves * .4);
            yield return 120; Release(); yield return 40; gliding = false;
        }
        Afresh(); yield return 200;
    }

    /// <summary>Throws from the middle of the screen, and blows against its edges.</summary>
    IEnumerable<int> Throws(Rectangle area) {
        Section("thrown and swung into the edge");
        Rectangle reach = Reach(area, Width, Height);
        // Thrown from the middle: let go while the hand is fast. She must reach the edge herself, be hurt, and come back a good way.
        foreach (double speed in new[] { 1.8, 2.6, 4 }) foreach (int way in new[] { 1, -1 }) foreach (bool lifted in new[] { false, true }) {
            Play(Act.Idle, null); mind.Settle(); mind.Put(Mind.Bond, 20); Centre(); yield return 60; said = null;
            Grab(Zone.Body); if (lifted) { Pull(0, -DragStart - 60); yield return 16; }
            double far = area.Width * .3; int ms = (int)(far * 1.875 / (speed * Math.Max(1, Sized)));       // the fastest moment of such a sweep is 1.875 times its average
            foreach (int w in Sweep(way * far, 25, -40, ms, .6)) yield return w;
            Release(); bool flew = gliding; int least = int.MaxValue, back = 0, empty = int.MaxValue;
            for (long until = clock.ElapsedMilliseconds + 6000; gliding && clock.ElapsedMilliseconds < until;) {
                int gap = way > 0 ? reach.Right - Right : Left - reach.Left; if (gap < least) { least = gap; empty = Margin(way) - (reach.Right - area.Right); } if (Math.Sign(velocityX) == -way) back = Math.Max(back, gap); yield return 10;      // she may be at the edge between two looks: that she turned round there is what counts
            }
            Expect("thrown to the " + (way > 0 ? "right" : "left") + " at " + speed + (lifted ? " out of the air" : " out of the walk") + ": she flies, hits the edge herself and is flung back (nearest " + least + ", back " + back + " px, " + empty + " px between her figure and the edge, " + said + ")",
                flew && least <= 30 && Math.Abs(empty) <= Width * .1 && back >= (speed < 2 ? 40 : 150) && (speed < 2 || said == "bumped") && Inside());      // a touch of the edge at the very end of a slide does not hurt
        }
        // Shaken first and then flung: she flies all the same, and is dizzy afterwards.
        Play(Act.Idle, null); mind.Settle(); mind.Put(Mind.Bond, 20); Centre(); yield return 60; said = null; Grab(Zone.Body);
        Pull(DragStart + 4, 0);
        for (int i = 0; i < 24; i++) { Pull(i / 2 % 2 == 0 ? 30 : -30, 0); yield return 16; }
        bool shaken = roughLevel > 0; foreach (int w in Sweep(-area.Width * .3, 25, -30, 330, .6)) yield return w;
        Release(); Expect("swung about and then flung: she flies all the same", shaken && gliding);
        foreach (int w in Wait("... and is dizzy or cross when she comes to rest", () => !gliding && In(Act.Scold, Act.Error), 6000)) yield return w;
        // A throw that begins level and ends upwards: let go of just as she is lifted.
        Afresh(); yield return 60; Grab(Zone.Body);
        for (int i = 0; i < 10; i++) { Pull(34, -3); yield return 16; }
        Pull(8, -Height / 6); bool up = carry == Carry.Float; Release();
        Expect("flung upwards out of a level pull: she flies", up && gliding && velocityY < 0); yield return 100; gliding = false;
        // Swung into the edge, held by the side that goes first: the pointer is stopped by the screen before she is.
        foreach (int way in new[] { 1, -1 }) foreach (double held in new[] { 0, .27 }) {
            Afresh(); yield return 60;
            int y = (top + Height) / 2, x = (int)(Width * (.5 + way * held)); hand = new Point(Left + x, Top + y); Press(new Point(x, y), hand);
            foreach (int w in Sweep(way * area.Width * .62, 20, -20, 420, 1)) yield return w;
            foreach (int w in Wait("swung into the " + (way > 0 ? "right" : "left") + " edge, held " + (held > 0 ? "by her outer side" : "in the middle") + ": she hits it, says that she slipped, and flies back", () => !down && gliding && said == "slipped" && Math.Sign(velocityX) == -way, 400)) yield return w;
            Release(); yield return 60; gliding = false;
        }
        // Brought there quickly, but braked: she is set down, not hurt.
        foreach (int way in new[] { 1, -1 }) {
            Afresh(); yield return 60; Location = new Point(way > 0 ? reach.Right - Width - 900 : reach.Left + 900, Top); Grab(Zone.Body);
            foreach (int w in Sweep(way * (900 + DragStart + 20), 15, 10, 520, 1)) yield return w;
            yield return 150; bool still = down && !gliding; Release();
            Expect("brought quickly to the edge by a hand that brakes: she stays in it (" + (way > 0 ? "right" : "left") + ")", still && !gliding && said != "bumped" && said != "slipped");
        }
        // The same, held by her outer side, until the pointer itself stands at the end of the screen, and let go of at once.
        foreach (int way in new[] { 1, -1 }) {
            Afresh(); yield return 60; Rectangle all = Screen.FromRectangle(Bounds).Bounds;
            int y = (top + Height) / 2, x = (int)(Width * (.5 + way * .3)); hand = new Point(Left + x, Top + y); Press(new Point(x, y), hand);
            foreach (int w in Sweep(way > 0 ? all.Right + 2 - hand.X : all.Left - 3 - hand.X, 15, 10, 520, 1)) yield return w;
            yield return 120; Release();
            Expect("the pointer brakes at the very end of the screen: she is set down, not thrown (" + (way > 0 ? "right" : "left") + ")", !gliding && said != "bumped" && said != "slipped");
        }
        // Brought to the edge as one puts something down there: she stays.
        foreach (int way in new[] { 1, -1 }) {
            Play(Act.Idle, null); mind.Settle(); mind.Put(Mind.Bond, 20); Centre(); yield return 60; said = null; Grab(Zone.Body);
            foreach (int w in Sweep(way * (area.Width / 2.0 - Width * .32 + 10), 30, 20, 900, 1)) yield return w;
            yield return 150; bool stayed = down; Release(); yield return 100;
            Expect("carried to the edge and set down there: she stays (" + (way > 0 ? "right" : "left") + ")", stayed && !gliding && said != "bumped" && said != "slipped");
            // Then she stretches out her arms: she moves in just as far as she needs.
            Play(Act.Heart, null); yield return 900; int side = (int)(Width * Room(Act.Heart));
            Expect("at the edge she makes room for her arms", Left >= area.Left - side && Right <= area.Right + side);
        }
        Play(Act.Idle, null); mind.Settle(); mind.Put(Mind.Bond, 20); said = null; Centre(); yield return 200;
    }

    IEnumerable<int> Carrying(Rectangle area) {
        // ------------------------------------------------------------ being led and carried
        Section("leading and carrying");
        Centre();
        int x0 = Left, y0 = Top;
        Grab(Zone.Body);
        for (int i = 1; i <= 40; i++) { Pull(5, (i % 3) - 1); yield return 16; }
        Expect("a level pull to the right: she walks right", carry == Carry.Walk && clip == Act.WalkRight);
        Expect("she follows the hand and stays on her line", Left - x0 >= 150 && Left - x0 <= 200 && Top == y0);
        Expect("her stride matches the distance (no sliding)", Math.Abs(walkPhase * Height / 68.0 - (Left - x0)) < 14);
        foreach (int w in Wait("the walking clip is what is drawn", () => Drawn(Act.WalkRight), 1500)) yield return w;
        for (int i = 0; i < 20; i++) { Pull(-5, 0); yield return 16; }
        Expect("pulling back: she turns and walks left", carry == Carry.Walk && clip == Act.WalkLeft);
        yield return 750;
        Expect("the hand rests: she stands instead of freezing mid-step", clip == Act.Idle && down);
        for (int i = 0; i < 10; i++) { Pull(6, 0); yield return 16; }
        Expect("the hand moves on: she walks again", clip == Act.WalkRight);
        int yLed = Top;
        Pull(0, -120);
        Expect("pulled up from the ground: she floats", carry == Carry.Float && clip == Act.Drag);
        Pull(0, -30);
        Expect("in the air she follows the hand up and down", Top == yLed - 30);
        for (int i = 0; i < 34; i++) { Pull(8, 0); yield return 16; }
        Expect("lifted out of a walk and carried along sideways: she floats on, she is not set down to walk", carry == Carry.Float && clip == Act.Drag && Top == yLed - 30);
        for (int i = 0; i < 34; i++) { Pull(-8, 0); yield return 16; }
        Expect("and back the other way: still in the air", carry == Carry.Float && clip == Act.Drag);
        yield return 400; Release();
        Expect("let go of with a still hand: she is put down where she is, not thrown", !down && !dragging && !gliding && Top == yLed - 30);
        // Picked up straight away, held for a moment and then carried to the side.
        Centre(); yield return 100;
        Grab(Zone.Body); Pull(0, -DragStart - 40);
        Expect("picked up: she floats", carry == Carry.Float && clip == Act.Drag);
        yield return 900;
        for (int i = 0; i < 40; i++) { Pull(i < 20 ? 8 : -8, 0); yield return 16; }
        Expect("held in the air and moved to the right and to the left: she floats on", carry == Carry.Float && clip == Act.Drag);
        yield return 400; Release(); yield return 300; Play(Act.Idle, null);

        Location = new Point(area.Right - Width - 60, area.Top + (area.Height - Height) / 2);
        yield return 100;
        Grab(Zone.Body);
        for (int i = 0; i < 40; i++) { Pull(6, 0); yield return 16; }
        Expect("led against the screen edge: she herself stops at it, not the empty part of her window", Right == Reach(area, Width, Height).Right);
        Expect("and does not walk on the spot there", walkPhase * Height / 68.0 <= 70 + Width * SideRoom);
        yield return 700;
        Expect("she stands at the edge while the hand pushes on", clip == Act.Idle);
        for (int i = 0; i < 10; i++) { Pull(-6, 0); yield return 16; }
        Expect("turning back from the edge moves her at once", clip == Act.WalkLeft && Right <= Reach(area, Width, Height).Right - 40);
        Release();

        // A long walk with a hand that drifts: she goes on walking, however far the drift adds up.
        Location = new Point(area.Left + 40, area.Bottom - Height); yield return 100;
        Grab(Zone.Body); Pull(DragStart + 4, 0);
        for (int i = 0; i < 60; i++) { Pull(12, i % 4 == 0 ? 0 : 3); yield return 16; }
        Expect("led a long way by a drifting hand: she still walks, she is not lifted", carry == Carry.Walk && Act.IsWalk(clip));
        Pull(0, -Height / 4);
        Expect("pulled straight up from the walk: now she is lifted", carry == Carry.Float && clip == Act.Drag);
        Release(); yield return 600; Play(Act.Idle, null);
        // The same to the left, the hand sinking steadily in small moves (two down for every three along).
        Location = new Point(area.Right - Width - 40, area.Bottom - Height); yield return 100;
        Grab(Zone.Body); Pull(-DragStart - 4, 0);
        for (int i = 0; i < 150; i++) { Pull(i % 2 == 0 ? -3 : 0, i % 2 == 0 ? 0 : 2); yield return 8; }
        Expect("led to the left by a hand that sinks all the way: she still walks", carry == Carry.Walk && clip == Act.WalkLeft);
        Pull(-10, Height / 4);
        Expect("pulled down steeply from the walk to the left: now she is lifted", carry == Carry.Float && clip == Act.Drag);
        Release(); yield return 600; Play(Act.Idle, null);

        foreach (int w in BothWays(area)) yield return w;

        Centre(); yield return 100;
        Grab(Zone.Body);
        Pull(-DragStart - 2, -DragStart - 2);
        Expect("a diagonal pull: she floats", carry == Carry.Float && clip == Act.Drag);
        for (int i = 0; i < 8; i++) { Pull(-7, -7); yield return 16; }       // flatter than this it is a walk, and at this speed she is only set down
        int crossBefore = mind.Get(Mind.Irk);
        Release();
        Expect("released while moving: she slides on", gliding);
        Expect("a toss is fun, not an offence", mind.Get(Mind.Irk) == crossBefore && mind.CauseEv(0) == Mind.Ev.Tossed);
        foreach (int w in Wait("the slide comes to rest and she stands", () => !gliding && clip == Act.Idle, 5000)) yield return w;
        Expect("she is still on the screen", Inside());

        Location = new Point(area.Left + 700, area.Top + (area.Height - Height) / 2);
        Grab(Zone.Body); Pull(-DragStart - 2, -DragStart - 2);
        for (int i = 0; i < 6; i++) { Pull(-64, -10); yield return 16; }
        crossBefore = mind.Get(Mind.Irk); int energyBefore = mind.Get(Mind.Energy);
        Release();
        Expect("thrown hard: she cries out", said == "thrown_hard");
        foreach (int w in Wait("thrown at the screen edge: she bounces and stays inside", () => !gliding, 5000)) yield return w;
        Expect("inside the screen after the bounce", Inside());
        Expect("the wall hurt: she says so, is upset, and it shows in her mood", said == "bumped" && In(Act.Scold, Act.Error)
            && mind.Get(Mind.Irk) >= crossBefore + 8 && mind.Get(Mind.Energy) < energyBefore);
        yield return 600; Play(Act.Idle, null);

        // Led along the ground and then swept away fast: that is no walk any more, and letting go throws her.
        Location = new Point(area.Left + 900, area.Bottom - Height); yield return 100;
        Grab(Zone.Body); Pull(-DragStart - 4, 0);
        for (int i = 0; i < 10; i++) { Pull(-5, 0); yield return 16; }
        Expect("a slow level pull: she walks", carry == Carry.Walk && Act.IsWalk(clip));
        for (int i = 0; i < 8; i++) { Pull(-60, 0); yield return 16; }
        Expect("pulled along very fast: she still walks", carry == Carry.Walk && Act.IsWalk(clip) || gliding);
        Release();
        Expect("let go at that speed: she is thrown", gliding);
        foreach (int w in Wait("she slides into the edge, bounces and comes to rest inside", () => !gliding, 5000)) yield return w;
        Expect("inside the screen after it", Inside());
        yield return 600; Play(Act.Idle, null);

        // Flung along the ground at a speed she could still have walked at.
        Location = new Point(area.Left + 500, area.Bottom - Height); yield return 100;
        Grab(Zone.Body); Pull(-DragStart - 4, 0);
        for (int i = 0; i < 12; i++) {          // by the clock: the steps of a trial are not all equally long
            long step = clock.ElapsedMilliseconds; yield return 16;
            Pull(-(int)Math.Round(Sized * 1.3 * (clock.ElapsedMilliseconds - step)), 0);
        }
        Expect("pulled along briskly: she still walks", carry == Carry.Walk && clip == Act.WalkLeft);
        Release();
        Expect("let go in the middle of it: she flies on", gliding && clip == Act.Drag);
        foreach (int w in Wait("and comes to rest", () => !gliding, 5000)) yield return w;
        yield return 600; Play(Act.Idle, null);

        // Swung into the edge, where the pointer stops too, and let go a moment later.
        Location = new Point(area.Left + 200, area.Bottom - Height); yield return 100;
        Grab(Zone.Body); Pull(-DragStart - 4, 0);
        for (int i = 0; i < 8; i++) { Pull(-60, 0); yield return 16; }
        Expect("swung hard into the edge: she slips out of the hand and flies back, with the button still down", gliding && !down && clip == Act.Drag);
        yield return 130;
        Release();
        Expect("the button coming up afterwards changes nothing", gliding && velocityX > 0);
        foreach (int w in Wait("the bounce comes to rest", () => !gliding, 5000)) yield return w;
        Expect("the wall was felt, and she is inside the screen and away from it", said == "slipped" && Inside() && Left > area.Left);
        yield return 600; Play(Act.Idle, null);
        // Set down briskly on the floor: the hand goes a little too far and stops by itself. That is no throw.
        Location = new Point(area.Left + 600, area.Bottom - Height - 260); yield return 100; Hush(); said = null;
        Grab(Zone.Body); Pull(0, -DragStart - 4);
        foreach (int far in new[] { 20, 45, 60, 60, 50, 35, 22, 12, 6, 3, 1 }) { Pull(0, far); yield return 16; }
        yield return 60;
        Release();
        Expect("set down briskly on the floor: she stands there, unhurt", !gliding && said != "bumped" && Top == area.Bottom - Height);
        yield return 600; Play(Act.Idle, null);
        // Led to the edge and left there: nothing to bounce from.
        Location = new Point(area.Left + 120, area.Bottom - Height); yield return 100;
        Grab(Zone.Body); Pull(-DragStart - 4, 0);
        for (int i = 0; i < 40; i++) { Pull(-5, 0); yield return 16; }
        Release();
        Expect("led to the edge at a walk: she stays there", !gliding && Left == Reach(area, Width, Height).Left);
        yield return 600; Play(Act.Idle, null);

        Centre(); yield return 100; said = null;
        Grab(Zone.Body); Pull(0, -DragStart - 4);
        crossBefore = mind.Get(Mind.Irk);
        int irkLight = mind.Get(Mind.Irk);
        for (int i = 0; i < 3; i++) { Pull(i % 2 == 0 ? 30 : -30, 0); yield return 16; Pull(i % 2 == 0 ? 30 : -30, 0); yield return 16; }
        Expect("a little wiggle in the hand: she likes it and says so", said == "wiggle" && clip == Act.Drag && mind.Get(Mind.Irk) <= irkLight);
        for (int i = 3; i < 10; i++) { Pull(i % 2 == 0 ? 30 : -30, 0); yield return 16; Pull(i % 2 == 0 ? 30 : -30, 0); yield return 16; }
        Expect("shaken in the hand: she protests at once, before she is let go", said == "dizzy" && clip == Act.Drag && mind.Get(Mind.Irk) > crossBefore);
        int crossOnce = mind.Get(Mind.Irk);
        for (int i = 7; i < 15; i++) { Pull(i % 2 == 0 ? 30 : -30, 0); yield return 16; Pull(i % 2 == 0 ? 30 : -30, 0); yield return 16; }
        Expect("the longer she is shaken, the crosser she gets", mind.Get(Mind.Irk) > crossOnce);
        Release();
        Expect("shaken about in the air: she is dizzy and cross", In(Act.Scold, Act.Error) && said == "shaken");
        yield return 600; Play(Act.Idle, null); Centre(); yield return 100; said = null;
        Grab(Zone.Body); Pull(DragStart + 4, 0);
        for (int i = 0; i < 12; i++) { Pull(0, i % 2 == 0 ? 40 : -40); yield return 16; Pull(0, i % 2 == 0 ? 40 : -40); yield return 16; }
        Release();
        Expect("shaken up and down, even from a level pull: the same", In(Act.Scold, Act.Error) && said == "shaken");
        yield return 600; Play(Act.Idle, null); Centre();
    }

    /// <summary>A clean start for one step: she stands in the middle, with nothing said and nothing remembered.</summary>
    void Ready() { gliding = hardThrow = dazed = slipped = false; bumps = 0; roughLevel = 0; rushSaid = false; Afresh(); Hush(); bubble.Dismiss(); nextDizzy = nextWalkLine = nextDownloadLine = 0; said = null; }

    /// <summary>What she says to being bounced, landed and led about; the pause; news that comes together, or while nobody is there.</summary>
    IEnumerable<int> Extras(Rectangle area) {
        Section("words for the hand");
        Rectangle reach = Reach(area, Width, Height);
        Ready(); yield return 200; Location = new Point(reach.Left + 60, Top); Play(Act.Drag, null); int irk = mind.Get(Mind.Irk); Fly(-.55 * Math.Max(1, Sized), 0, clock.ElapsedMilliseconds);
        foreach (int w in Wait("a soft bounce off the edge is fun", () => said == "boing", 1500)) yield return w;
        foreach (int w in Wait("... it hurts nobody, and she stands again", () => !gliding && clip == Act.Idle && mind.Get(Mind.Irk) == irk, 5000)) yield return w;
        Ready(); yield return 200; Play(Act.Drag, null); Fly(.3, 0, clock.ElapsedMilliseconds);
        foreach (int w in Wait("a short flight without a wall: a word about the landing", () => said == "landed" && clip == Act.Idle, 4000)) yield return w;
        Ready(); yield return 200; Location = new Point(reach.Left + 40, Top); Grab(Zone.Body);
        for (int i = 0; i < 70; i++) { Pull(10, 0); yield return 16; }
        Expect("led: she speaks of the walk", said == "walk" && carry == Carry.Walk); Hush(); bubble.Dismiss(); said = null;
        Pull(0, -Height / 4); Expect("lifted out of the walk: her feet left without her", said == "liftoff" && carry == Carry.Float); Release(); yield return 200;
        Ready(); yield return 200; Location = new Point(reach.Left + 40, Top); Grab(Zone.Body);
        for (int i = 0; i < 70; i++) { Pull(10, 0); yield return 16; }
        yield return 200; Hush(); bubble.Dismiss(); said = null; Release(); Expect("led a good way and let go: a word about the place", said == "arrived" && clip == Act.Idle);
        Ready(); yield return 200; Grab(Zone.Body); Pull(DragStart + 4, 0); said = null;
        for (int i = 0; i < 9; i++) { Pull(i / 3 % 2 == 0 ? 24 : -24, 0); yield return 16; }
        Expect("led quickly to and fro on the ground: zig and zag", said == "zigzag" && carry == Carry.Walk); Release(); yield return 200;

        Section("paused");
        Ready(); yield return 300;
        Say("Task done!"); Location = new Point(reach.Right - Width - 300, Top); Play(Act.Drag, null); Fly(1.5, 0, clock.ElapsedMilliseconds); yield return 40;
        paused = true; yield return 400; int x = Left, played = plays; irk = mind.Get(Mind.Irk);
        Expect("paused in flight: she stops, whole, and her bubble is gone", !gliding && !bubble.Active && fadeFrom < 0);
        Grab(Zone.Body); yield return 2600; Expect("a long press during the pause is not answered", plays == played); Release();
        TapOn(Zone.Head, 2); yield return 800; Expect("nor is a tap", plays == played);
        for (int i = 0; i < 60; i++) { int phase = i % 20; Hover(new Point(Width * 3 / 10 + (phase < 10 ? phase : 20 - phase) * Width / 25, top + 6)); yield return 12; }
        Expect("nor is a stroke", plays == played);
        Grab(Zone.Body); for (int i = 0; i < 24; i++) { Pull(i / 2 % 2 == 0 ? 40 : -40, 0); yield return 16; }
        for (int i = 0; i < 6; i++) { Pull(-60, 0); yield return 16; }
        Release(); Expect("moved and swung about during the pause: she is only somewhere else", !gliding && !down && Left < x && plays == played && mind.Get(Mind.Irk) == irk);
        x = Left; trialState = 3; trialScreen = true; trialFront = "chrome";
        foreach (int w in Wait("a full-screen program during the pause: she makes room", () => hiddenByQuiet, 2000)) yield return w;
        trialScreen = false; foreach (int w in Wait("... and is back after it", () => !hiddenByQuiet, 2000)) yield return w;
        trialState = Native.ScreenFull;
        happenings.Post(Happenings.Downloaded); said = null; paused = false; yield return 100;
        foreach (int w in Wait("the pause ends: she stands", () => clip == Act.Idle, 1000)) yield return w;
        foreach (int w in Stay("... where she was put, without flying off, and tells nothing old", () => !gliding && Left == x && said == null, 1500)) yield return w;
        Ready(); yield return 200; Location = new Point(reach.Left + 40, Top); Play(Act.WalkRight, null); yield return 500;
        paused = true; yield return 200; Grab(Zone.Body); for (int i = 0; i < 5; i++) { Pull(60, 0); yield return 60; } Release(); x = Left;
        System.Threading.Interlocked.Exchange(ref sessionEvent, 1); yield return 200; System.Threading.Interlocked.Exchange(ref sessionEvent, 2); yield return 200; said = null;
        paused = false; yield return 300; Expect("paused on a walk of her own and put elsewhere: she walks on from there", clip == Act.WalkRight && Left >= x && Left < x + Width / 2);
        yield return 900; Expect("... and a lock that came and went meanwhile is no return", said == null && !locked);
        Ready(); yield return 200; Play(Act.Drag, null); Fly(.5, 0, clock.ElapsedMilliseconds); yield return 40; paused = true; yield return 200; Play(Act.Dance, null); yield return 200; paused = false; yield return 200;
        Expect("a movement chosen during the pause is what she goes on with", clip == Act.Dance);

        Section("news that comes together");
        Ready(); nextDownload = 0; yield return 200; trialThing = Happenings.Downloaded;
        foreach (int w in Wait("a download: she is glad", () => Fits(Mind.On.GoodNews) && said == "download", 2000)) yield return w;
        nextDownload = clock.ElapsedMilliseconds + 10000; bubble.Dismiss(); played = plays; trialThing = Happenings.Downloaded;
        foreach (int w in Wait("the next one right after it: a word, and the clip is not begun again", () => said == "download_more" && plays == played, 2000)) yield return w;
        Ready(); nextDownload = 0; yield return 600;
        string second = trialSession.Replace("session.jsonl", "second.jsonl"), first = trialSession;
        Entry(UserEntry); trialSession = second; Entry(UserEntry); trialSession = first;
        foreach (int w in Wait("two sessions at work", () => agents.Busy && clip == Act.Work, 24000)) yield return w;       // a new file is found within twenty seconds
        yield return 1500;
        System.Threading.Interlocked.Exchange(ref sessionEvent, 1); yield return 900;
        Entry(EndEntry); yield return 1200; Happenings.Signal(Path.Combine(dir, "signals.txt"), "waiting"); yield return 1500; said = null;
        Expect("behind the lock one finished, and the other has a question", locked && agents.Asking);
        System.Threading.Interlocked.Exchange(ref sessionEvent, 2);
        foreach (int w in Wait("unlocked: first what finished", () => (said == "done" || said == "team_done") && Pleased, 2500)) yield return w;
        foreach (int w in Wait("then she sits down with the question", () => clip == Act.Sit && said == "waiting_sit", 24000)) yield return w;
        System.Threading.Interlocked.Exchange(ref sessionEvent, 1); yield return 900;
        Happenings.Signal(Path.Combine(dir, "signals.txt"), "waiting"); yield return 900;
        trialSession = second; Entry(UserEntry); yield return 1500; said = null;
        System.Threading.Interlocked.Exchange(ref sessionEvent, 2);
        foreach (int w in Stay("a question that was answered meanwhile is not asked again", () => said != "waiting" && said != "waiting_sit", 3000)) yield return w;
        System.Threading.Interlocked.Exchange(ref sessionEvent, 1); yield return 900; trialPower = Ambient.Plugged; Happenings.Signal(Path.Combine(dir, "signals.txt"), "waiting"); yield return 900; said = null;
        System.Threading.Interlocked.Exchange(ref sessionEvent, 2);
        foreach (int w in Wait("a question and the charger behind the lock: first the question", () => said == "waiting" && clip == Act.Greet, 2500)) yield return w;
        foreach (int w in Stay("... and the charger does not cut it short", () => said == "waiting" && clip == Act.Greet, 1500)) yield return w;
        Entry(StopEntry); trialSession = first; Entry(StopEntry);
        foreach (int w in Wait("both are stopped", () => !agents.Busy, 5000)) yield return w;
        Ready(); yield return 600;
        System.Threading.Interlocked.Exchange(ref sessionEvent, 1); yield return 900; trialThing = Happenings.Online; yield return 900; said = null;
        System.Threading.Interlocked.Exchange(ref sessionEvent, 2);
        foreach (int w in Wait("unlocked: the hello", () => said == "back", 2500)) yield return w;
        int hello = clip; foreach (int w in Stay("the hello is not cut short by the network", () => clip == hello && said == "back", 1500)) yield return w;
        foreach (int w in Wait("that comes after it", () => said == "online", 16000)) yield return w;
        Ready(); yield return 600;
        System.Threading.Interlocked.Exchange(ref sessionEvent, 1); yield return 900; trialThing = Happenings.Offline; yield return 900; said = null;
        System.Threading.Interlocked.Exchange(ref sessionEvent, 2);
        foreach (int w in Wait("the connection was lost behind the lock: the hello", () => said == "back", 2500)) yield return w;
        trialThing = Happenings.Headphones;
        foreach (int w in Wait("headphones during the hello", () => said == "headphones", 2500)) yield return w;
        foreach (int w in Wait("... and the lost connection is still told after them", () => said == "offline", 16000)) yield return w;
        Ready(); yield return 600;
        System.Threading.Interlocked.Exchange(ref sessionEvent, 1); yield return 900; trialThing = Happenings.Offline; yield return 900; said = null;
        trialThing = Happenings.Online; System.Threading.Interlocked.Exchange(ref sessionEvent, 2);
        foreach (int w in Wait("the connection comes back with the unlocking: the hello", () => said == "back", 2500)) yield return w;
        foreach (int w in Wait("... and then that it is back, not that it is gone", () => said == "online" || said == "offline", 16000)) yield return w;
        Expect("... it is the newer news that is told", said == "online");
        Ready(); yield return 300; TapOn(Zone.Body, 9); yield return TapMs + 100;
        Expect("pestered with taps: it shows in her mood, with its reason", (mind.Feeling == Mind.Band.Cross || mind.Feeling == Mind.Band.Sad || mind.Mild == Mind.Shade.Low) && mind.Why() == Tongue.T("نقرات كثيرة متتالية"));
        Ready(); yield return 300; mind.Put(Mind.Irk, 90); yield return 200; Location = new Point(reach.Left + 40, Top); Grab(Zone.Body);
        for (int i = 0; i < 70; i++) { Pull(10, 0); yield return 16; }
        yield return 200; Hush(); bubble.Dismiss(); said = null; Release(); Expect("led somewhere while cross: a cross word, and no smile with it", said == "arrived" && saidTone == "cross" && In(Act.Quiet, Act.Folded));

        Section("after a low story");
        Ready(); mind.Put(Mind.Irk, 90); auto = true; trialGlimpse = true; SetPace(1, clock.ElapsedMilliseconds); yield return 200; string words;
        Play(SceneStart(Scenes.Find("sulk_melt"), clock.ElapsedMilliseconds, out words), words);
        Expect("cross: her arms are folded", clip == Act.Folded && scene != null);
        foreach (int w in Wait("the story ends", () => scene == null, 60000)) yield return w;
        Expect("and she stands on without a smile", sceneDone && (clip == Act.Quiet || clip == Act.Folded || clip == Act.Sorrow));
        trialGlimpse = false; auto = false; SetPace(0, clock.ElapsedMilliseconds); Ready(); yield return 400;
    }

    IEnumerable<int> Trial() {
        string claude = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR");
        if (claude == null || Environment.GetEnvironmentVariable("CODEX_HOME") == null || !Directory.Exists(Path.Combine(claude, "projects", "trial"))) {
            Expect("CLAUDE_CONFIG_DIR and CODEX_HOME point at test folders", false);
            yield break;
        }
        trialSession = Path.Combine(claude, "projects", "trial", "session.jsonl");
        Rectangle area = Screen.FromRectangle(Bounds).WorkingArea;
        mind.Clock = () => trialTime;
        mind.OwnLife = false;                   // only what the trial does moves her
        Lines.AlwaysToned = true;
        mind.Select(Mind.Dynamic); mind.Settle(); mind.Put(Mind.Bond, 20);
        nextSulk = long.MaxValue;
        auto = false; link = true; speech = true; events = true; music = false; film = true; breaks = false; quiet = true; pace = 0;
        focus = FocusAuto; saver = false; evGame = evClip = evDevice = evTyping = true; SetEvents(true);      // whatever the user's own settings say
        trialSure = true; ambient.PretendVideo(false, false);
        occasion = null; milestone = 0; nextLate = nextBattery = long.MaxValue; trialIdle = 0; finished = 0;

        // ------------------------------------------------------------ start
        Section("start");
        foreach (int w in Wait("she greets when she appears", () => clip == Act.Greet && Drawn(Act.Greet), 4000)) yield return w;
        foreach (int w in Wait("the greeting ends in standing", () => clip == Act.Idle, 14000)) yield return w;
        Expect("no helper is seen as busy in an empty test folder", !agents.Busy);
        SetHeight(DefaultHeight); Centre();
        string part = Environment.GetEnvironmentVariable("AZUSA_TRIAL_PART");       // only one part, for work on it
        if (part != null) { foreach (int w in part == "carry" ? Carrying(area) : part == "sweep" ? Sweeps(area) : part == "extra" ? Extras(area) : Throws(area)) yield return w; yield break; }

        // ------------------------------------------------------------ every clip
        Section("every clip is shown");
        for (int i = 1; i <= Act.Count; i++) {
            int k = i;
            Play(k, null);
            foreach (int w in Wait("clip " + k + " (" + Act.Names[k] + ") is on screen", () => Drawn(k), 3000)) yield return w;
            yield return 250;
        }
        asleep = false; Play(Act.Idle, null); Centre();
        yield return 400;

        // ------------------------------------------------------------ repeats without a jump
        Section("repeating clips swing instead of restarting");
        foreach (int k in new[] { Act.Idle, Act.Sleep, Act.Drag }) {
            Play(k, null);
            if (k == Act.Drag) dragging = true;             // held in the air, as while she is carried
            int low, high, count = clips[k].Count, jump = 0, least = int.MaxValue, most = 0, turns = 0, last = -1, way = 0, wraps = 0;
            bool faded = false;
            Act.Swing(k, count, out low, out high);
            int watch = (k == Act.Idle ? 2 * count : high + 2 * (high - low)) * 1000 / Clip.Fps + 1500;
            for (long until = clock.ElapsedMilliseconds + watch; clock.ElapsedMilliseconds < until;) {
                yield return 15;
                if (clip != k) break;
                if (last >= 0 && shown != last) {
                    if (k == Act.Idle && shown < last - count / 2) { wraps++; faded |= fadeFrom >= 0; }     // the true loop: from the last frame into the first
                    else {
                        jump = Math.Max(jump, Math.Abs(shown - last));
                        int now = Math.Sign(shown - last);
                        if (way != 0 && now != way) turns++;
                        way = now;
                    }
                }
                last = shown; if (swingDir != 0) { least = Math.Min(least, shown); most = Math.Max(most, shown); }
            }
            dragging = false;
            Expect(Act.Names[k] + ": still playing after " + watch / 1000 + " s, never restarted", clip == k);
            Expect(Act.Names[k] + ": no jump between frames (largest step " + jump + ")", jump <= 4);
            if (k == Act.Idle) Expect(Act.Names[k] + ": a true loop, always forward, running on from its last frame into its first with no fade (" + wraps + " times)", wraps >= 2 && turns == 0 && !faded);
            else Expect(Act.Names[k] + ": swings between frames " + low + " and " + high + " (seen " + least + ".." + most + ", " + turns + " turns)", turns >= 2 && least >= low && most <= high && most - least >= (high - low) * 3 / 4);
        }
        asleep = false; Play(Act.Idle, null); Centre(); yield return 300;

        // ------------------------------------------------------------ taps
        Section("taps");
        TapOn(Zone.Head, 1);
        foreach (int w in Wait("one tap on the head: she enjoys the pat (or smiles)", () => In(Act.Pat, Act.PatBrief, Act.Warm, Act.Contented), 1500)) yield return w;
        yield return 500; Play(Act.Idle, null);
        TapOn(Zone.Legs, 1);
        foreach (int w in Wait("one tap on the legs: playful", () => In(Act.Joke, Act.Butterfly, Act.Dance, Act.Victory), 1500)) yield return w;
        yield return 500; Play(Act.Idle, null);
        TapOn(Zone.Body, 1);
        foreach (int w in Wait("one tap on the body: a friendly answer", () => Fits(Mind.On.One), 1500)) yield return w;
        yield return 500; Play(Act.Idle, null);
        TapOn(Zone.Body, 2);
        foreach (int w in Wait("two taps: a heart (or a dance after a heart)", () => In(Act.Heart, Act.Dance), 1500)) yield return w;
        yield return 500; Play(Act.Idle, null);
        TapOn(Zone.Body, 3);
        foreach (int w in Wait("three taps: a joke, a laugh or the butterfly", () => Fits(Mind.On.Three), 1500)) yield return w;
        yield return 500; Play(Act.Idle, null); said = null;
        TapOn(Zone.Body, 9);
        foreach (int w in Wait("nine taps: she protests", () => In(Act.Scold, Act.Error) && said == "annoyed", 1500)) yield return w;
        yield return 500; Play(Act.Idle, null);
        int irkBefore = mind.Get(Mind.Irk);
        Grab(Zone.Body); yield return 850; Release();
        Expect("a long still press: she draws her arms in and asks to be let go", clip == Act.Shy && said == "held");
        Expect("... and she does not like it", mind.Get(Mind.Irk) > irkBefore && mind.CauseEv(0) == Mind.Ev.Held);
        yield return 500; Play(Act.Idle, null); yield return 300;
        // The hand is never perfectly still: a few pixels of drift do not turn a long press into a carry.
        Grab(Zone.Body); Pull(3, 2); yield return 450; Pull(-2, 2); yield return 450; Release();
        Expect("a long press with a trembling hand is still a long press, not a carry", clip == Act.Shy && said == "held" && !gliding);
        yield return 500; Play(Act.Idle, null); yield return 300;
        // Held on to for longer she does not wait for the button: she asks while the hand is still on her, and only once.
        said = null; Grab(Zone.Body); yield return 1400;
        Expect("held on and on: she asks to be let go while she is still held", clip == Act.Shy && said == "held" && down);
        said = null; Release();
        Expect("... and does not ask again when she is", said == null && !down);
        yield return 500; Play(Act.Idle, null); yield return 300;
        // Even when she is cross it is this clip: the upset ones belong to being shaken.
        mind.Put(Mind.Irk, 70); said = null;
        Grab(Zone.Body); yield return 850; Release();
        Expect("a long press while she is cross: the same clip, never the one for a shaking", clip == Act.Shy && said == "held");
        mind.Put(Mind.Irk, 0);
        yield return 500; Play(Act.Idle, null); yield return 300;
        // Held still first and only then moved: that is a carry, and letting go is a putting down.
        said = null; Grab(Zone.Body); yield return 900; Pull(0, -Height / 6); yield return 60;
        Expect("held still and then lifted: she floats", clip == Act.Drag && carry == Carry.Float);
        yield return 200; Release();
        Expect("... and is put down, with no long-press answer", clip != Act.Shy && said != "held" && !down);
        yield return 500; Play(Act.Idle, null); yield return 300;
        for (int i = 0; i < 90 && clip != Act.Heart; i++) {
            int phase = i % 20, x = Width * 3 / 10 + (phase < 10 ? phase : 20 - phase) * Width / 25;
            Hover(new Point(x, top + 6));
            yield return 12;
        }
        Expect("stroking her head back and forth: she enjoys the pat", Fits(Mind.On.Stroke) && said == (clip == Act.Contented ? "tap_content" : "stroke"));
        yield return 500; Play(Act.Idle, null);

        foreach (int w in Carrying(area)) yield return w;
        foreach (int w in Sweeps(area)) yield return w;
        foreach (int w in Throws(area)) yield return w;

        // ------------------------------------------------------------ helpers
        Section("Codex and Claude Code (through real session files)");
        said = null;
        Entry(UserEntry);
        foreach (int w in Wait("a task starts: she thinks", () => clip == (mind.Taken >= Mind.Side.Low ? Act.Puzzled : Act.Think) && said == "start" && agents.Busy, 4000)) yield return w;
        foreach (int w in Wait("then she works at her laptop", () => clip == Act.Work, 20000)) yield return w;
        {
            int jump = 0, last = shown, most = 0, all = clips[Act.Work].Count;
            for (long until = clock.ElapsedMilliseconds + 16000; clock.ElapsedMilliseconds < until && clip == Act.Work;) {
                yield return 15;
                jump = Math.Max(jump, Math.Min(Math.Abs(shown - last), all - Math.Abs(shown - last))); last = shown; most = Math.Max(most, shown);
            }
            Expect("and keeps working while the task runs", clip == Act.Work);
            Expect("working plays on without a jump, round its loop (largest step " + jump + ", up to frame " + most + ")", jump <= 4 && most < all);
            said = null; bubble.Dismiss(); shownEnd = long.MinValue / 2; nextWorkLine = 0; trialWorkTalk = true;
            foreach (int w in Wait("at her laptop she says now and then what the work is", () => said != null && said.StartsWith("work_") && clip == Act.Work, 4000)) yield return w;
            trialWorkTalk = false; said = null; bubble.Dismiss();
        }
        TapOn(Zone.Body, 1);
        foreach (int w in Wait("a tap during work is answered", () => clip != Act.Work, 1500)) yield return w;
        foreach (int w in Wait("and she goes back to work", () => clip == Act.Work, 20000)) yield return w;
        Grab(Zone.Body);
        for (int i = 0; i < 20; i++) { Pull(5, 0); yield return 16; }
        Expect("she can be led during a task", clip == Act.WalkRight);
        Release();
        Expect("put down during a task: straight back to work", clip == Act.Work);
        yield return 800; said = null;
        Happenings.Signal(Path.Combine(dir, "signals.txt"), "waiting");
        foreach (int w in Wait("the Claude Code hook signals a permission prompt: she waves", () => clip == Act.Greet && said == "waiting", 3000)) yield return w;
        foreach (int w in Wait("after waving she sits on the shelf and says she is waiting for the answer", () => clip == Act.Sit && said == "waiting_sit", 16000)) yield return w;
        foreach (int w in Stay("she stays seated for as long as the question is open", () => clip == Act.Sit && Awaiting, 12000)) yield return w;
        Entry(UserEntry);
        foreach (int w in Wait("the answer is given: straight back to work", () => clip == Act.Work && !Awaiting, 4000)) yield return w;
        trialThing = Happenings.Downloaded;
        foreach (int w in Wait("a download finishing interrupts work", () => Fits(Mind.On.GoodNews) && said == "download", 2000)) yield return w;
        foreach (int w in Wait("and work resumes", () => clip == Act.Work, 16000)) yield return w;
        Grab(Zone.Body); said = null;
        Entry(EndEntry);
        yield return 2600;
        Expect("the task ends while she is held: no celebration in the hand", said != "done" && !Pleased && !agents.Busy);
        Pull(0, -20); Release();
        foreach (int w in Wait("once she is free she celebrates it", () => Pleased && said == "done", 2500)) yield return w;
        foreach (int w in Wait("after celebrating she stands", () => clip == Act.Idle, 16000)) yield return w;

        Entry(UserEntry);
        foreach (int w in Wait("a second task starts", () => agents.Busy && clip == (mind.Taken >= Mind.Side.Low ? Act.Puzzled : Act.Think), 4000)) yield return w;
        Entry(ErrorEntry);
        foreach (int w in Wait("the task fails: she is sorry or cross", () => ((Fits(Mind.On.Failed) && said == "fail") || (clip == Act.Scold && said == "fail_cross")) && !agents.Busy, 4000)) yield return w;
        yield return 800;
        Entry(UserEntry);
        foreach (int w in Wait("a task starts that will run into Claude's limit, and she sits at her work", () => agents.Busy && clip == Act.Work, 20000)) yield return w;
        said = null;
        Entry(LimitEntry);
        foreach (int w in Wait("Claude's allowance is used up: she gets up from her work and says so", () => Fits(Mind.On.Limit) && said == "limit" && !agents.Busy, 4000)) yield return w;
        Entry(UserEntry);
        yield return 2500;
        Expect("what is written right after the limit does not sit her down again", !agents.Busy && clip != Act.Work);
        foreach (int w in Wait("after it she stands", () => clip == Act.Idle, 16000)) yield return w;
        yield return (int)agents.LimitHushMs;
        Entry(UserEntry);
        foreach (int w in Wait("a third task starts", () => agents.Busy, 4000)) yield return w;
        yield return 1200;
        Entry(StopEntry);
        foreach (int w in Wait("Esc in the middle of a task: she stops at once", () => !agents.Busy && clip == Act.Idle, 4000)) yield return w;
        for (int i = 2; i <= 5; i++) {
            Entry(UserEntry);
            foreach (int w in Wait("task " + i + " of five starts", () => agents.Busy, 4000)) yield return w;
            yield return 700; said = null; mind.Put(Mind.Irk, 0); if (i > 2) mind.Put(Mind.Joy, 60);       // the parties are for when she is in the mood for one
            Entry(EndEntry);
            bool fifth = i == 5, first = i == 2;        // the first success after the failure is relief, not a party
            foreach (int w in Wait(fifth ? "the fifth finished task: a dance" : first ? "it works again after the failure: she is glad, relieved" : i == 3 ? "the third finished task: her victory dance" : "task " + i + " finishes: a celebration",
                () => !agents.Busy && (fifth ? clip == Act.Dance && said == "done5" : first ? clip == Act.Glad && said == "relief" : (i == 3 ? clip == Act.Victory : Pleased) && said == "done"), 4000)) yield return w;
            yield return 700;
        }
        Play(Act.Idle, null); yield return 300;

        // ------------------------------------------------------------ copy, cut, paste
        Section("copy, cut and paste");
        SetEvents(false);
        Expect("with the option off nothing watches the clipboard or the keyboard", clipWatch == null);
        SetEvents(true);
        Expect("with it on, the watcher is installed on its own thread (and ignores the real keyboard during a trial)",
            clipWatch != null && clipWatch.Installed && clipWatch.ListenerOk && !clipWatch.Live);
        clipWatch.Pretend(() => trialSeq, () => trialKind, () => trialClipIdle);
        const int C = 0x43, X = 0x58, V = 0x56;
        ClipFresh(); Play(Act.Idle, null); yield return 300; said = null;
        Keys(C, ClipWatch.Ctrl); Changed(ClipWatch.Text);
        foreach (int w in Wait("Ctrl+C and the clipboard changes: she writes it down", () => clip == Act.Copy && said == "copy", 1500)) yield return w;
        yield return 1000;
        Keys(V, ClipWatch.Ctrl);
        foreach (int w in Stay("a paste while she writes does not cut the writing short", () => clip == Act.Copy, 2000)) yield return w;
        foreach (int w in Wait("the note is stuck when the writing is done: paste follows copy", () => clip == Act.Paste && said == "paste", 12000)) yield return w;
        foreach (int w in Wait("and she stands again", () => clip == Act.Idle, 14000)) yield return w;
        said = null; bubble.Dismiss();
        Keys(C, ClipWatch.Ctrl); Changed(ClipWatch.Text);
        foreach (int w in Stay("a copy soon after the story does not start the clip again", () => clip != Act.Copy, 1200)) yield return w;
        Expect("it gets a short line", said == "copy_line");
        Keys(V, ClipWatch.Ctrl); yield return 700;
        Expect("and its paste a line too, not the clip", said == "paste_pair" && clip != Act.Paste);
        said = null; bubble.Dismiss(); nextAnyClipLine = 0;
        Keys(V, ClipWatch.Ctrl); yield return 700;
        Expect("a paste with no copy before it never gets the clip", clip != Act.Paste && said == "paste_line");

        ClipFresh(); Play(Act.Idle, null); yield return 300; said = null;
        Keys(X, ClipWatch.Ctrl); Changed(ClipWatch.Text);
        foreach (int w in Wait("Ctrl+X: written down as a cut", () => clip == Act.Copy && said == "cut", 1500)) yield return w;
        Play(Act.Idle, null); yield return 300;
        Keys(V, ClipWatch.Ctrl);
        foreach (int w in Wait("the paste that follows a cut: moved", () => clip == Act.Paste && said == "moved", 1500)) yield return w;
        Play(Act.Idle, null); yield return 700;

        // Something cuts the writing short after the paste came: the note is stuck when that is over.
        ClipFresh(); Play(Act.Idle, null); yield return 300; said = null;
        Keys(C, ClipWatch.Ctrl); Changed(ClipWatch.Text);
        foreach (int w in Wait("a copy: she writes it down", () => clip == Act.Copy && said == "copy", 1500)) yield return w;
        yield return 800; Keys(V, ClipWatch.Ctrl); yield return 700;
        Play(Act.Pleased, null);
        foreach (int w in Wait("the writing is cut short after the paste: the note is stuck when that is over", () => clip == Act.Paste && said == "paste", 6000)) yield return w;
        Play(Act.Idle, null); yield return 700;
        // The paste comes while she answers something else that cut the writing short.
        ClipFresh(); Play(Act.Idle, null); yield return 300; said = null;
        Keys(C, ClipWatch.Ctrl); Changed(ClipWatch.Text);
        foreach (int w in Wait("a copy: she writes it down", () => clip == Act.Copy && said == "copy", 1500)) yield return w;
        yield return 800; Answer(Act.GladBrief, "done"); answering = true; yield return 500;
        Keys(V, ClipWatch.Ctrl);
        foreach (int w in Stay("a paste while she answers something else does not cut that short", () => clip == Act.GladBrief, 600)) yield return w;
        foreach (int w in Wait("and the note is stuck after that answer", () => clip == Act.Paste && said == "paste", 9000)) yield return w;
        Play(Act.Idle, null); yield return 700;
        // Too long after the copy the note is not stuck any more.
        ClipFresh(); Play(Act.Idle, null); yield return 300; said = null;
        Keys(C, ClipWatch.Ctrl); Changed(ClipWatch.Text);
        foreach (int w in Wait("a copy: she writes it down", () => clip == Act.Copy && said == "copy", 1500)) yield return w;
        yield return 800; Keys(V, ClipWatch.Ctrl); yield return 700;
        storyAt -= StoryOpenMs; Play(Act.Pleased, null);
        foreach (int w in Stay("a paste whose copy is too long ago is dropped", () => clip != Act.Paste, 5000)) yield return w;
        Play(Act.Idle, null); yield return 700;

        int pastes = clipWatch.Pastes;
        for (int i = 0; i < 20; i++) clipWatch.KeyEvent(true, V, ClipWatch.Ctrl, clock.ElapsedMilliseconds);
        clipWatch.KeyEvent(false, V, ClipWatch.Ctrl, clock.ElapsedMilliseconds);
        Keys(V, ClipWatch.Ctrl | ClipWatch.Alt); Keys(V, ClipWatch.Win); Keys(C, 0); Keys(V, 0);
        Expect("a held Ctrl+V counts once; AltGr+V, Win+V and plain letters not at all", clipWatch.Pastes == pastes + 1);
        yield return 700;

        ClipFresh(); Play(Act.Idle, null); yield return 300; said = null;
        Keys(C, ClipWatch.Ctrl); Changed(ClipWatch.Empty); yield return 1700;
        trialClipIdle = 60000; Changed(ClipWatch.Text); yield return 700; trialClipIdle = 0;
        Expect("an emptied clipboard, or a change with nobody at the computer, is not a copy", clip != Act.Copy && said == null);
        Changed(ClipWatch.Text);
        foreach (int w in Wait("a copy from a menu, without keys, is seen too", () => clip == Act.Copy && said == "copy", 1500)) yield return w;

        Play(Act.Work, null); ClipFresh(); yield return 300; said = null;
        Keys(C, ClipWatch.Ctrl); Changed(ClipWatch.Text);
        foreach (int w in Wait("a copy while she works: she looks up from the laptop and writes it down", () => clip == Act.Copy && said == "copy", 1500)) yield return w;

        Play(Act.Idle, null); ClipFresh(); nextShot = 0; yield return 300; said = null;
        Changed(ClipWatch.Picture);
        foreach (int w in Wait("a picture with no keys is a screenshot: the mirror", () => clip == Act.Mirror && said == "shot", 1500)) yield return w;

        Play(Act.Idle, null); ClipFresh(); yield return 300; said = null;
        for (int i = 0; i < 6; i++) { Keys(C, ClipWatch.Ctrl); Changed(ClipWatch.Text); yield return 500; }
        Expect("six in a minute: she says she cannot keep up", said == "burst");
        Play(Act.Idle, null); yield return 300; said = null; bubble.Dismiss();
        Keys(C, ClipWatch.Ctrl); Changed(ClipWatch.Text);
        foreach (int w in Stay("and stops answering each one for a while", () => clip != Act.Copy && said == null, 1200)) yield return w;
        ClipFresh(); Play(Act.Idle, null); yield return 300;

        // ------------------------------------------------------------ device events
        Section("events on the computer");
        int[] things = { Happenings.Offline, Happenings.Online, Happenings.Drive, Happenings.Downloaded, Happenings.Headphones, Happenings.Speakers,
            Happenings.GameStart, Happenings.Died, Happenings.Killed, Happenings.Streak, Happenings.Won, Happenings.Lost };
        int[] answers = { Mind.On.BadNews, Mind.On.GoodNews, Mind.On.NewThing, Mind.On.GoodNews, Mind.On.NewThing, Mind.On.NewThing,
            -1, -2, Mind.On.Kill, Mind.On.Streak, Mind.On.Won, Mind.On.Lost };       // -1: she always cheers a match on; -2: she falls with the player
        string[] words = { "offline", "online", "drive", "download", "headphones", "speakers",
            "game", "died", "kill", "streak", "won", "lost" };
        for (int i = 0; i < things.Length; i++) {
            int k = i;
            if (Fallen) { Play(Act.Idle, null); yield return 300; }      // out of a match nobody comes back to life: she is helped up
            said = null; kills = 1; nextGlad = 0; trialThing = things[k];
            foreach (int w in Wait("event \"" + words[k] + "\" gets its reaction", () => (answers[k] == -1 ? clip == Act.Cheer : answers[k] == -2 ? clip == Act.Defeat : Fits(answers[k])) && said == words[k], 2000)) yield return w;
            yield return 500;
        }
        // Reading along: two minutes over her book, three to herself, for as long as the PDF is in front.
        Play(Act.Idle, null); yield return 300;
        long selfWas = nextSelf; said = null; nextReadLine = 0; nextSelf = long.MaxValue; trialPdf = true;
        foreach (int w in Wait("a PDF in front: she takes her book and says so", () => clip == Act.Read && said == "read", 2000)) yield return w;
        foreach (int w in Stay("she goes on reading past the end of the clip", () => clip == Act.Read, 13000)) yield return w;
        said = null; trialThing = Happenings.Headphones;
        foreach (int w in Wait("something happens meanwhile: she looks up for it", () => Fits(Mind.On.NewThing) && said == "headphones", 2000)) yield return w;
        foreach (int w in Wait("... and goes back to her book", () => clip == Act.Read, 15000)) yield return w;
        TapOn(Zone.Body, 2);
        foreach (int w in Wait("a tap while she reads is answered", () => Fits(Mind.On.Two), 1500)) yield return w;
        foreach (int w in Wait("... and she reads on", () => clip == Act.Read, 15000)) yield return w;
        readFrom = clock.ElapsedMilliseconds - ReadMs - 1000;
        foreach (int w in Wait("after her two minutes she puts the book down", () => clip == Act.Idle && !readPhase, 14000)) yield return w;
        foreach (int w in Stay("three minutes are her own: no book", () => clip != Act.Read, 3000)) yield return w;
        readFrom = clock.ElapsedMilliseconds - ReadMs - ReadFreeMs - 500;
        foreach (int w in Wait("then she reads again", () => clip == Act.Read, 3000)) yield return w;
        trialPdf = false;
        foreach (int w in Wait("the PDF is closed: she puts the book away", () => clip == Act.Idle && !readPhase, 14000)) yield return w;
        nextSelf = selfWas;

        int[] powers = { Ambient.Plugged, Ambient.Unplugged, Ambient.Charged };
        int[] powerAnswers = { Mind.On.GoodNews, Mind.On.BadNews, Mind.On.GoodNews };
        string[] powerWords = { "plugged", "unplugged", "charged" };
        for (int i = 0; i < powers.Length; i++) {
            int k = i;
            said = null; trialPower = powers[k];
            foreach (int w in Wait("event \"" + powerWords[k] + "\" gets its reaction", () => Fits(powerAnswers[k]) && said == powerWords[k], 2000)) yield return w;
            yield return 500;
        }
        Play(Act.Idle, null); yield return 300; said = null;
        trialIdle = 60000; nextBattery = 0; trialLow = true;
        foreach (int w in Stay("battery almost empty with nobody there: she keeps it for later", () => clip != Act.Scold, 1500)) yield return w;
        trialIdle = 0;
        foreach (int w in Wait("and asks for the charger once someone is there", () => clip == Act.Scold && said == "battery", 2000)) yield return w;
        trialLow = false; nextBattery = long.MaxValue; yield return 500; Play(Act.Idle, null);
        trialThing = Happenings.Offline;
        foreach (int w in Wait("an event starts its reaction", () => Fits(Mind.On.BadNews) && said == "offline", 2000)) yield return w;
        yield return 500;
        trialThing = Happenings.Drive;
        foreach (int w in Wait("the next event cuts the first one short", () => Fits(Mind.On.NewThing) && said == "drive", 2000)) yield return w;
        yield return 500; Play(Act.Idle, null);
        Grab(Zone.Body); said = null;
        trialThing = Happenings.Online;
        yield return 1300;
        Expect("an event while she is held waits", said != "online");
        Pull(0, -20); Release();
        foreach (int w in Wait("and is shown when she is let go", () => Fits(Mind.On.GoodNews) && said == "online", 2500)) yield return w;
        yield return 500; Play(Act.Idle, null);

        // ------------------------------------------------------------ a match
        Section("a League of Legends match");
        var league = new FakeLeague();
        rift = new Rift(happenings.Post, league.Fetch, () => league.Running, false);
        Play(Act.Idle, null); cheerUntil = nextGlad = nextBow = nextAssist = nextObjective = nextAllyClip = nextTeamLine = 0; yield return 300; said = null;
        league.Add("GameStart", null); rift.Poll();
        foreach (int w in Wait("the match starts: she cheers the player on", () => clip == Act.Cheer && said == "game", 2000)) yield return w;
        Expect("clicks pass through her to the game", Playing && Native.IsClickThrough(Handle));
        foreach (int w in Wait("then she takes up the sword", () => clip == Act.Fight && Drawn(Act.Fight), 9000)) yield return w;
        trialTyping = true; trialScreen = true;
        int begun0 = 0;
        int biggest = 0, before = shown; bool backward = false;
        for (int i = 0; i < 80 && clip == Act.Fight; i++) {
            yield return 40;
            if (clip != Act.Fight) break;
            biggest = Math.Max(biggest, Math.Abs(shown - before));
            if (shown < before && (shown < 212 || before > 234)) backward = true;
            before = shown;
        }
        Expect("the strokes play at their own speed, never backwards, with no jump (largest step " + biggest + " frames)", biggest <= 4 && !backward);
        foreach (int w in Wait("the round ends and she stands a moment", () => clip == Act.Idle, 16000)) yield return w;
        Expect("the game's full screen and the typing in its chat neither hide her nor send her to the laptop", !hiddenByQuiet);
        foreach (int w in Wait("then something else, by herself: a quiet match is not the sword alone", () => QuietTurn(clip), 8000)) yield return w;
        int other = clip;
        foreach (int w in Wait("... one of the clips for it, drawn", () => Drawn(other), 1500)) yield return w;
        foreach (int w in Wait("she stands again", () => clip == Act.Idle, 26000)) yield return w;
        foreach (int w in Wait("and then the next turn: something else again, never the same twice", () => clip != other && (clip == Act.Fight || QuietTurn(clip)), 8000)) yield return w;
        trialTyping = false; yield return 500; said = null;
        league.Time = 300; league.Kill("Azu", "Foe", null); league.Add("Multikill", "\"KillerName\":\"Azu\",\"KillStreak\":2"); rift.Poll();
        foreach (int w in Wait("a kill and its double kill: one answer, the bigger one, with the bow", () => clip == Act.Bow && said == "double", 2000)) yield return w;
        foreach (int w in Wait("the bow is drawn, and her words stay over her head", () => Drawn(Act.Bow) && bubble.Active, 1500)) yield return w;
        yield return 1500; begun0 = plays; said = null; league.Add("Multikill", "\"KillerName\":\"Azu\",\"KillStreak\":2"); rift.Poll(); yield return 700;
        Expect("a second double while the bow is drawn: a word, the bow is not begun again", clip == Act.Bow && plays == begun0 && said == "double");
        foreach (int w in Wait("after it, her next turn", () => clip == Act.Fight || QuietTurn(clip), 20000)) yield return w;
        yield return 100;
        said = null; league.Kill("Foe", "Azu", null); rift.Poll();
        foreach (int w in Wait("the player dies: she falls with them", () => clip == Act.Defeat && said == "died", 2000)) yield return w;
        int begun = plays;
        said = null; league.Kill("Friend", "Foe", "Azu"); rift.Poll(); yield return 700;
        Expect("an assist right after it does not wipe her words about the death", said == null && plays == begun && bubble.Active);
        foreach (int w in Wait("those words are over", () => !bubble.Active, 9000)) yield return w;
        begun = plays; league.Kill("Friend", "Foe", "Azu"); rift.Poll(); yield return 700;
        Expect("an assist gets a word and no clip", said == "assist" && plays == begun);
        said = null;
        foreach (int w in Wait("a game that does not say who is dead: she gets up after the fall, without a word of welcome", () => clip == Act.Fight || clip == Act.Idle || QuietTurn(clip), 16000)) yield return w;
        Expect("... none", said == null);
        league.Kill("Foe", "Azu", null); rift.Poll();
        foreach (int w in Wait("the second death: the same fall", () => clip == Act.Defeat && said == "died", 2000)) yield return w;
        said = null; league.Kill("Foe", "Azu", null); rift.Poll();
        foreach (int w in Wait("the third death: tut-tut, with a laugh in her words", () => clip == Act.Tut && said == "died_funny", 2000)) yield return w;
        foreach (int w in Wait("after it she is on her feet", () => clip == Act.Fight || clip == Act.Idle || QuietTurn(clip), 16000)) yield return w;
        said = null; league.Kill("Friend", "Foe", null); rift.Poll();
        foreach (int w in Wait("a teammate's kill: a small gladness", () => Fits(Mind.On.Team) && said == "ally_kill", 2000)) yield return w;
        foreach (int w in Wait("her words about it are over", () => !bubble.Active, 9000)) yield return w;
        nextTeamLine = 0; begun = plays; said = null; league.Kill("Foe", "Friend", null); rift.Poll(); yield return 700;
        Expect("a teammate's death: a word", said == "ally_died" && (plays == begun || clip == Act.Fight || QuietTurn(clip)));        // her own next turn may begin meanwhile
        nextGlad = 0; kills = 1; said = null; league.Kill("Azu", "Foe", null); rift.Poll();
        foreach (int w in Wait("the player's own kill, between two bows: she dances or cheers", () => Fits(Mind.On.Kill) && said == "kill", 2000)) yield return w;
        yield return 800; nextGlad = nextBow = 0; said = null; league.Kill("Azu", "Foe", null); rift.Poll();
        foreach (int w in Wait("the next one: the bow", () => clip == Act.Bow && said == "kill", 2000)) yield return w;
        yield return 800;
        league.Add("BaronKill", "\"Stolen\":\"False\",\"KillerName\":\"Friend\",\"Assisters\":[]"); rift.Poll();
        foreach (int w in Wait("the baron for the player's side: she is glad", () => Fits(Mind.On.Team) && said == "objective_baron", 2000)) yield return w;
        league.Time = 1500; league.Add("GameEnd", "\"Result\":\"Win\""); rift.Poll();
        foreach (int w in Wait("victory: her victory dance", () => Fits(Mind.On.Won) && said == "won", 2000)) yield return w;
        Expect("... and it is really said: the closing screen has not hidden her", bubble.Active && !hiddenByQuiet);
        yield return 600;
        Expect("the match is over for her, she takes clicks again, and the result shows over the closing screen", !Playing && !Native.IsClickThrough(Handle) && !hiddenByQuiet);
        cheerUntil = 0;
        foreach (int w in Wait("then the full screen hides her as usual", () => hiddenByQuiet, 2000)) yield return w;
        trialScreen = false; league.Running = false; rift.Poll();
        foreach (int w in Wait("and she is back when the game closes", () => !hiddenByQuiet, 2000)) yield return w;
        Play(Act.Idle, null); yield return 300; said = null;
        league = new FakeLeague { Time = 700 };
        league.Kill("Azu", "Foe", null);
        rift = new Rift(happenings.Post, league.Fetch, () => league.Running, false);
        rift.Poll();
        foreach (int w in Wait("a match found already under way: the sword, without the cheer", () => clip == Act.Fight && said == null, 3000)) yield return w;
        league.Running = false; rift.Poll();
        foreach (int w in Wait("a match that ends without a result: a kind word", () => Fits(Mind.On.GoodNews) && said == "gg", 2000)) yield return w;
        rift = null; cheerUntil = 0; yield return 600; Play(Act.Idle, null); yield return 300;

        // The same with a game that says how the player is, and with the two keys.
        Section("a match: dead and alive, Flash, the way home");
        var pressed = new System.Collections.Generic.HashSet<int>();
        league = new FakeLeague { Time = 700, Stated = true };
        var twoKeys = new GameKeys(pressed.Contains, () => true, () => clock.ElapsedMilliseconds, false);
        rift = new Rift(happenings.Post, league.Fetch, () => league.Running, false, twoKeys);
        Action<int> tap = key => { pressed.Add(key); twoKeys.Look(); pressed.Remove(key); twoKeys.Look(); };
        nextGlad = nextBow = nextAssist = nextObjective = nextSmallWord = nextQuietRibbons = itemDue = 0; kills = 0; said = null;
        rift.Poll(); rift.Poll();
        foreach (int w in Wait("the match is followed", () => Playing && clip == Act.Fight, 4000)) yield return w;
        league.Kill("Foe", "Azu", null); league.Dead = true; rift.Poll();
        foreach (int w in Wait("the player dies: she falls", () => clip == Act.Defeat && said == "died", 2000)) yield return w;
        foreach (int w in Wait("and waits on the ground with her hourglass", () => clip == Act.Hourglass, 14000)) yield return w;
        foreach (int w in Wait("the hourglass is drawn", () => Drawn(Act.Hourglass), 1500)) yield return w;
        begun = plays; said = null; league.Kill("Friend", "Foe", null); rift.Poll(); yield return 900;
        Expect("a teammate's kill meanwhile: a word from the ground, she does not jump up", clip == Act.Hourglass && said == "ally_kill");
        int passes = 0, last0 = shown;
        for (int i = 0; i < 420 && passes < 1; i++) { yield return 40; rift.Poll(); if (shown < last0 - 20) passes++; last0 = shown; }
        Expect("she waits for as long as the player is dead: the hourglass comes round and begins again", clip == Act.Hourglass && passes == 1);
        Grab(Zone.Head); Pull(0, -30); yield return 500; Release();
        foreach (int w in Wait("picked up and put down meanwhile: back to her waiting", () => clip == Act.Hourglass, 6000)) yield return w;
        foreach (int w in Wait("she has nothing more to say about being put down", () => !bubble.Active, 9000)) yield return w;
        said = null; league.Add("Ace", "\"Acer\":\"Foe\",\"AcingTeam\":\"CHAOS\""); rift.Poll(); yield return 900;
        Expect("the whole team is down meanwhile: a word from the ground, she stays there", clip == Act.Hourglass && said == "aced");
        yield return 2500; said = null; trialThing = Happenings.Downloaded;
        foreach (int w in Wait("news that is not the match's takes her from the ground for a moment", () => Fits(Mind.On.GoodNews) && said == "download", 2500)) yield return w;
        foreach (int w in Wait("and while the player is dead she lies down to wait again", () => clip == Act.Hourglass, 16000)) yield return w;
        yield return 1500; said = null; league.Dead = false; rift.Poll(); long aliveAt = clock.ElapsedMilliseconds;
        foreach (int w in Wait("the player is alive again: she gets up with a word", () => clip == Act.Idle && said == "revived", 14000)) yield return w;
        long up = clock.ElapsedMilliseconds - aliveAt;
        Expect("... at once: the waiting is not played to its end (" + up + " ms)", up <= 1500);
        foreach (int w in Stay("the sword does not cut into her getting up", () => clip == Act.Idle, 1200)) yield return w;
        foreach (int w in Wait("and takes the sword", () => clip == Act.Fight, 8000)) yield return w;
        yield return 2600; said = null; tap(GameKeys.D); yield return 300; league.Kill("Foe", "Azu", null); league.Dead = true; rift.Poll();
        foreach (int w in Wait("Flash, and dead a moment later: she claps and laughs", () => clip == Act.Flashed && said == "died_flash", 2000)) yield return w;
        Expect("the words fit their bubble", bubble.Active);
        foreach (int w in Wait("after the joke she is on her feet, not on the ground", () => clip == Act.Idle || clip == Act.Fight || QuietTurn(clip), 16000)) yield return w;
        Expect("... and stays there while the player is dead", !Fallen);
        league.Dead = false; rift.Poll(); yield return 2600; said = null;
        foreach (int w in Wait("she is not at her ribbons by herself just now", () => clip != Act.Ribbons, 24000)) yield return w;
        nextQuietRibbons = clock.ElapsedMilliseconds + 10 * 60000; said = null;
        tap(GameKeys.B); rift.Poll();
        foreach (int w in Wait("the key for home: her ribbons", () => clip == Act.Ribbons && said == "recall", 2500)) yield return w;
        foreach (int w in Wait("the ribbons are drawn", () => Drawn(Act.Ribbons), 1500)) yield return w;
        foreach (int w in Wait("after the ribbons, her next turn", () => clip != Act.Ribbons && clip != Act.Idle, 24000)) yield return w;
        yield return 9000;      // full health right after coming back to life is not news: that time has to be over
        league.Health = .3; rift.Poll();
        foreach (double h in new[] { .45, .6, .75, .92 }) { league.Health = h; rift.Poll(); yield return 250; }
        foreach (int w in Wait("health filled up at the base: she drinks a potion", () => clip == Act.Potion && said == "healed", 12000)) yield return w;
        league.Items.Add(new[] { 3031, 3400 }); rift.Poll(); yield return 400;
        Expect("an item finished while she drinks: the potion is not cut", clip == Act.Potion);
        foreach (int w in Wait("she is glad about it right after", () => clip == Act.GladBrief && said == "item", 14000)) yield return w;
        yield return 3500; said = null; league.Add("InhibKilled", "\"KillerName\":\"Friend\""); rift.Poll(); yield return 500;
        Expect("an inhibitor taken has its own words", said == "inhibitor");
        yield return 1500; said = null; league.Add("TurretKilled", "\"KillerName\":\"Friend\""); rift.Poll(); yield return 500;
        Expect("and a tower right after it is said too", said == "turret");
        foreach (int w in Wait("her words about the tower are over", () => !bubble.Active, 9000)) yield return w;
        nextSmallWord = 0; said = null; league.Level = 5; rift.Poll(); league.Level = 6; rift.Poll(); yield return 700;
        Expect("level six: a word, no clip", said == "level6");
        league.Running = false; rift.Poll(); yield return 600;
        twoKeys.Dispose(); rift = null; cheerUntil = 0; yield return 600; Play(Act.Idle, null); yield return 300;

        // ------------------------------------------------------------ typing
        Section("typing");
        long typingFrom = clock.ElapsedMilliseconds; said = null;
        trialTyping = true;
        foreach (int w in Wait("steady typing: she opens her laptop too", () => clip == Act.Work && said == "typing", 14000)) yield return w;
        long took = clock.ElapsedMilliseconds - typingFrom;
        Expect("that happens after about ten seconds (" + took + " ms)", took >= 9500 && took <= 12500);
        foreach (int w in Stay("she works for as long as the typing lasts", () => clip == Act.Work, 12000)) yield return w;
        trialThing = Happenings.Downloaded;
        foreach (int w in Wait("an event during typing is shown", () => Fits(Mind.On.GoodNews) && said == "download", 2000)) yield return w;
        foreach (int w in Wait("and she returns to working beside the user", () => clip == Act.Work, 16000)) yield return w;
        trialTyping = false;
        foreach (int w in Wait("the typing stops: she closes up and stands", () => clip == Act.Idle, 20000)) yield return w;

        // ------------------------------------------------------------ left alone
        Section("left alone, asleep, and the user's return");
        auto = true; said = null; mind.Settle();
        trialIdle = 35000; taskEnd = clock.ElapsedMilliseconds - 3600000;
        foreach (int w in Wait("half a minute alone: she fidgets", () => In(Act.Coffee, Act.Hair, Act.Glance), 2500)) yield return w;
        trialIdle = 80000;
        foreach (int w in Wait("over a minute alone: she settles down", () => In(Act.Sit, Act.Butterfly), 2500)) yield return w;
        trialIdle = 150000;
        foreach (int w in Wait("two minutes alone: she falls asleep", () => clip == Act.Sleep && asleep && said == "sleep", 2500)) yield return w;
        foreach (int w in Stay("and stays asleep", () => clip == Act.Sleep && asleep, 9000)) yield return w;
        trialThing = Happenings.Downloaded;
        foreach (int w in Wait("an event wakes her to react", () => Fits(Mind.On.GoodNews) && said == "download", 2000)) yield return w;
        yield return 1500;
        taskEnd = clock.ElapsedMilliseconds - 3600000;
        foreach (int w in Wait("still alone afterwards: she goes back to sleep", () => clip == Act.Sleep && asleep, 4000)) yield return w;
        yield return 1500; said = null;
        trialIdle = 0;
        foreach (int w in Wait("the user is back: she wakes up", () => clip == Act.Wake && said == "wake", 2500)) yield return w;
        foreach (int w in Wait("after a short nap she just stands", () => clip == Act.Idle, 14000)) yield return w;
        trialIdle = 150000; taskEnd = clock.ElapsedMilliseconds - 3600000;
        foreach (int w in Wait("asleep again", () => clip == Act.Sleep && asleep, 4000)) yield return w;
        sleptAt = clock.ElapsedMilliseconds - 400000;
        trialIdle = 0;
        foreach (int w in Wait("back after a long absence: she wakes", () => clip == Act.Wake, 2500)) yield return w;
        foreach (int w in Wait("and welcomes the user back", () => (Fits(Mind.On.Back) || clip == Act.Glad) && said == "back", 14000)) yield return w;
        auto = false; yield return 600;

        finished = 0;
        Entry(UserEntry);
        foreach (int w in Wait("a task starts while the user is there", () => agents.Busy, 4000)) yield return w;
        trialIdle = 150000; yield return 1000; said = null;
        Entry(EndEntry);
        foreach (int w in Wait("it finishes while the user is away: she still celebrates", () => Pleased && said == "done" && missed == 1, 4000)) yield return w;
        auto = true; yield return 1500;
        taskEnd = clock.ElapsedMilliseconds - 3600000;
        foreach (int w in Wait("alone, she falls asleep", () => clip == Act.Sleep && asleep, 4000)) yield return w;
        yield return 1200;
        trialIdle = 0;
        foreach (int w in Wait("the user returns: she tells what was finished meanwhile", () => Fits(Mind.On.Done) && said == "missed", 16000)) yield return w;
        Expect("and says it only once", missed == 0);
        auto = false; yield return 600; Play(Act.Idle, null);

        // ------------------------------------------------------------ on her own
        Section("on her own");
        trialSure = true; Hush(); said = null;
        mind.Select(Mind.Dynamic); mind.Settle(); mind.Put(Mind.Bond, 20);
        auto = true; SetPace(0, clock.ElapsedMilliseconds);
        foreach (int w in Wait("lively: after one standing loop she begins a little story", () => scene != null, 12000)) yield return w;
        Scene story = scene;
        Expect("at rest it is nothing gloomy and nothing wild", story != null && Array.IndexOf(new[] { Mind.Family.Calm, Mind.Family.Focused, Mind.Family.Playful, Mind.Family.Affectionate }, story.Family) >= 0 && mind.Leaning(clock.ElapsedMilliseconds, true) >= 0);
        foreach (int w in Wait("she tells it to its end", () => scene == null, 60000)) yield return w;
        Expect("every step of it, in order, and nothing else", sceneDone && story != null && ToldInOrder(story));
        long toldAt = clock.ElapsedMilliseconds;
        foreach (int w in Wait("then she stands, and the next story begins", () => scene != null, 12000)) yield return w;
        Expect("another one, after a standing loop", scene != null && scene != story && clock.ElapsedMilliseconds - toldAt >= 5000);
        trialThing = Happenings.Drive;
        foreach (int w in Wait("something happens on the computer: she answers at once and the story is dropped", () => Fits(Mind.On.NewThing) && said == "drive" && scene == null && !sceneDone, 2500)) yield return w;
        foreach (int w in Wait("it is not taken up again: after the answer she just stands", () => clip == Act.Idle && scene == null, 12000)) yield return w;

        string storyWords;
        mind.Select(Mind.Diligent); mind.Settle();
        Play(SceneStart(Scenes.Find("focus_laptop"), clock.ElapsedMilliseconds, out storyWords), storyWords);
        Expect("the diligent one pours a coffee before her own little project", clip == Act.Coffee && scene != null);
        foreach (int w in Wait("then sits down to it by herself", () => clip == Act.Work && scene != null, 14000)) yield return w;
        trialTyping = true;
        foreach (int w in Wait("the user starts typing meanwhile: now it is work, and her story is over", () => scene == null && clip == Act.Work && Working, 14000)) yield return w;
        trialTyping = false;
        foreach (int w in Wait("the typing stops: she closes up and stands", () => clip == Act.Idle && scene == null, 20000)) yield return w;

        mind.Select(Mind.Dynamic); mind.Settle(); mind.Put(Mind.Bond, 20); mind.Put(Mind.Joy, 80); Hush(); said = null;
        Play(SceneBegin(clock.ElapsedMilliseconds, out storyWords), storyWords);
        Expect("merry: a playful story, or a wilder one", scene != null && (scene.Family == Mind.Family.Playful || scene.Family == Mind.Family.Spirits));
        foreach (int w in Wait("with one line of her own", () => said != null && said.StartsWith("self_") && scene != null, 30000)) yield return w;
        Expect("and no more of them for a good while", chatNext.ContainsKey("scene") && chatNext["scene"] - clock.ElapsedMilliseconds >= sceneLineGap[pace] * 3 / 4);
        trialIdle = 35000; taskEnd = clock.ElapsedMilliseconds - 3600000;
        foreach (int w in Wait("the user leaves: the step on screen plays out, then the story stops", () => scene == null && !sceneDone, 24000)) yield return w;
        foreach (int w in Wait("and being left alone takes over", () => In(Act.Bored, Act.Coffee, Act.Sit, Act.Butterfly, Act.Hair, Act.Tilt), 6000)) yield return w;
        trialIdle = 0; yield return 300;
        SetPace(2, clock.ElapsedMilliseconds); Play(Act.Idle, null);
        foreach (int w in Stay("calm: she stays quiet for a good while", () => clip == Act.Idle && scene == null, 16000)) yield return w;
        auto = false; SetPace(0, clock.ElapsedMilliseconds);

        // ------------------------------------------------------------ what she says when touched
        Section("a word for a touch");
        mind.Select(Mind.Dynamic); mind.Settle(); mind.Put(Mind.Bond, 20);
        Play(Act.Idle, null); Centre(); yield return 300; Hush(); said = null;
        TapOn(Zone.Head, 1);
        foreach (int w in Wait("a tap on the head is answered with a word too", () => In(Act.Pat, Act.PatBrief, Act.Warm, Act.Contented) && (said == "tap_pat" || said == "tap_warm"), 1500)) yield return w;
        yield return 400; Play(Act.Idle, null); said = null;
        TapOn(Zone.Body, 3);
        foreach (int w in Wait("three taps: she plays, and says so", () => Fits(Mind.On.Three) && said != null && said.StartsWith("tap_"), 1500)) yield return w;
        yield return 400; Play(Act.Idle, null); bubble.Dismiss(); said = null;
        Say("Task done!"); TapOn(Zone.Body, 1);
        foreach (int w in Wait("while news is being read a tap is answered by the clip alone", () => clip != Act.Idle, 1500)) yield return w;
        Expect("the news stays on screen", said == null && bubble.Active);
        yield return 400; Play(Act.Idle, null); Hush(); said = null;
        Grab(Zone.Body); Pull(0, -40);
        Expect("lifted: a word about it", clip == Act.Drag && said == "carry");
        yield return 300; said = null; Release();
        Expect("put down gently: a word about that", clip == Act.Idle && said == "put_down");
        yield return 300; Hush(); said = null;
        Grab(Zone.Body); for (int k = 0; k < 6; k++) { Pull(8, 0); yield return 16; }
        Expect("led by the hand: a word, once", Act.IsWalk(clip) && said == "walk");
        Release(); yield return 300; Play(Act.Idle, null); Centre(); Hush(); said = null;

        // ------------------------------------------------------------ a video, in a window and on the whole screen
        Section("watching a video with the user");
        Rectangle own = Bounds;
        music = true; ambient.PretendVideo(true, true); ambient.Prime();
        foreach (int w in Wait("a video starts: she sits down with popcorn and says so", () => clip == Act.Watch && said == "watch", 3000)) yield return w;
        yield return 1500;
        int sat = plays; said = null;
        ambient.PretendVideo(false, true);
        foreach (int w in Stay("a quiet scene of six seconds: she goes on watching, is not started again, says nothing", () => clip == Act.Watch && plays == sat && said == null && !asleep, 6000)) yield return w;
        ambient.PretendVideo(true, true); ambient.Prime(); yield return 1200;
        Expect("the sound returns: still the same sitting, no second hello", clip == Act.Watch && plays == sat && said == null);
        Hush(); nextWatchMid = 0;
        foreach (int w in Wait("now and then, over steady sound, a small remark", () => said == "watch_mid" && clip == Act.Watch, 3000)) yield return w;
        yield return 600; Hush(); said = null;
        trialFront = "chrome"; trialScreen = true;
        foreach (int w in Wait("the browser goes full screen: she is not hidden, she takes her seat in the corner", () => filming && !hiddenByQuiet && clip == Act.Watch && said == "watch_full", 2500)) yield return w;
        Rectangle whole = Screen.FromRectangle(own).Bounds;
        Expect("small, in the bottom right corner, her own shape", Bounds == FilmSeat(whole, own.Height) && Width == Height * 2 / 3 && Height <= own.Height && !clickThrough);
        yield return 1500;
        Expect("and is drawn there", Drawn(Act.Watch));
        ambient.PretendVideo(false, true);
        foreach (int w in Stay("a quiet scene in full screen: she stays in her seat", () => filming && clip == Act.Watch && !hiddenByQuiet, 4000)) yield return w;
        ambient.PretendVideo(true, true); ambient.Prime(); yield return 600;
        trialScreen = false;
        foreach (int w in Wait("full screen ends: back to her own place and size, still watching", () => !filming && Bounds == own && clip == Act.Watch && !hiddenByQuiet, 2500)) yield return w;
        trialFront = "powerpnt"; trialScreen = true;
        foreach (int w in Wait("a presentation in full screen is not a film: she steps aside", () => hiddenByQuiet && !filming, 2500)) yield return w;
        trialScreen = false; yield return 800;
        trialFront = "chrome"; trialState = 3; trialScreen = true;
        foreach (int w in Wait("nor is a browser that owns the screen the way a game does", () => hiddenByQuiet && !filming, 2500)) yield return w;
        trialScreen = false; yield return 800; said = null;
        trialFront = "qqplayer"; trialScreen = true;
        foreach (int w in Wait("a video player that takes the screen that way is a film all the same: her seat, no cheer", () => filming && !hiddenByQuiet && clip == Act.Watch && said != "game", 2500)) yield return w;
        {
            int jump = 0, last = shown, least = 999, most = 0, all = clips[Act.Watch].Count;
            for (long until = clock.ElapsedMilliseconds + 16000; clock.ElapsedMilliseconds < until && clip == Act.Watch;) {
                yield return 15;
                jump = Math.Max(jump, Math.Min(Math.Abs(shown - last), all - Math.Abs(shown - last))); last = shown; least = Math.Min(least, shown); most = Math.Max(most, shown);
            }
            Expect("watching plays on without a jump, round its loop (largest step " + jump + ", frames " + least + ".." + most + ")", clip == Act.Watch && jump <= 4 && most < all);
        }
        trialScreen = false; trialState = Native.ScreenFull; trialFront = "chrome"; yield return 800;
        film = false; trialScreen = true;
        foreach (int w in Wait("with the option off she hides as before", () => hiddenByQuiet && !filming && Bounds == own, 2500)) yield return w;
        trialScreen = false; film = true; yield return 800; said = null;
        ambient.PretendVideo(false, false);
        foreach (int w in Wait("the video stops: after a moment she stands", () => clip == Act.Idle, 22000)) yield return w;
        Expect("in her own place", Bounds == own && !hiddenByQuiet);
        music = false; yield return 600; said = null;
        trialFront = "qqplayer"; trialScreen = true;
        foreach (int w in Wait("a video file in a player on the whole screen, without any sound: a film all the same", () => filming && !hiddenByQuiet && clip == Act.Watch && said != "game", 2500)) yield return w;
        foreach (int w in Stay("she watches for as long as it has the screen", () => filming && clip == Act.Watch && !hiddenByQuiet, 4000)) yield return w;
        trialHelper = true;
        foreach (int w in Stay("a helper works meanwhile: left to her, she stays with the film", () => filming && clip == Act.Watch, 3000)) yield return w;
        SetFocus(FocusHelper);
        foreach (int w in Wait("the user put the helpers first: she turns to her laptop, in her film seat", () => filming && clip == Act.Work && !hiddenByQuiet, 6000)) yield return w;
        SetFocus(FocusFilm);
        foreach (int w in Wait("the user put the film first: back to the film", () => filming && clip == Act.Watch, 6000)) yield return w;
        trialHelper = false; SetFocus(FocusAuto);
        foreach (int w in Stay("the helper is done: still the film", () => filming && clip == Act.Watch, 1500)) yield return w;
        trialScreen = false;
        foreach (int w in Wait("the player leaves full screen: back to her own place, and she stands", () => !filming && Bounds == own && clip == Act.Idle && !hiddenByQuiet, 14000)) yield return w;
        yield return 300; said = null;
        trialFront = "eldenring"; trialScreen = true;
        foreach (int w in Wait("a game takes the whole screen: she cheers the player on first", () => clip == Act.Cheer && said == "game" && !hiddenByQuiet, 2500)) yield return w;
        foreach (int w in Wait("and then steps aside", () => hiddenByQuiet, 9000)) yield return w;
        trialScreen = false; trialFront = null; cheerUntil = 0; gameCheerAt = 0;
        foreach (int w in Wait("the game is over: she is back", () => !hiddenByQuiet, 2500)) yield return w;
        Play(Act.Idle, null); yield return 300; said = null;
        Centre(); int x0 = Left;
        Play(Act.WalkRight, null);
        foreach (int w in Wait("a walk by herself ends", () => !Act.IsWalk(clip), 10000)) yield return w;
        Expect("she walked, and stopped inside the screen", Left > x0 + 50 && Inside());
        Centre();

        // ------------------------------------------------------------ lock
        Section("locked computer");
        finished = 0;
        Entry(UserEntry);
        foreach (int w in Wait("a task is running", () => agents.Busy, 4000)) yield return w;
        System.Threading.Interlocked.Exchange(ref sessionEvent, 1);
        yield return 1200;
        Expect("the computer is locked: she pauses", locked);
        int frozen = painted; said = null;
        Entry(EndEntry);
        yield return 2600;
        Expect("the task ends behind the lock: nothing plays unseen", !agents.Busy && painted == frozen && said == null);
        System.Threading.Interlocked.Exchange(ref sessionEvent, 2);
        foreach (int w in Wait("unlocked: she celebrates what finished", () => !locked && Pleased && said == "done", 2500)) yield return w;
        yield return 800; Play(Act.Idle, null);
        System.Threading.Interlocked.Exchange(ref sessionEvent, 1);
        yield return 1000; said = null;
        System.Threading.Interlocked.Exchange(ref sessionEvent, 2);
        foreach (int w in Wait("a plain unlock: welcome back", () => (Fits(Mind.On.Back) || clip == Act.Glad) && said == "back", 2500)) yield return w;
        yield return 600; Play(Act.Idle, null);

        // ------------------------------------------------------------ the rest
        Section("full screen, special days, sizes, personalities");
        trialScreen = true;
        foreach (int w in Wait("a full-screen program: she hides", () => hiddenByQuiet, 2000)) yield return w;
        trialScreen = false;
        foreach (int w in Wait("it ends: she is back", () => !hiddenByQuiet, 2000)) yield return w;
        said = null; occasion = "birthday";
        Play(Act.Greet, null);
        foreach (int w in Wait("on the user's birthday the hello is followed by congratulations", () => clip == Act.Celebrate && said == "birthday", 14000)) yield return w;
        Expect("said once", occasion == null);
        milestone = 30;
        Play(Act.Greet, null);
        foreach (int w in Wait("a round number of days together: a heart", () => clip == Act.Heart && milestone == 0, 14000)) yield return w;
        Play(Act.Work, null);
        foreach (int height in new[] { 300, 900, 420, DefaultHeight }) {
            SetHeight(height);
            yield return 500;
            Expect("resized to " + Height + " px: drawn and inside the screen", Inside() && Width == Height * 2 / 3 && painted >= 0);
        }
        Play(Act.Idle, null);
        for (int i = 0; i < Mind.Personalities.Length; i++) {
            mind.Select(i);
            TapOn(Zone.Body, 1);
            int k = i;
            foreach (int w in Wait("personality " + k + " answers a tap", () => clip != Act.Idle && clip >= 1 && clip <= Act.Count, 1500)) yield return w;
            yield return 400; Play(Act.Idle, null); yield return 200;
        }

        // ------------------------------------------------------------ helpers in the background
        Section("helpers working on in the background");
        string bgDir = Path.GetDirectoryName(trialSession), bg = Path.Combine(bgDir, "bg.jsonl"), bgSub = Path.Combine(bgDir, "bg", "subagents");
        Directory.CreateDirectory(bgSub);
        string bgHead = "{\"parentUuid\":\"x\",\"isSidechain\":false,";
        mind.Select(Mind.Dynamic); mind.Settle(); finished = 0; Play(Act.Idle, null); yield return 300;
        File.AppendAllText(bg, bgHead + UserEntry + "\n");
        foreach (int w in Wait("a task that will hand work to helpers starts", () => agents.Busy && clip == Act.Think, 4000)) yield return w;
        File.AppendAllText(bg, bgHead + "\"message\":{\"content\":[{\"type\":\"tool_use\",\"name\":\"Agent\"}],\"stop_reason\":\"tool_use\"},\"type\":\"assistant\"}\n");
        foreach (string id in new[] { "t1", "t2" }) {
            File.WriteAllText(Path.Combine(bgSub, "agent-" + id + ".meta.json"), "{\"agentType\":\"general-purpose\"}");
            File.WriteAllText(Path.Combine(bgSub, "agent-" + id + ".jsonl"), "{}\n");
        }
        File.AppendAllText(bg, bgHead + "\"type\":\"user\",\"message\":{\"content\":[{\"type\":\"tool_result\"}]}}\n");
        foreach (int w in Wait("she works alongside", () => clip == Act.Work, 16000)) yield return w;
        said = null;
        File.AppendAllText(bg, bgHead + EndEntry + "\n");
        foreach (int w in Wait("the session's turn ends but its helpers work on: she says so", () => said == "team_on", 9000)) yield return w;
        Expect("and stays at her laptop, with nothing celebrated", clip == Act.Work && agents.Busy && agents.Helpers == 2 && finished == 0);
        auto = true; trialIdle = 150000; taskEnd = clock.ElapsedMilliseconds - 3600000;
        foreach (int w in Stay("left alone meanwhile she keeps working: no boredom, no sleep", () => clip == Act.Work && !asleep, 6000)) yield return w;
        trialIdle = 0; auto = false; nextTeamNews = 0; said = null;
        File.WriteAllText(Path.Combine(bgSub, "agent-t1.meta.json"), "{\"agentType\":\"general-purpose\",\"finished\":true}");
        foreach (int w in Wait("one helper finishes: a word about it, and she works on", () => said == "team_one" && clip == Act.Work, 9000)) yield return w;
        File.WriteAllText(Path.Combine(bgSub, "agent-t2.meta.json"), "{\"agentType\":\"general-purpose\",\"finished\":true}");
        said = null; yield return 4500;
        Expect("the last helper finishes: she waits for the session's closing words", clip == Act.Work && agents.Busy && agents.Helpers == 0 && finished == 0);
        File.AppendAllText(bg, bgHead + "\"message\":{\"role\":\"user\",\"content\":\"" + new string('n', 900) + "\"},\"origin\":{\"kind\":\"task-notification\"},\"type\":\"user\"}\n");
        yield return 1200;
        Expect("the session wakes to sum up: no new start", clip == Act.Work && said == null);
        File.AppendAllText(bg, bgHead + EndEntry + "\n");
        foreach (int w in Wait("it ends: one celebration for the whole job", () => Pleased && said == "team_done" && finished == 1, 9000)) yield return w;
        foreach (int w in Wait("and then she stands", () => clip == Act.Idle && !agents.Busy, 16000)) yield return w;

        // ------------------------------------------------------------ her feelings
        Section("her feelings");
        mind.Select(Mind.Dynamic); mind.Settle(); Play(Act.Idle, null); yield return 300;
        Expect("at rest on an ordinary afternoon she is calm", mind.Feeling == Mind.Band.Calm && mind.Best(false) == Mind.Family.Calm);
        mind.Put(Mind.Irk, 60);
        TapOn(Zone.Body, 1);
        foreach (int w in Wait("still cross, she answers a tap crossly", () => In(Act.Scold, Act.Pout, Act.Huff), 1500)) yield return w;
        yield return 500; Play(Act.Idle, null);
        mind.Put(Mind.Irk, 80); said = null;
        Answer(mind.Stroke(clock.ElapsedMilliseconds), "stroke"); yield return 300;
        Expect("stroking her while she is cross: she pouts, but it soothes her, and she says so", clip == Act.Pout && said == "stroke" && saidTone == "cross" && mind.Get(Mind.Irk) < 50);
        foreach (int w in Wait("... and then she gives in and lets herself be stroked", () => clip == Act.Pat, 8000)) yield return w;
        yield return 500; mind.Settle(); Play(Act.Idle, null);
        mind.Put(Mind.Company, 85); mind.Put(Mind.Bond, 40);
        Expect("left alone for hours, she misses the user", mind.Feeling == Mind.Band.Lonely);
        System.Threading.Interlocked.Exchange(ref sessionEvent, 1);
        yield return 1000; said = null;
        System.Threading.Interlocked.Exchange(ref sessionEvent, 2);
        foreach (int w in Wait("and welcomes them back with open arms and warmer words", () => clip == Act.Glad && said == "back" && saidTone == "lonely", 2500)) yield return w;
        Expect("the return is what moved her, and the panel can say so", mind.CauseCount > 0 && mind.CauseAt(0).Ev == Mind.Ev.Back && mind.Get(Mind.Company) < 85);
        yield return 600; mind.Settle(); mind.Put(Mind.Bond, 20); Play(Act.Idle, null);
        for (int i = 1; i <= 3; i++) {
            Entry(UserEntry);
            foreach (int w in Wait("failure " + i + " of three: the task starts", () => agents.Busy, 4000)) yield return w;
            yield return 500; said = null;
            Entry(ErrorEntry);
            bool third = i == 3;
            foreach (int w in Wait(third ? "the third failure in a row: now she is cross about it" : "failure " + i + ": she is sorry",
                () => !agents.Busy && (third ? clip == Act.Scold && said == "fail_cross" : Fits(Mind.On.Failed) && said == "fail"), 4000)) yield return w;
            yield return 500;
        }
        Entry(UserEntry);
        foreach (int w in Wait("one more try", () => agents.Busy, 4000)) yield return w;
        yield return 500; said = null;
        Entry(EndEntry);
        foreach (int w in Wait("it works at last: relief, taken in quietly after so much anger", () => !agents.Busy && In(Act.Pleased, Act.Away) && said == "relief" && saidTone == "cross", 4000)) yield return w;
        Expect("the panel's first cause is the finished task", mind.CauseAt(0).Ev == Mind.Ev.TaskDone);
        // The same news in every feeling: clip and words both go by the feeling she had when it came.
        string[] colours = { "up", "low", "sleepy", "cross" }; int[] levels = { Mind.Joy, Mind.Joy, Mind.Energy, Mind.Irk }, amounts = { 85, 14, 96, 90 };
        int[] bands = { Mind.Band.Excited, Mind.Band.Sad, Mind.Band.Tired, Mind.Band.Cross };
        for (int i = 0; i < colours.Length; i++) {
            int n = i;
            Func<bool> put = () => { mind.Settle(); mind.Put(levels[n], amounts[n]); return mind.Feeling == bands[n]; };
            Expect(Mind.Band.English[bands[n]] + ": she feels it", put());
            said = null; trialThing = Happenings.Killed; nextGlad = 0; kills = 1;
            foreach (int w in Wait("a kill while " + Mind.Band.English[bands[n]] + ": an answer of that feeling, in its words", () => Fits(Mind.On.Kill) && said == "kill" && saidTone == colours[n], 2000)) yield return w;
            yield return 500; put(); said = null; trialThing = Happenings.Offline;
            foreach (int w in Wait("the internet is gone while " + Mind.Band.English[bands[n]], () => Fits(Mind.On.BadNews) && said == "offline", 2000)) yield return w;
            yield return 500; put(); Play(Act.Idle, null); yield return 200; TapOn(Zone.Body, 2);
            foreach (int w in Wait("two taps while " + Mind.Band.English[bands[n]], () => Fits(Mind.On.Two), 1500)) yield return w;
            yield return 500; Play(Act.Idle, null); yield return 200;
        }
        mind.Settle(); mind.Put(Mind.Irk, 90);
        System.Threading.Interlocked.Exchange(ref sessionEvent, 1);
        yield return 1000; said = null;
        System.Threading.Interlocked.Exchange(ref sessionEvent, 2);
        foreach (int w in Wait("the user is back while she is cross: she turns away", () => clip == Act.Away && said == "back" && saidTone == "cross", 2500)) yield return w;
        foreach (int w in Wait("... and waves a little after all", () => clip == Act.GreetBrief, 8000)) yield return w;
        yield return 500; Play(Act.Idle, null);

        // A sad story, and what she does between two stories and at her laptop.
        mind.Settle(); mind.Put(Mind.Joy, 14); auto = true; trialGlimpse = true; SetPace(1, clock.ElapsedMilliseconds); Hush(); said = null; yield return 200;
        Play(SceneStart(Scenes.Find("blue_sigh"), clock.ElapsedMilliseconds, out storyWords), storyWords);
        Expect("sad: she sighs on her stool", clip == Act.Sigh && scene != null);
        Scene sadOne = scene;
        foreach (int w in Wait("then stays there, her eyes elsewhere", () => clip == Act.Stare && scene != null, 12000)) yield return w;
        foreach (int w in Stay("held for a good while, with no restart", () => clip == Act.Stare, 15000)) yield return w;
        foreach (int w in Wait("the story ends", () => scene == null, 20000)) yield return w;
        Expect("told in order, and she stays seated instead of standing up with a smile", sceneDone && ToldInOrder(sadOne) && clip == Act.Stare);
        TapOn(Zone.Body, 2);
        foreach (int w in Wait("two taps reach her there too: a small smile", () => In(Act.Warm, Act.PatBrief), 1500)) yield return w;
        ClipFresh(); Keys(C, ClipWatch.Ctrl); Changed(ClipWatch.Text);
        foreach (int w in Stay("a copy right after a touch does not cut her answer short", () => In(Act.Warm, Act.PatBrief), 1000)) yield return w;
        ClipFresh();
        yield return 500; Play(Act.Idle, null); mind.Settle(); SetPace(2, clock.ElapsedMilliseconds); nextGlimpse = 0;
        foreach (int w in Wait("between two stories: a short look of her own", () => glancing && Array.IndexOf(Mind.Looks(Mind.Side.Calm), clip) >= 0, 16000)) yield return w;
        foreach (int w in Wait("... and she stands again", () => clip == Act.Idle && !glancing, 26000)) yield return w;       // a calm look may last up to 22 seconds
        auto = false; SetPace(0, clock.ElapsedMilliseconds); Entry(UserEntry);
        foreach (int w in Wait("a task: to the laptop", () => clip == Act.Work, 20000)) yield return w;
        // A look that suits her feeling used to cut into the film here: a jump to another of its frames, and to its first one after it.
        yield return 500; mind.Put(Mind.Irk, 90);
        foreach (int w in Stay("her feeling turns while she works: the film of her work runs on without a cut", () => clip == Act.Work, 8000)) yield return w;
        mind.Settle(); trialGlimpse = false; Entry(StopEntry);
        foreach (int w in Wait("the task is stopped", () => !agents.Busy && clip == Act.Idle, 5000)) yield return w;
        foreach (int w in Extras(area)) yield return w;
        TogglePanel(moodLine); yield return 2500;
        Expect("the feelings panel opens and draws", panel != null && !panel.IsDisposed && panel.Visible);
        TogglePanel(moodLine);
        yield return 400; mind.Settle(); Play(Act.Idle, null);
        Expect("nothing is left held or sliding", !down && !dragging && !gliding && carry == Carry.None);
    }
}
