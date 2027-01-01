using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

/// <summary>
/// The desktop window: it plays the clip the behaviour asks for and turns mouse input into events.
/// Playback (this file), behaviour (Behaviour.cs) and input (Input.cs) are kept apart.
/// </summary>
sealed partial class Azusa : Form {
    const int FadeMs = 165;                 // cross-fade between two clips
    int fadeMs = FadeMs;                    // ... and of the fade that is running: getting up from the ground takes longer
    const int Lookahead = 6;                // frames prepared ahead of the playhead
    const int MinHeight = 200, MaxHeight = 1152, DefaultHeight = 564;
    const long CacheBytes = 128L << 20;
    static readonly string dir = AppDomain.CurrentDomain.BaseDirectory;

    readonly Clip[] clips = new Clip[Act.Count + 1];
    readonly Stopwatch clock = Stopwatch.StartNew();
    // A trial draws the same numbers every time, so a failure can be seen again.
    readonly Random random = Environment.GetEnvironmentVariable("AZUSA_TRIAL") != null ? new Random(20240) : new Random();
    readonly Random poses = Environment.GetEnvironmentVariable("AZUSA_TRIAL") != null ? new Random(7) : new Random();      // where her standing begins; apart, so that nothing else depends on how often she stood
    readonly Settings settings = new Settings(Path.Combine(dir, "settings.txt"));
    readonly Mind mind;
    Agents agents = new Agents(false);      // follows nothing until the settings are read (FollowHelpers)
    readonly Ambient ambient = new Ambient();
    readonly Bubble bubble = new Bubble();
    readonly Scratch scratch = new Scratch();       // for the one frame decoded on this thread after a resize
    readonly int[] want = new int[Lookahead + 1];
    Player player; Pacer pacer; Native.Surface surface;

    // Playback state.
    int clip = Act.Idle;        // what is playing
    long begin;                 // clock time of its first frame
    int painted = -1;           // the frame held in "current": clip << 16 | frame
    byte[] current = new byte[0], previous = new byte[0];
    long fadeFrom = -1;         // start of the cross-fade from "previous", or -1
    bool dirty, hasImage, paused, hiddenByQuiet;
    long frozenAt = -1, danceUntil;
    int top, headX;             // where her head is in the window, from the shown frame
    int anchorTop, anchorX;     // where the speech bubble points

    public Azusa() {
        // The title is shown nowhere and stays the same whatever she is called: the installer finds her window by it.
        Text = Tongue.Latin; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false; TopMost = true;
        for (int i = 1; i <= Act.Count; i++) clips[i] = i > Act.Files ? clips[Act.Source(i)]       // a short movement is played from the file it is a piece of
            : new Clip(Path.Combine(dir, "assets", i.ToString("00") + ".az"), Path.Combine(dir, "layout.txt"));
        mind = new Mind(random);
        LoadState();
        BuildMenu();
        HookInput();
        // Windows asks every program before it shuts down, and may be told no by another one: then she goes on as before.
        FormClosing += (s, e) => { if (e.CloseReason == CloseReason.WindowsShutDown) SaveState(); };
        FormClosed += delegate { Shutdown(); };
    }

    protected override CreateParams CreateParams {
        get {   // layered (per-pixel alpha), no taskbar button, and a click on her never takes focus from your work
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE;
            return cp;
        }
    }
    protected override bool ShowWithoutActivation { get { return true; } }

    protected override void OnShown(EventArgs e) {
        base.OnShown(e);
        pacer = new Pacer(Handle, clock);
        if (trialDir == null) Native.WatchDisplay(Handle);
        player = new Player(clips, CacheBytes, clock, delegate { Pacer p = pacer; if (p != null) p.Now(); });
        ApplySize();
        MakeTrayIcon();
        string prefsDir = Environment.GetEnvironmentVariable("AZUSA_PREFS");     // a folder: draw the settings pages into it and leave
        if (prefsDir != null) BeginInvoke((Action)delegate { try { DrawWindows(prefsDir); } catch (Exception error) { Log.Write("settings", error); } Close(); });
        Play(Act.Greet, null);
        // Starting the program is the user coming back: without this she went on missing them for most of an hour after every night.
        bool missed = trialDir == null && mind.ClosedSeconds >= 600 && mind.Feeling == Mind.Band.Lonely;
        if (trialDir == null && mind.ClosedSeconds >= 600) mind.Feel(Mind.Ev.Back);
        bool toned;
        if (trialDir == null && days <= 1 && settings.Text("met", "") == "") { settings.Set("met", 1); Say(Lines.Pick("meet", random)); }          // the very first time she says who she is
        else if (missed) Say(Lines.Pick("back", "lonely", random, out toned)); else Say(Lines.Greeting(random));
        greetingUntil = clock.ElapsedMilliseconds + 5000;
        SetEvents(events);
        StartTrial();
    }

    /// <summary>The settings pages and the mood panel in both languages, as pictures: "ar" and "en" in this folder.</summary>
    void DrawWindows(string folder) {
        bool was = Tongue.English;
        foreach (bool english in new[] { false, true }) {
            Tongue.English = english;
            string place = Path.Combine(folder, english ? "en" : "ar"); Directory.CreateDirectory(place);
            using (SettingsWindow w = MakeSettings()) w.SaveTo(place);
            using (var small = new MoodPanel(mind, days) { Leaning = mind.Best(false), Story = Scenes.All[0].Arabic })
            using (var shot = new Bitmap(small.Width, small.Height)) { small.CreateControl(); small.DrawToBitmap(shot, new Rectangle(Point.Empty, shot.Size)); shot.Save(Path.Combine(place, "panel.png")); }
            SaveMenu(place);
        }
        Tongue.English = was;
    }

    /// <summary>The menu and the two lists that open beside it, as pictures: as it opens, and with a line under the pointer, the panel open and she paused.</summary>
    void SaveMenu(string place) {
        ContextMenuStrip old = menu; ToolStripMenuItem line = moodLine;
        BuildMenu();
        Shot(menu, Path.Combine(place, "menu.png"));
        var moves = (ToolStripMenuItem)menu.Items[2];
        Shot(moves.DropDown, Path.Combine(place, "menu_moves.png"));
        Shot(((ToolStripMenuItem)moves.DropDownItems[moves.DropDownItems.Count - 1]).DropDown, Path.Combine(place, "menu_short.png"));
        moodLine.Checked = true; ((ToolStripMenuItem)menu.Items[6]).Checked = true; menu.Items[3].Select();
        Shot(menu, Path.Combine(place, "menu_lit.png"));
        File.WriteAllText(Path.Combine(place, "menu.txt"), "corners rounded by Windows: " + PetMenu.RoundedByWindows);
        menu.Dispose(); menu = old; moodLine = line;
    }

    static void Shot(ToolStripDropDown list, string file) {
        IntPtr made = list.Handle;          // it was never shown: this makes its window
        list.PerformLayout();
        Size size = list.GetPreferredSize(Size.Empty);
        list.Size = size;
        using (var shot = new Bitmap(size.Width, size.Height)) { list.DrawToBitmap(shot, new Rectangle(Point.Empty, size)); shot.Save(file); }
    }

    bool displayOff;                    // Windows turned the display off: nobody sees her, so nothing is drawn

    protected override void WndProc(ref Message m) {
        if (m.Msg == Native.WM_POWERBROADCAST && (int)m.WParam == Native.PBT_POWERSETTINGCHANGE && m.LParam != IntPtr.Zero) {
            // The setting's identifier (16 bytes), the length of its value (4), the value: 0 off, 1 on, 2 dimmed.
            try { displayOff = System.Runtime.InteropServices.Marshal.ReadInt32(m.LParam, 20) == 0; } catch (Exception) { displayOff = false; }
            if (!displayOff && pacer != null) pacer.Now();
        }
        if (m.Msg == 0x7E) { screenChanged = true; screenAt = clock.ElapsedMilliseconds; }        // WM_DISPLAYCHANGE: a monitor came or went, or its resolution changed (see Refit)
        if (m.Msg != Native.WM_TICK) { base.WndProc(ref m); return; }
        if (pacer == null) return;          // a tick that was still queued when she was closed
        long next = clock.ElapsedMilliseconds + 100;
        try { next = Tick(); }
        catch (Exception error) { Log.Write("tick", error); }
        finally { if (pacer != null) pacer.Next(next); }
    }

    const long UnseenMs = 60000;
    long nextTidy;                          // not before this are frames that were dropped given back to the computer again
    long unseenAt = -1;                     // since when nobody can see her (-1: she is seen; the largest number: her frames are given back)

    /// <summary>One step of everything. Returns the clock time at which the next step is needed.</summary>
    long Tick() {
        long now = clock.ElapsedMilliseconds;
        if (paused) return Paused(now);
        if (frozenAt >= 0) { resumed = true; long slept = now - frozenAt; begin += slept; swingAt += slept; danceUntil += slept; fightHoldUntil += slept; holdUntil += slept; stoodAt += slept; nextSelf += slept; if (pauseUntil > 0) pauseUntil += slept; frozenAt = -1;      // the pause is taken out of every clock a clip runs on
            happenings.Forget(); ambient.TakePowerEvent();
            // Locked and unlocked again meanwhile: that is no return any more.
            if (System.Threading.Interlocked.CompareExchange(ref sessionEvent, 0, 2) == 2) { locked = false; if (clipWatch != null) clipWatch.Refresh(); }
            if (stoppedShort) { stoppedShort = false; Play(Rest(), null); }
        }
        Demo(now);
        RunTrial(now);
        if (pacer == null) return now + 1000;      // closed during this very step (the end of a trial or a demo): nothing more is looked at or drawn
        WatchPress(now);
        Think(now);
        if (displayOff && Idle() < 3000) displayOff = false;      // the user is back at the mouse or keys: the display is on, whether or not Windows said so
        if (hiddenByQuiet || locked || displayOff) {        // nobody can see her: nothing is drawn, and after a minute her frames are given back
            if (unseenAt < 0) unseenAt = now;
            else if (unseenAt != long.MaxValue && now - unseenAt > UnseenMs) { unseenAt = long.MaxValue; player.Forget(); }
            return now + 450;
        }
        unseenAt = -1;
        bool moving = Glide(now) | Fit();
        RestWhileLed(now);

        bool ended;
        int frame = Playhead(now, out ended);
        bool still = false;             // this very step is a calm moment of her standing
        bool reached = ended;           // the clip really came to its end (and was not only cut short by the lines below)
        if (clip == Act.Idle) {         // the standing loop is long: its calm moments are moments to decide, too
            int calm = Act.CalmPassed(frame);
            if (calm != calmSeen) { calmSeen = calm; if (calm > 0) ended = still = true; }
        }
        // Begun in the middle of its clip, standing comes to such a moment sooner: she stands a while all the same, and runs on over the end of the loop.
        if (ended && clip == Act.Idle && now - stoodAt < Act.StandMs) {
            if (reached) { begin = FrameTime(clips[clip].Count); frame = Playhead(now, out ended); }
            ended = false;
        }
        if (!ended && scene != null && clip == Act.Idle && pauseUntil > 0 && now >= pauseUntil) ended = true;     // the pause inside a story is over
        if (ended) {
            string line;
            int next = Next(now, out line);
            // Standing that goes on standing is not started again: its clip is a true loop, so it runs
            // straight on into its first frame, with no fade. In the middle of the loop there is nothing to do at all
            // (setting its start to the end of the pass would throw her back to the first frame and hold her there).
            if (next == Act.Idle && clip == Act.Idle && line == null && !walkBlocked) { if (reached) begin = FrameTime(clips[clip].Count); }
            else if (nextAnswers) Answer(next, line);
            else Play(next, line);
            sceneOwn = nextAnswers = false;
            frame = Playhead(now, out ended);
        }
        if (Act.IsWalk(clip) && !down) Walk(frame);
        Present(now, frame);
        Request(now, frame);
        // With the sword raised, the highest thing in the picture is the blade: the bubble stays where her head was.
        // The same with the bow, the ribbons and the shield: only at their calm beginning and end is her head the top of the picture.
        bool armed = clip == Act.Bow || clip == Act.Ribbons || (clip == Act.Shield && Act.Shield != 0);
        if (armed ? shown <= 8 || shown >= clips[clip].Count - 8 : clip != Act.Fight || shown <= 8 || shown >= 209) { anchorX = headX; anchorTop = top; }
        // Where the screen ends matters only while there is a bubble to keep on it (asking costs a little, 24 times a second).
        bool fading = bubble.Update(now, new Point(Left + anchorX, Top + anchorTop), bubble.Active ? Screen.FromRectangle(Bounds).WorkingArea : Rectangle.Empty);

        Snapshot(now, frame);
        if (still && clip == Act.Idle && fadeFrom < 0 && !down && !moving && !bubble.Active && now >= nextTidy && player.Slack) { nextTidy = now + 60000; player.Tidy(); }

        long due = swingDir != 0 ? swingAt + ((long)(Math.Abs(frame - swingFrame) + 1) * 1000 + Clip.Fps - 1) / Clip.Fps : FrameTime(frame + 1);
        if (Led) due = now + 16;                // her stride follows the hand, not the clock: by the clock the next frame would always be overdue
        if (fadeFrom >= 0 || moving || fading) due = Math.Min(due, now + 10);
        return Math.Min(due, now + (down ? 16 : 120));
    }

    bool stoppedShort;                      // the pause began while she was in the hand or flying: there is nothing to go on with afterwards
    bool filmGone;                          // ... and the film she sat beside when it began has left the full screen since
    long pausedLook;

    /// <summary>
    /// One step of a pause: she stands as she is and answers nothing. She can be moved, a press is let go of, and she makes room
    /// for a program that takes the whole screen; nothing else.
    /// </summary>
    long Paused(long now) {
        if (frozenAt < 0) {
            if (InHand) stoppedShort = true;
            gliding = hardThrow = dazed = false; bumps = 0; tapDue = 0; taps = 0;
            bubble.Dismiss();
            if (fadeFrom >= 0) { fadeFrom = -1; dirty = true; }         // she stops in one picture, not between two
            if (!hiddenByQuiet) Present(now, -1);
            frozenAt = now; pausedLook = 0; filmGone = false;
        }
        if (down) WatchPress(now);
        if (now >= pausedLook) {
            pausedLook = now + 500;
            int screen = ScreenNow();
            bool self = trialDir == null && Native.OwnFront();          // her own menu or panel is in front: nothing is decided from that
            bool full = screen >= 2 && screen <= 4;
            if (!full) filmGone = true;
            bool away = quiet && full && (!filming || filmGone) && !(Playing && clickThrough);        // in a match she was already part of she stays: clicks pass through her
            if (!self && away != hiddenByQuiet) StepAside(away);
        }
        if (hiddenByQuiet || displayOff || sessionEvent == 1) {         // unseen for a minute: her frames are given back here too
            if (unseenAt < 0) unseenAt = now;
            else if (unseenAt != long.MaxValue && now - unseenAt > UnseenMs) { unseenAt = long.MaxValue; player.Forget(); }
        }
        else unseenAt = -1;
        if (trialDir != null) { RunTrial(now); if (pacer == null) return now + 1000; if (!paused) return now; }
        return now + (down || trialDir != null ? 50 : 250);
    }

    // ------------------------------------------------------------------ playhead

    /// <summary>True while the looping part of the current clip should keep repeating.</summary>
    bool Holding(long now) {
        if (now < holdUntil) return true;
        switch (clip) {
            case Act.Work: return Working && Lead() == FocusHelper;
            case Act.Sleep: return asleep;
            case Act.Sit: return Awaiting;
            case Act.Read: return readPhase && scene == null && Lead() == FocusAuto && !Awaiting;
            case Act.Drag: return dragging || gliding;
            case Act.Dance: return music && ambient.Music && now < danceUntil;
            case Act.Watch: return Watching && Lead() != FocusHelper && Lead() != FocusGame;
            case Act.Fight: return Playing && Lead() == FocusGame && now < fightHoldUntil;
            case Act.Hourglass: return PlayerDead;        // she waits on the ground for as long as the player is dead
        }
        return false;
    }

    /// <summary>True while she is being led along the ground and is walking (not resting).</summary>
    bool Led { get { return down && carry == Carry.Walk && Act.IsWalk(clip); } }


    /// <summary>The frame of the current clip that belongs to this moment.</summary>
    int Playhead(long now, out bool ended) {
        int count = clips[clip].Count, first, end, from, to, low, high;
        Act.Range(clip, count, out first, out end);
        if (Led) { ended = false; return LedFrame(); }      // led by the hand: the stride follows the distance, not the clock
        bool swing = Swings(now, out low, out high);
        if (swingDir != 0 && !swing) {                      // the hold is over: the clip plays on forward from where it is
            begin = now - (long)(shown - first) * 1000 / Clip.Fps;
            swingDir = 0;
        }
        int frame = first + (int)((now - begin) * Clip.Fps / 1000);
        bool turned = false;
        if (swingDir == 0 && swing && frame > high) {       // reached the far end for the first time: turn back
            swingDir = -1; swingFrame = high; swingAt = begin + (long)(high - first) * 1000 / Clip.Fps;
            turned = true;
        }
        while (swingDir != 0) {
            frame = swingFrame + swingDir * (int)((now - swingAt) * Clip.Fps / 1000);
            if (frame >= low && frame <= high) {
                ended = turned && clip == Act.Idle;         // each turn is a moment to decide what to do next
                return shown = frame;
            }
            int edge = swingDir < 0 ? low : high;
            swingAt += (long)Math.Abs(edge - swingFrame) * 1000 / Clip.Fps;
            swingFrame = edge; swingDir = -swingDir; turned = true;
        }
        if (!swing && Act.Loop(clip, count, out from, out to) && Holding(now) && frame >= to) {
            frame = from + (frame - to) % (to - from);
            // Re-anchor the clip so that, when the hold ends, it simply plays on from here to its end.
            begin = now - ((long)(frame - first) * 1000 + Clip.Fps - 1) / Clip.Fps;
        }
        bool holds = Holding(now);
        if (holds) held = true;
        int skip = holds ? -1 : Act.Skip(clip, frame, held);
        if (skip >= 0) {                                    // the reading is over: straight to putting the book away (or the cut of a short movement)
            FadeFromHere(now);
            frame = since = skip; begin = now - ((long)(frame - first) * 1000 + Clip.Fps - 1) / Clip.Fps;
        }
        int brief = Act.Unheld(clip);
        ended = frame >= end || walkBlocked || (brief > 0 && !holds && (held || frame - first >= brief));
        return shown = Math.Max(first, Math.Min(frame, end - 1));
    }

    bool held;                          // the current clip has been held (see Holding) since it began
    long holdUntil;                     // the clip is held until this time because whoever started it asked for that (see Hold)
    bool second;                        // the clip that is about to begin is the second half of her answer (see Next)
    int holdNext;                       // ... for this many milliseconds, for the clip that is about to begin
    int standAt;                        // the frame at which she will begin to stand the next time: known early, so that it is decoded early
    long stoodAt;                       // when the present standing began
    int since;                          // the first frame of this clip, or the one it last jumped to: nothing before it is shown in its place
    int calmSeen;                       // how many of standing's calm frames this pass of its loop has gone by
    int swingDir, swingFrame, shown;    // direction of a clip that is swinging (0: playing normally), its last turning frame, the frame last asked for
    long swingAt;                       // clock time of that turn
    int fightLow, fightHigh;            // the still pose this round of sword practice lingers in (0, 0: none)
    long fightHoldUntil, fightCutAt, fightRestUntil;

    /// <summary>True when the current clip repeats by swinging between two frames right now.</summary>
    bool Swings(long now, out int low, out int high) {
        if (clip == Act.Fight) { low = fightLow; high = fightHigh; return fightHigh > fightLow && Holding(now); }
        return Act.Swing(clip, clips[clip].Count, out low, out high) && (clip == Act.Idle || Holding(now));
    }

    long FrameTime(int frame) {
        int first, end;
        Act.Range(clip, clips[clip].Count, out first, out end);
        return begin + ((long)(frame - first) * 1000 + Clip.Fps - 1) / Clip.Fps;
    }

    /// <summary>What is on screen now fades into whatever is drawn next.</summary>
    unsafe void FadeFromHere(long now) {
        if (hasImage && surface != null) {
            Marshal.Copy((IntPtr)surface.Bits, previous, 0, previous.Length);
            fadeFrom = now; fadeMs = FadeMs;
        }
    }

    /// <summary>
    /// The clip that begins next lasts this long (ms, counted from its beginning), then plays on to its end. For the clips
    /// that can be held (Act.CanHold); the others are played once through as ever. A step of a story calls this before it
    /// returns its clip, whatever else begins instead takes the wish with it.
    /// </summary>
    void Hold(int ms) { holdNext = ms; }

    /// <summary>Starts a clip, cross-fading from whatever is on screen. "line" is a key of Lines or null.</summary>
    unsafe void Play(int next, string line) {
        long now = frozenAt >= 0 ? frozenAt : clock.ElapsedMilliseconds;      // while she is paused her time stands still: the pause is added to it when it ends
        bool own = sceneOwn;                    // the next step of the story she is telling; anything else ends the story
        sceneOwn = false;
        if (scene != null && !own) EndScene(now);
        if (frozenAt >= 0) stoppedShort = false;        // chosen by the user during the pause: that is what she goes on with
        FadeFromHere(now);
        // From the fall into the waiting she hardly moves; from the ground to her feet is a long way for a fade.
        if (Fallen) fadeMs = next == Act.Hourglass || next == Act.Defeat ? 250 : 600;
        // News that is not the match's (a finished task, the charger) may take her from the ground for a moment: while the player
        // is dead she lies down again after it.
        if (next == Act.Defeat) fallen = true; else if (next != Act.Hourglass) fallen = fallen && (down || PlayerDead);
        if (clip == Act.Fight && next != Act.Fight && shown < 209) fightCutAt = now;     // the sword practice was cut short
        clip = next; begin = now; painted = -1; swingDir = 0; plays++; held = false; calmSeen = 0;
        int hold = holdNext > 0 && Act.CanHold(next) ? holdNext : Act.Linger(next), end;
        holdNext = 0; holdUntil = hold > 0 ? now + hold : 0;
        Act.Range(next, clips[next].Count, out since, out end);
        if (next == Act.Idle) {
            stoodAt = now; since = standAt; calmSeen = Act.CalmPassed(standAt);
            begin = now - (standAt * 1000L + Clip.Fps - 1) / Clip.Fps;
            standAt = Act.StandFrom[poses.Next(Act.StandFrom.Length)];
        }
        if (next == Act.Fight) {
            // Sword practice never turns back inside a stroke: it only lingers, swaying, in one of its two
            // still poses (sword held high, or standing at ease), and then plays on to its end.
            bool back = fightCutAt > 0 && now - fightCutAt < 30000;      // cut short a moment ago: she picks up at ease, not from the opening again
            int pose = back || trialDir != null ? 1 : random.Next(3);
            fightLow = pose == 1 ? 212 : pose == 2 ? 140 : 0; fightHigh = pose == 1 ? 234 : pose == 2 ? 168 : 0;
            if (back) begin = now - 212L * 1000 / Clip.Fps;
            fightHoldUntil = fightHigh == 0 ? 0 : begin + fightHigh * 1000L / Clip.Fps + (trialDir != null ? 2500 : 2500 + random.Next(3500));
            fightCutAt = 0;
        }
        bool half = second; second = false;                 // the second half of an answer is still that answer
        follow = 0; answering = half && answering; glancing = glimpse && !own; glimpse = false;
        helloShown = !own && !glancing && ((half && helloShown) || next == Act.Greet || next == Act.Glad || (next == Act.GreetBrief || next == Act.Away || next == Act.Glance) && line != null) && (half || line == null || line == "back" || line == "missed");
        if (next == Act.Paste) pasteNext = false;    // the note is stuck. What cuts the writing short does not undo the paste: it follows (see Next)
        asleep = next == Act.Sleep; walkBlocked = false; walkOrigin = Left;
        if (next == Act.Dance) danceUntil = now + 3L * clips[next].Count * 1000 / Clip.Fps - 300;
        mind.Record(next, now, own);
        RefreshPanel();
        if (line != null) Tell(line);
        if (pacer != null) pacer.Now();
    }

    void Say(string text) {
        if (!speech || text == null || hiddenByQuiet) return;
        text = text.Replace("{name}", Tongue.Renamed ? Tongue.Name : Tongue.Latin);        // she speaks English: her own name too
        long now = clock.ElapsedMilliseconds;
        shownEnd = now + 1700 + 60 * text.Length; shownNews = true;
        bubble.Say(text, now);
    }

    /// <summary>Tells the decoder which frames come next, following loops and the likely next clip.</summary>
    void Request(long now, int frame) {
        int c = clip, f = frame, first, end, from, to;
        Act.Range(c, clips[c].Count, out first, out end);
        bool loop = Act.Loop(c, clips[c].Count, out from, out to) && Holding(now);
        if (Led) { loop = true; from = first; to = first + Act.StrideFrames; }       // the stride repeats for as long as she is led
        int low = 0, high = 0, direction = swingDir;
        bool swing = false;
        if (!Led) swing = Swings(now, out low, out high);
        // When one frame takes longer to prepare than it is shown (on battery, at large sizes), only
        // every second or third frame is asked for. They are taken from a fixed grid, so the same frames
        // are wanted from one tick to the next and the skipped ones are really skipped.
        int step = player.Step(now), n = 0;
        for (int guard = 0; n <= Lookahead && guard < 64; guard++) {
            if ((f - first) % step == 0) want[n++] = Player.Key(c, f);
            if (swing) {            // forward to the far frame, then back and forth
                f += direction == 0 ? 1 : direction;
                if (f > high) { f = high - 1; direction = -1; } else if (direction < 0 && f < low) { f = low + 1; direction = 1; }
                continue;
            }
            f++;
            if (c == clip && !loop) { int skip = Act.Skip(c, f, held); if (skip >= 0) f = skip; }
            if (loop && f >= to) f = from;
            else if (f >= end) {
                c = clip == Act.Fight || (quietOn && QuietTurn(clip)) ? Act.Idle : Rest(); loop = false;
                Act.Range(c, clips[c].Count, out first, out end);
                f = c == Act.Idle && clip != Act.Idle ? standAt : first;
            }
        }
        player.Want(want, n);
    }

    // ------------------------------------------------------------------ drawing

    unsafe void Present(long now, int frame) {
        if (frame >= 0) {
            // The newest ready frame up to the playhead; while none of this clip is ready, keep what is shown.
            if (frame < since) since = 0;           // the loop has come round
            int key = player.PaintLatest(clip, frame, Math.Min(10, frame - since), painted < 0 ? -1 : Player.Key(clip, painted & 0xFFFF), current, ref top, ref headX);
            if (key >= 0) key = clip << 16 | (key & 0xFFFF);
            if (key >= 0 && key != painted) { painted = key; dirty = true; }
            if (painted < 0) return;
        }
        if (fadeFrom >= 0) {
            int mix = (int)((now - fadeFrom) * 256 / fadeMs);
            if (mix < 256) {
                fixed (byte* a = previous, b = current) Blend((uint*)a, (uint*)b, (uint*)surface.Bits, surface.Width * surface.Height, Math.Max(0, mix));
                Show(surface);
                hasImage = true;
                return;
            }
            fadeFrom = -1; dirty = true;
        }
        if (!dirty) return;
        Marshal.Copy(current, 0, (IntPtr)surface.Bits, current.Length);
        Show(surface);
        dirty = false; hasImage = true;
    }

    bool presentFailed;
    void Show(Native.Surface image) {
        if (image.Present(Handle, 255) || presentFailed) return;
        presentFailed = true;       // logged once, not 24 times a second
        Log.Write("present", new System.ComponentModel.Win32Exception());
    }

    /// <summary>out = a + (b - a) * mix / 256 on premultiplied pixels, two channels at a time.</summary>
    internal static unsafe void Blend(uint* a, uint* b, uint* output, int pixels, int mix) {
        uint m = (uint)mix, k = 256 - m;
        for (int i = 0; i < pixels; i++) {
            uint p = a[i], q = b[i];
            if ((p | q) == 0) { output[i] = 0; continue; }
            uint rb = ((p & 0x00FF00FF) * k + (q & 0x00FF00FF) * m) >> 8 & 0x00FF00FF;
            uint ag = ((p >> 8 & 0x00FF00FF) * k + (q >> 8 & 0x00FF00FF) * m) & 0xFF00FF00;
            output[i] = rb | ag;
        }
    }

    /// <summary>Rebuilds the drawing surface for the current window size and shows a frame straight away.</summary>
    void ApplySize() {
        if (player == null) return;
        if (surface != null) surface.Dispose();
        surface = new Native.Surface(Width, Height);
        surface.Clear();
        current = new byte[surface.Length]; previous = new byte[surface.Length];
        painted = -1; fadeFrom = -1; hasImage = false;
        player.Resize(Width, Height);
        try {   // one frame is decoded here so that resizing never shows an empty window
            bool ended;
            int frame = Playhead(frozenAt >= 0 ? frozenAt : clock.ElapsedMilliseconds, out ended);
            Frame f = clips[clip].Read(frame, Width, Height, scratch);
            for (int y = 0; y < f.H; y++) Buffer.BlockCopy(f.Pixels, y * f.W * 4, current, ((f.Y + y) * Width + f.X) * 4, f.W * 4);
            top = f.Top; headX = f.HeadX; dirty = true;
            Present(clock.ElapsedMilliseconds, -1);
        } catch (Exception error) { Log.Write("resize", error); }
        if (pacer != null) pacer.Now();
    }

    /// <summary>Changes her height, keeping her feet where they are.</summary>
    void SetHeight(int height) {
        Rectangle area = Screen.FromRectangle(Bounds).WorkingArea;
        height = Math.Max(MinHeight, Math.Min(Math.Min(MaxHeight, area.Height), height));
        if (height == Height) return;
        int width = height * 2 / 3;
        Bounds = Keep(new Rectangle(Left + Width / 2 - width / 2, Bottom - height, width, height));
        ApplySize();
    }

    /// <summary>A size chosen in the settings. Beside a film it is her own size that changes, for afterwards; her small seat stays as it is.</summary>
    void ChooseHeight(int height) {
        if (!homeSaved) { SetHeight(height); return; }
        height = Math.Max(MinHeight, Math.Min(Math.Min(MaxHeight, Screen.FromRectangle(home).WorkingArea.Height), height));
        int width = height * 2 / 3;
        home = Keep(new Rectangle(home.Left + home.Width / 2 - width / 2, home.Bottom - height, width, height));
    }

    bool screenChanged; long screenAt;      // when the screens last changed, or were last in use by a program
    /// <summary>After a change of the screens: she is not larger than the one she is on, and stands on it whole. Never while a program has the whole screen (a game may change the resolution for a while).</summary>
    void Refit() {
        SetHeight(Height);
        Rectangle kept = Keep(Bounds);
        if (kept.Location != Location && !gliding) Location = kept.Location;
    }

    /// <summary>What was just changed by hand (her place, her size) is written down within seconds, not only every five minutes.</summary>
    void SaveSoon() { nextSave = Math.Min(nextSave, clock.ElapsedMilliseconds + 3000); }

    // Her window is wider than she is: this much of its width is empty on either side of her while she walks, floats or stands, and
    // this much of its height above her. That part may lie beyond the edge of the screen, or she would stop well short of it.
    internal const double SideRoom = .18, TopRoom = .04;
    /// <summary>The space her window may move in on a screen, so that she herself reaches its edges.</summary>
    static Rectangle Reach(Rectangle area, int width, int height) {
        int side = (int)(width * SideRoom), above = (int)(height * TopRoom);
        return Rectangle.FromLTRB(area.Left - side, area.Top - above, area.Right + side, area.Bottom);
    }

    /// <summary>The empty share of the window beside her in this clip: in some she stretches her arms wider.</summary>
    internal static double Room(int clip) {
        if (clip == Act.Warm) return SideRoom;      // only the beginning of its film, before the arms open
        switch (Act.Source(clip)) {
            case Act.Heart: return .08;
            case Act.Greet: return .05;
            case Act.Celebrate: return .14;
            case Act.Dance: return .16;
            case 14: return .06;
            case 31: return .05;
            case 32: return .09;
            case 24: return .10;
            case 15: case 19: return .13;
            case Act.EmptyHand: return .16;
            case Act.Bow: case Act.Ribbons: case Act.Defeat: case Act.Hourglass: return 0;      // the bow, the ribbons and she herself lying down fill the window from side to side
            case 50: return 0;                // the shield, with its arrows
        }
        return SideRoom;
    }

    int fitX = int.MinValue, fitClip;
    /// <summary>At the edge of the screen and about to stretch out: she moves in a little, so that nothing of her is cut off. True while she moves.
    /// Not while a program has the whole screen or the screens have just changed: she would lose her place for good (see Refit).</summary>
    bool Fit() {
        if (down || gliding || screenChanged || wasBusy || (Left == fitX && clip == fitClip)) return false;
        Rectangle area = Screen.FromRectangle(Bounds).WorkingArea;
        int side = (int)(Width * Room(clip)), to = Math.Max(area.Left - side, Math.Min(area.Right - Width + side, Left)), off = to - Left;
        if (off != 0) Left += Math.Sign(off) * Math.Max(1, Math.Abs(off) / 6);
        if (off != 0 && Act.IsWalk(clip)) walkOrigin += Left - (to - off);
        fitClip = clip; fitX = off == 0 ? Left : int.MinValue;
        return off != 0;
    }

    /// <summary>The rectangle moved back to where she is whole inside the work area of its screen.</summary>
    static Rectangle Keep(Rectangle r) {
        Rectangle area = Reach(Screen.FromPoint(new Point(r.Left + r.Width / 2, r.Top + r.Height / 2)).WorkingArea, r.Width, r.Height);
        r.X = Math.Max(area.Left, Math.Min(area.Right - r.Width, r.X));
        r.Y = Math.Max(area.Top, Math.Min(area.Bottom - r.Height, r.Y));
        return r;
    }

    // ------------------------------------------------------------------ diagnostics

    string snapDir = Environment.GetEnvironmentVariable("AZUSA_SNAP");   // a folder: save what is shown every 1.5 s
    long nextSnap; int snaps;

    /// <summary>
    /// Saves exactly what the window and the bubble are showing, on a dark background, plus one line
    /// of state. This checks the real output without taking a screenshot of the desktop.
    /// </summary>
    unsafe void Snapshot(long now, int frame) {
        if (string.IsNullOrEmpty(snapDir) || now < nextSnap || snaps >= 40 || surface == null) return;
        nextSnap = now + 1500;
        try {
            const int headroom = 110, side = 70;
            using (var scene = new Bitmap(Width + 2 * side, Height + headroom, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(scene))
            using (var image = new Bitmap(Width, Height, Width * 4, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, (IntPtr)surface.Bits)) {
                g.Clear(Color.FromArgb(24, 24, 28));
                g.DrawImage(image, side, headroom, Width, Height);
                bubble.DrawTo(g, new Point(Left - side, Top - headroom));
                scene.Save(Path.Combine(snapDir, "snap_" + snaps.ToString("00") + ".png"), System.Drawing.Imaging.ImageFormat.Png);
            }
            File.AppendAllText(Path.Combine(snapDir, "snap.txt"), string.Format("{0:00} t={1} clip={2} frame={3} busy={4} asleep={5} idle={6} peak={7:0.000} music={8} cache={9}MB/{10} at={11},{12} screen={13} front={14} kind={15} kept={16} video={17} film={18}\r\n",
                snaps, now, clip, frame, agents.Busy, asleep, Native.IdleMs(), ambient.Peak, ambient.Music, player.CachedBytes >> 20, player.CachedFrames, Left, Top,
                lastScreen, lastFront, Native.KindNames[lastKind], ambient.KeptOn, ambient.Video, filming));
            snaps++;
        } catch (Exception error) { Log.Write("snapshot", error); }
    }

    /// <summary>
    /// With AZUSA_DEMO=1 she runs through the interactions by herself (no mouse is moved): sizes, taps on
    /// each zone, too many taps, a stroke, a hold, a throw, helper events, the mood panel. With AZUSA_SNAP
    /// this gives pictures of each step; it is how the interaction code is exercised without a person.
    /// </summary>
    int demoStep = Environment.GetEnvironmentVariable("AZUSA_DEMO") == "1" ? 0 : -1;
    long nextDemo = 2500;
    string demoLog = "";
    bool demoLink;

    void Demo(long now) {
        if (demoStep < 0 || now < nextDemo) return;
        nextDemo = now + 1600;
        switch (demoStep++) {
            case 0: demoLink = link; link = false; SetHeight(300); break;     // helpers off for the run, so a real task does not cut in
            case 1: SetHeight(760); break;
            case 2: SetHeight(DefaultHeight); break;
            case 3: taps = 1; tapZone = Zone.Head; ResolveTaps(now); break;
            case 4: taps = 1; tapZone = Zone.Body; ResolveTaps(now); break;
            case 5: taps = 1; tapZone = Zone.Legs; ResolveTaps(now); break;
            case 6: taps = 2; tapZone = Zone.Body; ResolveTaps(now); break;
            case 7: taps = 9; tapZone = Zone.Body; ResolveTaps(now); break;
            case 8: Answer(mind.Stroke(now), "stroke"); break;
            case 9: Play(Act.Sit, "sit"); break;
            case 10: Play(Act.Drag, "carry"); velocityX = -1.6; velocityY = -.5; gliding = true; glideX = Left; glideY = Top; glideAt = now; break;
            case 11: {                                       // led to the right, then to the left, then lifted
                Point p = new Point(Left + Width / 2, Top + Height / 2);
                Press(new Point(Width / 2, Height / 2), p);
                for (int i = 1; i <= 30; i++) Drag(new Point(p.X + i * 6, p.Y + (i % 3) - 1));
                demoLog += " led-right:" + carry + "/" + clip + "/" + LedFrame();
                for (int i = 29; i >= 10; i--) Drag(new Point(p.X + i * 6, p.Y));
                demoLog += " led-left:" + carry + "/" + clip;
                nextDemo = now + 500;
                break;
            }
            case 12: {
                demoLog += " resting:" + clip;
                Drag(new Point(pressAt.X + 5, pressAt.Y - 160));
                demoLog += " lifted:" + carry + "/" + clip;
                Release();
                File.AppendAllText(Path.Combine(snapDir ?? dir, "demo.txt"), demoLog + "\r\n");
                Play(mind.Shaken(), "shaken");
                break;
            }
            case 13: Answer(mind.TaskEvent(Agents.Started, 0, now), "start"); break;
            case 14: Answer(mind.TaskEvent(Agents.Finished, 1, now), "done"); break;
            case 15: Answer(mind.TaskEvent(Agents.Failed, 1, now), "fail"); break;
            case 16: Play(WalkWhere(), null); break;
            case 17: case 18: break;                          // walking
            case 19: Play(Act.Sleep, "sleep"); sleptAt = now; break;
            case 20: TogglePanel(moodLine); break;
            case 21: Play(Act.Wake, "wake"); break;
            case 22: TogglePanel(moodLine); Play(Act.Dance, "music"); break;
            case 23: Play(Act.Curious, "curious"); break;
            default: demoStep = -1; link = demoLink; Close(); break;
        }
    }

    // ------------------------------------------------------------------ start and stop

    void LoadState() {
        // A trial and the runs that only draw or demonstrate leave the user's settings, days and mood as they were.
        if (trialDir != null || demoStep >= 0 || Environment.GetEnvironmentVariable("AZUSA_PREFS") != null) settings.Frozen = true;
        Tongue.Load(settings, dir);
        Rectangle area = Screen.PrimaryScreen.WorkingArea;
        int height = Math.Min(settings.Int("height", DefaultHeight, MinHeight, MaxHeight), area.Height), width = height * 2 / 3;
        Bounds = Keep(new Rectangle(settings.Int("left", area.Right - width - 24, -100000, 100000), settings.Int("top", area.Bottom - height, -100000, 100000), width, height));
        auto = settings.Flag("auto", true); link = settings.Watch("helpers"); speech = settings.Flag("speech", true);
        music = settings.Watch("music"); breaks = settings.Flag("breaks", true); quiet = settings.Flag("quiet", true); film = settings.Watch("film"); saver = settings.Flag("saver", true); events = settings.Watch("events");
        evGame = settings.Watch("ev_game"); evClip = settings.Watch("ev_clip"); evDevice = settings.Watch("ev_device"); evTyping = settings.Watch("ev_typing"); evKeys = settings.Watch("ev_keys");
        flashChoice = settings.Int("flash_key", 0, 0, 2); flashChoice = flashChoice == 1 ? GameKeys.D : flashChoice == 2 ? GameKeys.F : 0;
        if (settings.Unread) Log.Write("settings", new IOException("settings.txt could not be read. Nothing is watched or listened for, and nothing is saved, until the next start."));
        breakEvery = breakSteps[Math.Max(0, Array.IndexOf(breakSteps, settings.Int("break", 50, 30, 100)))];
        pace = settings.Int("pace", 0, 0, 2); focus = settings.Int("focus", FocusAuto, FocusAuto, FocusGame);
        mind.Select(settings.Int("personality", 0, 0, Mind.Personalities.Length - 1));
        mind.Restore(settings.Text("mood", null));
        mind.RestoreLife(settings.Text("life", null), clock.ElapsedMilliseconds); mind.RestoreHurt(settings.Text("hurt", null));
        days = settings.Int("days", 0, 0, 100000);
        lastDay = Settings.DayOf(settings.Text("day", ""));
        NewDayCheck();
        Microsoft.Win32.SystemEvents.SessionSwitch += OnSessionSwitch;
        Microsoft.Win32.SystemEvents.SessionEnding += OnSessionEnding;
        LoadEvents();
    }

    DateTime lastDay;

    /// <summary>A new calendar day together strengthens the bond; a long absence weakens it. Looked at while running too, for the nights she is left on.</summary>
    void NewDayCheck() {
        DateTime today = DateTime.Today;
        if (lastDay == today) return;
        if (today < lastDay) { lastDay = today; return; }      // the clock was set back: not a day gained, and nothing to make up for
        days++;
        if (lastDay != DateTime.MinValue) mind.NewDay((int)Math.Min(365, (today - lastDay).TotalDays));
        if (Array.IndexOf(new[] { 7, 30, 50, 100, 200, 365, 500, 730, 1000 }, days) >= 0) milestone = days;
        bool running = lastDay != DateTime.MinValue && pacer != null;
        lastDay = today;
        if (running) Occasion();        // left on over midnight: the new day's occasion is still greeted
    }

    void OnSessionEnding(object sender, Microsoft.Win32.SessionEndingEventArgs e) {
        try { BeginInvoke((MethodInvoker)SaveState); } catch (Exception) { }
    }

    void Shutdown() {
        SaveState();                    // first: whatever goes wrong while the rest is taken down, how she feels is kept
        Microsoft.Win32.SystemEvents.SessionSwitch -= OnSessionSwitch;
        Microsoft.Win32.SystemEvents.SessionEnding -= OnSessionEnding;
        // The decoding threads wake the pacer when a frame is ready: they stop first, and the pacer is forgotten before it is closed.
        if (player != null) player.Dispose();
        Pacer was = pacer; pacer = null;
        if (was != null) was.Dispose();
        if (tray != null) { tray.Visible = false; tray.Dispose(); }
        agents.Dispose(); happenings.Dispose(); if (rift != null) rift.Dispose(); if (clipWatch != null) clipWatch.Dispose(); bubble.Dispose(); scratch.Dispose();
        if (surface != null) { surface.Dispose(); surface = null; }
        foreach (Clip c in clips) if (c != null) c.Dispose();
    }

    /// <summary>Writes the options and how she feels. Done every few minutes as well as on the way out, so being switched off loses little.</summary>
    void SaveState() {
        if (trialDir != null) settings.Frozen = true;       // a trial leaves the user's settings as they were
        Rectangle at = homeSaved ? home : Bounds;        // in her seat beside a film she is only a guest: what is kept is her own place and size
        settings.Set("height", at.Height); settings.Set("left", at.Left); settings.Set("top", at.Top); settings.Set("pace", pace); settings.Set("focus", focus);
        settings.Set("auto", auto); settings.Set("helpers", link); settings.Set("speech", speech);
        settings.Set("music", music); settings.Set("breaks", breaks); settings.Set("quiet", quiet); settings.Set("film", film); settings.Set("saver", saver); settings.Set("events", events);
        settings.Set("ev_game", evGame); settings.Set("ev_clip", evClip); settings.Set("ev_device", evDevice); settings.Set("ev_typing", evTyping); settings.Set("ev_keys", evKeys); settings.Set("flash_key", flashChoice == GameKeys.D ? 1 : flashChoice == GameKeys.F ? 2 : 0); settings.Set("break", breakEvery);
        settings.Set("personality", mind.Personality); settings.Set("mood", mind.Serialize()); settings.Set("life", mind.SerializeLife(clock.ElapsedMilliseconds)); settings.Set("hurt", mind.SerializeHurt());
        settings.Set("days", days);
        settings.Set("day", Settings.DayText(lastDay == DateTime.MinValue ? DateTime.Today : lastDay));      // the day that was counted: saved after midnight, the new one is still counted at the next look
        settings.Save();
    }

    [STAThread]
    static void Main(string[] args) {
        if (args.Length > 1 && args[0] == "signal") { Happenings.Signal(Path.Combine(dir, "signals.txt"), args[1]); return; }      // run by the Claude Code hook
        // Run by the uninstaller: the line in Claude Code's settings goes only if it points at this very copy.
        if (args.Length > 0 && args[0] == "unhook") { ClaudeHook.Leave(Path.Combine(dir, "Azusa.exe")); return; }
        if (args.Length > 0 && Tests.Run(args)) return;
        bool first;
        // The name of the lock is an old working name. It stays, so that an earlier version and this one are never up at the same time.
        using (var only = new Mutex(true, "AzusaFableDesktop" + (Environment.GetEnvironmentVariable("AZUSA_TRIAL") ?? "").Replace('\\', '/'), out first)) {       // trials in folders of their own run side by side
            if (!first) {
                // Two of her at once would answer everything twice. Said aloud: with a second copy installed nothing would seem to happen.
                if (Environment.GetEnvironmentVariable("AZUSA_TRIAL") == null) {
                    Tongue.Load(new Settings(Path.Combine(dir, "settings.txt")) { Frozen = true }, dir);
                    MessageBox.Show(Tongue.T("أزوسا تعمل الآن. إن أردت تشغيل نسخة أخرى منها فأغلق الأولى من قائمتها (بزر الفأرة الأيمن)."), Tongue.Name,
                        MessageBoxButtons.OK, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1, Tongue.Box);
                }
                return;
            }
            Native.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => Log.Write("ui", e.Exception);
            try { Application.Run(new Azusa()); }
            catch (Exception error) {
                Log.Write("start", error);
                MessageBox.Show(Tongue.T("تعذّر تشغيل أزوسا. تأكد أن مجلد assets وملف layout.txt بجانب Azusa.exe.") + "\n\n" + error.Message, Tongue.Name,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button1, Tongue.Box);
            }
        }
    }
}
