using System;
using System.Drawing;
using System.Windows.Forms;

/// <summary>What she decides to do: reactions to the helpers, to the computer and to being left alone.</summary>
sealed partial class Azusa {
    const int PollMs = 450;
    const uint PresentMs = 22000;           // input within this time means the user is at the computer
    const long BatteryGapMs = 20 * 60000, AwayGreetMs = 5 * 60000;
    const int BreakMinutes = 50;
    const long TypingLineGapMs = 3 * 60000, LateGapMs = 45 * 60000, DanceAgainMs = 60000;

    // Options (menu and settings.txt).
    bool auto, link, speech, music, breaks, quiet, film, saver, events;
    int days;                               // calendar days she has been started on

    bool asleep, greetAfterWake, walkBlocked;
    int walkOrigin, finished;
    long nextPoll, nextMood, taskEnd, nextDance, nextBattery, nextLook, sleptAt;
    uint lastIdle;
    long nextTypingLine, nextLate = 10 * 60000, greetingUntil;
    bool wasTyping, wasMusic, wasWatching, wasBusy;
    long cheerUntil, nextShot, nextMirror;
    const long ShotGapMs = 60000, MirrorGapMs = 10 * 60000;
    /// <summary>She is in the middle of saying something that matters: small things do not cut it short.</summary>
    bool Telling { get { return scene == null && (clip == Act.Celebrate || clip == Act.Error || clip == Act.Scold || clip == Act.Greet || clip == Act.Glad || clip == Act.Cheer || clip == Act.Laugh || clip == Act.Wake); } }
    /// <summary>The hello for someone who was away: a wave, or open arms when she missed them.</summary>
    int Welcome() { return mind.Welcome(); }
    bool Hello { get { return helloShown && (clip == Act.Greet || clip == Act.Glad); } }
    bool helloShown;                        // the wave or sway on screen is a hello, not "a helper is waiting" or "the internet is back"
    /// <summary>
    /// A video is running. A quiet scene does not end it: the sound may pause for as long as the player keeps the
    /// display awake (up to 45 s), and for ten seconds otherwise, before she takes it for over.
    /// </summary>
    bool VideoOn { get { return !Playing && (ambient.Video || clock.ElapsedMilliseconds - ambient.VideoAt < (ambient.KeptOn ? 45000 : 10000)); } }
    /// <summary>She sits down with popcorn for as long as the video runs.</summary>
    bool Watching { get { return ((music || filming) && VideoOn) || playerFilm; } }
    bool playerFilm;                        // a video player has the whole screen: that is a film, with sound or without

    // ------------------------------------------------------------------ a film on the whole screen
    // A browser or a player in full screen with a video running does not hide her (the option "watches the
    // full-screen video with you"): she takes a small seat in the corner, above the player's controls, and goes
    // back to her own place and size when it is over. A game, a call or a presentation still hides her.

    bool filming, homeSaved, filmHello, gameBack;
    Rectangle home;                         // her own place and size, while she sits beside the film
    long nextFilmHello, gameCheerAt;
    int lastScreen, lastKind; string lastFront = "";

    /// <summary>Her seat beside a film: at most 28% of the screen high and never larger than she is, in the bottom right corner, clear of the player's bar.</summary>
    internal static Rectangle FilmSeat(Rectangle screen, int ownHeight) {
        int h = Math.Min(ownHeight, Math.Max(MinHeight, screen.Height * 28 / 100)), w = h * 2 / 3;
        int x = screen.Right - w - screen.Width * 2 / 100, y = screen.Bottom - h - screen.Height * 11 / 100;
        return new Rectangle(Math.Max(screen.Left, x), Math.Max(screen.Top, y), w, h);
    }

    void EnterFilm(long now, IntPtr window) {
        filming = true; filmHello = true;
        EndScene(now);
        Rectangle screen = (window != IntPtr.Zero ? Screen.FromHandle(window) : Screen.FromRectangle(Bounds)).Bounds;
        if (screen.Contains(Left + Width / 2, Top + Height / 2)) {       // on another screen she is in nobody's way: she watches from where she is
            home = Bounds; homeSaved = true;
            Bounds = FilmSeat(screen, Height);
            ApplySize();
        }
        if (clip != Act.Watch && Lead() == FocusFilm) Play(Act.Watch, null);
    }

    void LeaveFilm() {
        filming = false; filmHello = false;
        if (!homeSaved) return;
        homeSaved = false;
        Bounds = Keep(home);
        ApplySize();
    }

    long watchSeen = long.MinValue / 2, watchFrom = -1, nextWatchMid, watchEndDue, lastRiftAt, nextFightLine, nextWalkLine;
    int watchMids;
    int plays;                              // clips started so far (the trial tells a restart by it)
    bool ledSaid;

    // ------------------------------------------------------------------ answers to being touched
    bool shownNews;                         // the bubble on screen is news (a task, the battery, the match), not small talk
    readonly long[] touchTimes = { long.MinValue / 2, long.MinValue / 2, long.MinValue / 2, long.MinValue / 2 };
    int touchAt;
    static readonly string[] smallTalk = { "heart", "heart_dance", "annoyed", "curious", "held", "stroke", "carry", "walk", "thrown", "put_down", "sit", "sulk", "fight_quiet", "game_back" };
    static bool Small(string key) { return key.StartsWith("tap_") || key.StartsWith("self_") || key.StartsWith("watch_") || Array.IndexOf(smallTalk, key) >= 0; }

    /// <summary>
    /// A touch gets a word with these odds: not over news that is still being read, and less often once four
    /// touches in two minutes have had theirs. The clip always answers.
    /// </summary>
    bool Answers(double odds, long now) {
        if (!speech || hiddenByQuiet || locked) return false;
        if (bubble.Active && shownNews && now < shownEnd) return false;
        if (now - touchTimes[touchAt] < 120000) odds *= .4;
        if (!trialSure && random.NextDouble() >= odds) return false;
        touchTimes[touchAt] = now; touchAt = (touchAt + 1) % touchTimes.Length;
        return true;
    }

    /// <summary>The words that go with an answer to taps, by what she does.</summary>
    internal static string TapLine(int taps, int answer, bool tooMuch) {
        if (tooMuch) return "annoyed";
        switch (answer) {
            case Act.Heart: return "heart";
            case Act.Dance: return taps == 2 ? "heart_dance" : "tap_dance";
            case Act.Pat: return "tap_pat";
            case Act.Shy: return "tap_shy";
            case Act.Joke: return "tap_joke";
            case Act.Laugh: return "tap_laugh";
            case Act.Butterfly: return "tap_butterfly";
            case Act.Curious: return "curious";
            case Act.Greet: return "tap_greet";
            case Act.Scold: return "tap_scold";
        }
        return null;
    }
    /// <summary>A match is running (League of Legends says so itself): her place is sword practice beside the player.</summary>
    bool Playing { get { return events && rift != null && rift.InGame; } }
    bool clickThrough;                      // during a match clicks pass through her to the game
    long nextKillClip, nextDeathClip, nextAssist, nextObjective, nextAllyClip, nextTeamLine;
    int milestone;                          // a round number of days together, celebrated after the greeting
    int sessionEvent;                       // set by Windows when the session is locked (1) or unlocked (2)

    void OnSessionSwitch(object sender, Microsoft.Win32.SessionSwitchEventArgs e) {
        if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionLock) System.Threading.Interlocked.Exchange(ref sessionEvent, 1);
        else if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionUnlock) System.Threading.Interlocked.Exchange(ref sessionEvent, 2);
    }

    int heldEvt, heldPower, heldThing;      // what happened while she was in the user's hand or the computer was locked
    bool locked;                            // the session is locked: nobody is looking
    int missed;                             // tasks that finished while the user was away
    int pace;                               // how often she does something by herself: 0 lively, 1 moderate, 2 calm
    long nextSelf;
    static readonly int[] paceGap = { 0, 50000, 160000 };

    /// <summary>Milliseconds since the user last touched the keyboard or mouse.</summary>
    uint Idle() { return trialIdle >= 0 ? (uint)trialIdle : Native.IdleMs(); }

    /// <summary>A helper is busy, or the user is typing: her place is at her laptop.</summary>
    // Typing during a match is the game's chat. A helper at work counts during a match only when the user put the helpers first.
    bool Working { get { return (link && (agents.Busy || trialHelper) && (!Playing || focus == FocusHelper)) || (events && ambient.Typing && !Playing); } }
    bool trialHelper;                       // for the trial: as if a helper were at work

    // A helper asked something in the middle of its work: after her wave she sits on the shelf and waits with the user,
    // until the answer is given (the helper writes again), the task ends, or a quarter of an hour has passed.
    long awaitSince = long.MinValue / 2, nextAwaitLine;
    bool wasAwaiting;
    bool Awaiting { get { return link && !asleep && agents.Asking && clock.ElapsedMilliseconds - awaitSince < 15 * 60000; } }

    // When a helper works, a film runs and a match is on at the same time, the user says whom she stays with.
    internal const int FocusAuto = 0, FocusHelper = 1, FocusFilm = 2, FocusGame = 3;
    int focus;

    /// <summary>
    /// Whom she stays with between events: the user's choice when that is going on, otherwise the match, then the
    /// film, then the helper. Events themselves (a kill, a question from a helper) interrupt whatever she does.
    /// </summary>
    internal static int Lead(int focus, bool game, bool film, bool helper) {
        if ((focus == FocusGame && game) || (focus == FocusFilm && film) || (focus == FocusHelper && helper)) return focus;
        return game ? FocusGame : film ? FocusFilm : helper ? FocusHelper : FocusAuto;
    }
    int Lead() { return Lead(focus, Playing, Watching && (filming || focus == FocusFilm), Working); }
    /// <summary>The choice takes effect at once: she does not first finish the long clip she was in.</summary>
    void SetFocus(int to) {
        focus = to;
        int rest = Rest();
        if ((clip == Act.Work || clip == Act.Watch || clip == Act.Fight) && rest != clip && !down && !asleep) Play(rest, null);
        if (pacer != null) pacer.Now();
    }

    /// <summary>What she goes back to when a reaction is over or she is put down.</summary>
    int Rest() { int lead = Lead(); return lead == FocusGame ? Act.Fight : lead == FocusFilm ? Act.Watch : lead == FocusHelper ? Act.Work : Act.Idle; }

    /// <summary>The words for the user's return: what was finished meanwhile, or a plain welcome.</summary>
    string BackLine() { if (missed == 0) return "back"; missed = 0; return "missed"; }

    DateTime moodAt = DateTime.MinValue;
    long lockedAt, nextSulk, nextSave = 300000;
    string saidTone;                        // the colour of the last line, when it had one
    internal static readonly System.Collections.Generic.Dictionary<string, int> feltBy = new System.Collections.Generic.Dictionary<string, int> {
        { "back", Mind.Ev.Back }, { "missed", Mind.Ev.Back }, { "held", Mind.Ev.Held }, { "waiting", Mind.Ev.Waiting }, { "music", Mind.Ev.Music }, { "watch", Mind.Ev.Video },
        { "drive", Mind.Ev.Small }, { "headphones", Mind.Ev.Small }, { "speakers", Mind.Ev.Small }, { "read", Mind.Ev.Small }, { "copy", Mind.Ev.Small }, { "cut", Mind.Ev.Small }, { "shot", Mind.Ev.Small },
        { "download", Mind.Ev.Good }, { "plugged", Mind.Ev.Good }, { "charged", Mind.Ev.Good }, { "online", Mind.Ev.Good }, { "offline", Mind.Ev.Bad }, { "unplugged", Mind.Ev.Bad }, { "battery", Mind.Ev.Battery },
        { "game", Mind.Ev.GameStart }, { "kill", Mind.Ev.Kill }, { "ally_kill", Mind.Ev.AllyKill }, { "streak", Mind.Ev.Big }, { "ace", Mind.Ev.Big }, { "objective_big", Mind.Ev.Big },
        { "died", Mind.Ev.Died }, { "died_funny", Mind.Ev.DiedFunny }, { "aced", Mind.Ev.Aced }, { "won", Mind.Ev.Won }, { "lost", Mind.Ev.Lost }, { "gg", Mind.Ev.Ended },
        { "birthday", Mind.Ev.Special }, { "newyear", Mind.Ev.Special }, { "eid", Mind.Ev.Special }, { "ramadan", Mind.Ev.Special } };

    /// <summary>Says the line for this moment in the colour of her present feeling, and lets the moment move her.</summary>
    void Tell(string key) {
        string tone = mind.Tone; bool toned;
        string text = Lines.Pick(key, tone, random, out toned);
        said = key; saidTone = toned ? tone : null;
        Say(text);
        shownNews = !Small(key);
        int felt;
        if (feltBy.TryGetValue(key, out felt)) mind.Feel(felt);
    }

    long nextTeamNews;

    /// <summary>
    /// The session's turn is over but its helpers work on in the background, or one of them finished:
    /// she stays at her laptop (the helpers keep her "working") and only says a word, to someone who is there.
    /// </summary>
    void HelperNews(int evt, long now, uint idle) {
        if ((Playing && focus != FocusHelper) || asleep) return;
        if ((clip == Act.Idle || clip == Act.Think) && tapDue == 0 && !menu.Visible) Play(Act.Work, null);
        string key = evt == Agents.Handed ? "team_on" : "team_one";
        if (evt == Agents.Progress && agents.Helpers == 0) return;
        if (idle >= PresentMs || now < nextTeamNews) return;
        nextTeamNews = now + 45000;
        said = key; saidTone = null;
        Say(string.Format(Lines.Pick(key, random), agents.Helpers));
    }

    // ------------------------------------------------------------------ the stories she tells by herself
    // When nothing is happening she does not play one clip after another at random: she tells a little story
    // of two to four clips that belong together, of the kind her feeling leans to (Mind.Plan). The pace option
    // sets the standing between two stories, never between the steps of one. Whatever else starts a clip (an
    // event, a tap, a helper, the menu) ends the story at once, and it is not taken up again.

    Scene scene;                            // the story being told, or null
    int sceneIndex, sceneStep;
    long pauseUntil;                        // she stands for a moment between two steps
    bool sceneOwn;                          // the Play that follows is the story's own next step
    bool sceneDone;                         // the last story was told to its end
    string sceneName;                       // the last story begun
    readonly System.Collections.Generic.List<int> sceneTrace = new System.Collections.Generic.List<int>();
    static readonly long[] sceneLineGap = { 15 * 60000, 20 * 60000, 30 * 60000 };

    /// <summary>Begins the story that fits her now. Returns its first clip, or Idle when there is none to tell.</summary>
    int SceneBegin(long now, out string line) {
        line = null;
        int index = mind.Plan(now, WalkWhere() != Act.Idle);
        return index < 0 ? Act.Idle : SceneStart(index, now, out line);
    }

    int SceneStart(int index, long now, out string line) {
        scene = Scenes.All[index]; sceneIndex = index; sceneName = scene.Name; sceneDone = false; pauseUntil = 0;
        sceneTrace.Clear();
        mind.Begin(index, now);
        return SceneStep(0, now, out line);
    }

    /// <summary>The step from "from" on that can be played; when none is left the story is told.</summary>
    int SceneStep(int from, long now, out string line) {
        line = null;
        for (int i = from; i < scene.Steps.Length; i++) {
            Step step = scene.Steps[i];
            int next = step.Clip == Scenes.Walk ? WalkWhere() : step.Clip;
            if (next == Act.Idle) continue;                 // no room to walk any more: the story goes on without it
            sceneStep = i; sceneOwn = true;
            sceneTrace.Add(next);
            // One line a story at most, and not in every story: she is seen all day.
            if (step.Line != null && (step.Line != "sulk" || now >= nextSulk)
                && Chats("scene", 1, (long)(sceneLineGap[pace] * (.8 + .6 * random.NextDouble())), true, now)) {
                line = step.Line;
                if (line == "sulk") nextSulk = now + 30 * 60000;
            }
            return next;
        }
        mind.Told(sceneIndex, now);
        sceneDone = true;
        EndScene(now);
        return Act.Idle;
    }

    /// <summary>What follows the step or the pause that just ended.</summary>
    int SceneNext(long now, out string line) {
        line = null;
        if (!auto || menu.Visible || Idle() > PresentMs) { EndScene(now); return Act.Idle; }      // nobody is there any more: being left alone takes over
        if (clip == Act.Idle) { if (now < pauseUntil) return Act.Idle; }
        else {
            int pause = scene.Steps[sceneStep].PauseMs;
            if (pause > 0 && sceneStep + 1 < scene.Steps.Length) { pauseUntil = now + pause; sceneOwn = true; return Act.Idle; }
        }
        pauseUntil = 0;
        return SceneStep(sceneStep + 1, now, out line);
    }

    /// <summary>The story is over or was cut: the standing that the pace option asks for starts now.</summary>
    void EndScene(long now) {
        if (scene == null) return;
        int family = scene.Family;
        scene = null; pauseUntil = 0; sceneOwn = false;
        double gap = paceGap[pace] * (.7 + .6 * random.NextDouble());
        if (family == Mind.Family.Tired || family == Mind.Family.Sulky) gap = gap * 1.5 + 8000;       // worn out or sulking, she does less
        nextSelf = now + (long)gap;
    }

    // ------------------------------------------------------------------ how much she talks
    // Words she adds by herself (a comment, a line of a story) are rationed: never over another bubble, never
    // within three minutes of anything she said, each kind with its own gap, and only so many an hour, by the pace
    // option. News (a task finished, a kill, the battery) is not rationed: it is said when it happens.

    static readonly int[] chatsPerHour = { 6, 4, 2 };
    readonly long[] chatTimes = { long.MinValue / 2, long.MinValue / 2, long.MinValue / 2, long.MinValue / 2, long.MinValue / 2, long.MinValue / 2, long.MinValue / 2, long.MinValue / 2 };
    readonly System.Collections.Generic.Dictionary<string, long> chatNext = new System.Collections.Generic.Dictionary<string, long>();
    int chatAt;
    long shownEnd = long.MinValue / 2;      // when the last bubble has been read
    bool trialSure;                         // the trial: every chance comes up
    const long QuietMs = 3 * 60000;

    bool Chats(string key, double odds, long gapMs, bool capped, long now) {
        if (!speech || hiddenByQuiet || locked || bubble.Active || now - shownEnd < QuietMs) return false;
        long next;
        if (chatNext.TryGetValue(key, out next) && now < next) return false;
        if (capped) { int n = 0; foreach (long t in chatTimes) if (now - t < 3600000) n++; if (n >= chatsPerHour[pace]) return false; }
        if (!trialSure && random.NextDouble() >= odds) return false;
        if (capped) { chatTimes[chatAt] = now; chatAt = (chatAt + 1) % chatTimes.Length; }
        chatNext[key] = now + gapMs;
        return true;
    }

    /// <summary>For the trial: as if she had said nothing for a long time.</summary>
    void Hush() { chatNext.Clear(); shownEnd = long.MinValue / 2; for (int i = 0; i < chatTimes.Length; i++) chatTimes[i] = long.MinValue / 2; bubble.Dismiss(); }

    void SetPace(int level, long now) { pace = level; nextSelf = now + paceGap[pace]; }

    /// <summary>Runs the slow decisions: taps that are now complete, mood drift, the senses.</summary>
    void Think(long now) {
        if (tapDue > 0 && !down && now >= tapDue) ResolveTaps(now);
        if (now >= nextMood) {
            nextMood = now + 2000;
            // Real time, so a night with the lid closed counts too.
            DateTime utc = DateTime.UtcNow;
            double seconds = moodAt == DateTime.MinValue ? 0 : (utc - moodAt).TotalSeconds;
            moodAt = utc;
            uint idle = Idle();
            if (!locked) lockedAt = 0; else if (lockedAt == 0) lockedAt = now;
            int doing = seconds > 300 || clip == Act.Sleep || (locked && now - lockedAt >= 600000) || idle >= 1800000 ? Mind.Doing.Resting
                : Playing ? Mind.Doing.Playing : Watching || hiddenByQuiet ? Mind.Doing.Watching        // behind a film or a game the user is still there
                : locked || idle > 300000 ? Mind.Doing.Away : Working ? Mind.Doing.Working
                : music && ambient.Music ? Mind.Doing.Watching : idle > PresentMs ? Mind.Doing.Away : Mind.Doing.Present;
            mind.Advance(seconds, doing);
            // Still cross: she lets it show now and then, without a clip.
            if (mind.Feeling == Mind.Band.Cross && clip == Act.Idle && now >= nextSulk && idle < PresentMs && !hiddenByQuiet && !bubble.Active && tapDue == 0) { nextSulk = now + 30 * 60000; Tell("sulk"); }
            if (now >= nextSave) { nextSave = now + 300000; NewDayCheck(); SaveState(); }
            RefreshPanel();
        }
        if (trialDir == null) ambient.Keys(now); else ambient.Pretend(now, trialTyping);
        if (now >= nextPoll) { nextPoll = now + PollMs; Sense(now); }
    }

    void Sense(long now) {
        uint idle = Idle();
        ambient.Sample(now, idle, music || film);         // the film option also needs to hear whether a video is running
        player.MinStep = saver && ambient.OnBattery ? 2 : 1;       // on battery the CPU is throttled: prepare half as many new frames

        // Stay out of the way of full-screen apps, games and presentations.
        int screen = trialDir == null ? Native.ScreenState() : trialScreen ? trialState : 0;
        bool busyNow = screen >= 2 && screen <= 4;
        string front = "", title = ""; bool self = false; IntPtr frontWindow = IntPtr.Zero;
        if (busyNow || filming) { if (trialDir == null) frontWindow = Native.Foreground(out front, out title, out self); else front = trialFront ?? ""; }
        int kind = Native.Kind(front, title);
        // The window in front is not always the one that has the screen: a player opened from elsewhere may not have the focus.
        if (busyNow && !self && film && kind != Native.KindPlayer && kind != Native.KindGame && trialDir == null) {
            IntPtr filmWindow; string filmPlayer, filmTitle;
            if (Native.FullScreenPlayer(out filmWindow, out filmPlayer, out filmTitle)) { kind = Native.KindPlayer; front = filmPlayer; frontWindow = filmWindow; }
        }
        if (self) { screen = lastScreen; busyNow = wasBusy; front = lastFront; kind = lastKind; }      // her own menu or panel is in front: nothing is decided from that
        lastScreen = screen; lastFront = front; lastKind = kind;
        // A game has just taken the whole screen: she cheers the player on, and only then steps aside.
        if (busyNow && !wasBusy && events && !locked && kind == Native.KindGame) {
            cheerUntil = now + 160L * 1000 / Clip.Fps; gameCheerAt = now;
            Play(Act.Cheer, "game");
        }
        if (!busyNow && wasBusy && gameCheerAt > 0) { gameBack = now - gameCheerAt >= 5 * 60000; gameCheerAt = 0; }
        wasBusy = busyNow;
        // A film in full screen: she moves to her small seat instead of hiding, for as long as it runs.
        // A video player in full screen is a film whatever else is true: many films of one's own have no sound, and not
        // every player asks Windows to keep the display on. (It often takes the screen the way a game does, 3.)
        // In a browser, full screen can be anything, so there a video must be heard running.
        bool playerFull = kind == Native.KindPlayer && busyNow && screen != 4;
        bool fits = film && !locked && (!Playing || focus == FocusFilm) && (playerFull || (screen == Native.ScreenFull && (kind == Native.KindBrowser || kind == Native.KindFrame) && VideoOn));
        playerFilm = fits && playerFull;
        if (!down && !dragging && !gliding) {
            if (!filming && fits) EnterFilm(now, frontWindow);
            else if (filming && !fits) LeaveFilm();
        }
        bool busyScreen = quiet && busyNow && now >= cheerUntil && !Playing && !filming;       // she stays for a match she reacts to, and for a film
        if (Playing != clickThrough) {          // over a game a click meant for the game must not land on her
            clickThrough = Playing; lastRiftAt = now;
            Native.ClickThrough(Handle, clickThrough);
        }
        if (busyScreen != hiddenByQuiet) {
            hiddenByQuiet = busyScreen;
            if (busyScreen) bubble.Dismiss();
            Native.ShowWindow(Handle, busyScreen ? Native.SW_HIDE : Native.SW_SHOWNOACTIVATE);
        }
        if (filmHello && !hiddenByQuiet) { filmHello = false; if (now >= nextFilmHello) { nextFilmHello = now + 20 * 60000; Tell("watch_full"); } }
        if (gameBack && !hiddenByQuiet) { gameBack = false; if (Chats("game_back", 1, 30 * 60000, false, now)) Tell("game_back"); }

        int evt = agents.Poll(now);
        int power = ambient.TakePowerEvent();
        int session = System.Threading.Interlocked.Exchange(ref sessionEvent, 0);
        int thing = happenings.Take(now);
        ClipWatch.News news = clipWatch != null ? clipWatch.Take(now) : ClipWatch.News.None;     // never kept for later: an old copy is no news
        if (trialDir != null) {                 // the trial supplies the events itself; only the hook's signal is real
            if (thing != Happenings.Asked && thing < Happenings.GameStart) thing = 0;      // ... and what the trial's own pretended match reports
            if (trialThing != 0) { thing = trialThing; trialThing = 0; }
            power = trialPower; trialPower = 0;
        }
        if (thing == Happenings.Asked) { thing = 0; agents.Ask(); if (evt == 0) evt = Agents.Waiting; }      // Claude Code said so itself, through its hook
        if (thing >= Happenings.GameStart) lastRiftAt = now;
        if (session == 1) { locked = true; bubble.Dismiss(); SaveState(); }
        else if (session == 2) { locked = false; if (clipWatch != null) clipWatch.Refresh(); }
        // Her own story stops when there is work, a film or a match, and when nobody can see her. This also covers the
        // step in which she sits at her laptop by herself: typing that begins then starts no clip, so nothing else would end it.
        if (scene != null && (Working || Watching || Playing || filming || hiddenByQuiet || locked || asleep || Awaiting)) EndScene(now);

        // Whatever happens while she is in the user's hand, or while the computer is locked, waits until
        // she is free again: a finished task is still celebrated, a plugged charger still noticed.
        bool kept = heldEvt == Agents.Finished || heldEvt == Agents.Failed;
        if (evt == 0 || (kept && evt != Agents.Finished && evt != Agents.Failed)) evt = heldEvt;
        if (power == 0) power = heldPower;
        if (thing == 0) thing = heldThing;
        heldEvt = heldPower = heldThing = 0;
        if (down || dragging || gliding || locked) {
            if (evt == Agents.Finished || evt == Agents.Failed) heldEvt = evt;
            heldPower = power; heldThing = thing; lastIdle = idle;
            return;
        }

        if (link && evt != 0) {
            taskEnd = now; lastIdle = idle;
            if (evt == Agents.Handed || evt == Agents.Progress) { HelperNews(evt, now, idle); return; }
            if (evt == Agents.Waiting) {            // she waves: the helper needs an answer. Then she sits and waits (see Next).
                if (!Awaiting || clip != Act.Sit) Play(Act.Greet, "waiting");
                awaitSince = now; nextAwaitLine = 0;
                return;
            }
            if (evt == Agents.Stopped) { if (clip != Rest()) Play(Rest(), null); return; }     // helpers may still be at work in the background: then she stays at hers
            if (evt == Agents.Finished) { finished++; if (idle > 60000) missed++; }
            int answer = mind.TaskEvent(evt, finished, now);
            // A task that was already running when she appeared does not cut her hello short.
            if (evt == Agents.Started && now < greetingUntil) return;
            Play(answer, evt == Agents.Started ? "start" : evt == Agents.Failed ? (answer == Act.Scold ? "fail_cross" : "fail") : finished % 5 == 0 ? "done5" : answer == Act.Glad ? "relief" : agents.WithHelpers ? "team_done" : "done");
            return;
        }
        uint was = lastIdle;
        lastIdle = idle;
        bool awaiting = Awaiting;
        if (wasAwaiting && !awaiting && clip == Act.Sit && scene == null) Play(Rest(), null);       // answered: straight back to what goes on
        wasAwaiting = awaiting;
        if (React(now, idle, power, session, thing, news)) return;
        if (awaiting && clip == Act.Sit && now >= nextAwaitLine && !bubble.Active) { nextAwaitLine = now + 90000; Tell("waiting_sit"); }       // a gentle reminder now and then
        // Small talk beside a film and during a long quiet stretch of a match: rare, and never right after a quiet scene.
        if (watchEndDue > 0 && now >= watchEndDue) {
            watchEndDue = 0; watchFrom = -1;
            if (!Watching && !asleep && Chats("watch_end", 1, 20 * 60000, false, now)) Tell("watch_end");
        }
        if (Watching && clip == Act.Watch && ambient.Steady && watchMids < 3 && now >= nextWatchMid && Chats("watch_mid", 1, 10 * 60000, false, now)) {
            watchMids++; nextWatchMid = now + 10 * 60000 + random.Next(6 * 60000);
            Tell("watch_mid");
        }
        if (Playing && (clip == Act.Fight || clip == Act.Idle) && now - lastRiftAt >= 4 * 60000 && now >= nextFightLine && Chats("fight_quiet", 1, 0, false, now)) {
            nextFightLine = now + 6 * 60000 + random.Next(3 * 60000);
            Tell("fight_quiet");
        }
        // Back at the computer after a task finished unseen: she tells the good news.
        if (missed > 0 && !asleep && was > 60000 && idle < 1500 && !(link && agents.Busy)) {
            missed = 0; mind.IdleAction(0, now); taskEnd = now;
            Play(Act.Celebrate, "missed");
            return;
        }
        // During a match: after a short stand she takes up the sword again.
        if (Playing && Lead() == FocusGame && clip == Act.Idle && now >= fightRestUntil && !asleep && !down && tapDue == 0 && !menu.Visible) { Play(Act.Fight, null); return; }
        if (!auto || tapDue != 0 || menu.Visible || (link && agents.Busy) || Watching || filming) return;      // nor does she get bored or sleepy during a film

        uint away = (uint)Math.Min((long)idle, now - taskEnd);
        if (asleep) {
            if (away < 1500) {      // the user is back
                mind.IdleAction(0, now);
                greetAfterWake = now - sleptAt > AwayGreetMs || missed > 0;
                Play(Act.Wake, "wake");
            }
            return;
        }
        if (Playing) return;                    // no boredom, sleep or mirror while the player is in a match
        int bored = scene != null && clip != Act.Idle ? 0 : mind.IdleAction(away, now);       // a step on screen plays out first
        if (bored != 0) {
            if (bored == Act.Sleep) sleptAt = now;
            Play(bored, bored == Act.Sleep ? "sleep" : bored == Act.Bored ? "bored" : null);
            return;
        }
        if (clip == Act.Idle && was > AwayGreetMs && idle < 1500) Play(Welcome(), BackLine());
        // Back after a minute or a few: caught fixing her hair.
        else if (was > 60000 && was <= AwayGreetMs && idle < 1500 && now >= nextMirror && !Telling && !Working && clip != Act.Mirror && trialDir == null) {
            nextMirror = now + MirrorGapMs;
            mind.IdleAction(0, now);
            Play(Act.Mirror, "caught");
        }
    }

    /// <summary>
    /// Reactions to what happens on the computer. Each one starts the moment its event happens and
    /// replaces whatever she was doing, so what she shows always matches the latest event.
    /// </summary>
    bool React(long now, uint idle, int power, int session, int thing, ClipWatch.News news) {
        bool watching = Watching, watchBegan = watching && !wasWatching;
        bool watchNew = now - watchSeen > 180000;            // not the same film after a pause
        if (watching) watchSeen = now;
        if (watchBegan) { watchEndDue = 0; if (watchNew || watchFrom < 0) { watchFrom = now; watchMids = 0; nextWatchMid = now + 8 * 60000 + random.Next(4 * 60000); } }
        else if (!watching && wasWatching && watchFrom >= 0 && now - watchFrom >= 5 * 60000) watchEndDue = now + 20000;
        bool typing = events && ambient.Typing && !Playing, sound = music && ambient.Music && !watching && !Playing;      // the sound of a video is not music to dance to
        bool typingBegan = typing && !wasTyping, musicBegan = sound && !wasMusic;
        wasTyping = typing; wasMusic = sound; wasWatching = watching;
        bool helping = link && agents.Busy;
        int act = 0; string line = null;
        int clipAct = 0; string clipLine = null;
        if (events && session != 2 && power == 0 && thing == 0) Clipboard(now, news, out clipAct, out clipLine);
        // In a match the small things get a word, not a clip: the sword goes on.
        if (events && thing == Happenings.Assist) { thing = 0; if (now >= nextAssist) { nextAssist = now + 90000; said = "assist"; Say(Lines.Pick("assist", random)); } }
        else if (events && thing == Happenings.Objective) { thing = 0; if (now >= nextObjective) { nextObjective = now + 60000; said = "objective"; Say(Lines.Pick("objective", random)); } }
        else if (events && (thing == Happenings.AllyDied || thing == Happenings.TheirObjective || thing == Happenings.Turret || thing == Happenings.TurretLost
            || (thing == Happenings.AllyKill && now < nextAllyClip))) {
            string words = thing == Happenings.AllyDied ? "ally_died" : thing == Happenings.TheirObjective ? "their_objective" : thing == Happenings.Turret ? "turret"
                : thing == Happenings.TurretLost ? "turret_lost" : "ally_kill";
            thing = 0;
            if (now >= nextTeamLine) { nextTeamLine = now + 20000; said = words; Say(Lines.Pick(words, random)); }
        }
        else if (events && thing == Happenings.Killed && now < nextKillClip) { thing = 0; said = "kill"; Say(Lines.Pick("kill", random)); }
        else if (events && thing == Happenings.Died && now < nextDeathClip) { thing = 0; said = "died"; Say(Lines.Pick("died", random)); }
        if (clipAct != 0) { act = clipAct; line = clipLine; }
        else if (events && session == 2) {                            // the computer was unlocked
            greetAfterWake = false;
            act = missed > 0 ? Act.Celebrate : Welcome(); line = BackLine();      // good news first: what finished meanwhile
        }
        else if (events && power == Ambient.Charged) { act = Act.Glad; line = "charged"; }
        else if (events && power == Ambient.Plugged) { act = Act.Heart; line = "plugged"; }
        else if (events && power == Ambient.Unplugged) { act = Act.Error; line = "unplugged"; }
        else if (events && thing == Happenings.Offline) { act = Act.Error; line = "offline"; }
        else if (events && thing == Happenings.Online) { act = Act.Glad; line = "online"; }
        else if (events && thing == Happenings.Drive) { act = Act.Curious; line = "drive"; }
        else if (events && thing == Happenings.Downloaded) { act = Act.Heart; line = "download"; }
        else if (events && thing == Happenings.Headphones) { act = Act.Curious; line = "headphones"; }
        else if (events && thing == Happenings.Speakers) { act = Act.Curious; line = "speakers"; }
        else if (events && thing == Happenings.GameStart && now >= cheerUntil) { cheerUntil = now + 160L * 1000 / Clip.Fps; act = Act.Cheer; line = "game"; }
        else if (events && thing == Happenings.Died) { nextDeathClip = now + 45000; act = Act.Error; line = "died"; }
        else if (events && thing == Happenings.DiedFunny) { nextDeathClip = now + 45000; act = Act.Laugh; line = "died_funny"; }
        else if (events && thing == Happenings.Killed) { nextKillClip = now + 30000; act = Act.Dance; line = "kill"; }
        else if (events && thing == Happenings.AllyKill) { nextAllyClip = now + 40000; nextTeamLine = now + 20000; act = Act.Glad; line = "ally_kill"; }
        else if (events && thing == Happenings.Aced) { act = Act.Error; line = "aced"; }
        else if (events && thing == Happenings.Streak) { act = Act.Cheer; line = "streak"; }
        else if (events && thing == Happenings.Ace) { act = Act.Cheer; line = "ace"; }
        else if (events && thing == Happenings.BigObjective) { act = Act.Glad; line = "objective_big"; }
        // The result is shown before the game's closing screen hides her.
        else if (events && thing == Happenings.Won) { cheerUntil = now + 8000; act = Act.Dance; line = "won"; }
        else if (events && thing == Happenings.Lost) { cheerUntil = now + 8000; act = Act.Error; line = "lost"; }
        else if (events && thing == Happenings.Ended) { cheerUntil = now + 8000; act = Act.Heart; line = "gg"; }
        else if (events && thing == Happenings.Pdf && !Telling) { act = Act.Read; line = "read"; }
        // Almost empty: she asks for the charger, but only of someone who is there, and without cutting what she was just telling.
        else if ((trialDir == null ? ambient.BatteryLow : trialLow) && now >= nextBattery && idle < PresentMs && !Telling) { nextBattery = now + BatteryGapMs; act = Act.Scold; line = "battery"; }
        else if (typingBegan && !helping) {                       // ten seconds of typing: she works alongside, for as long as it lasts
            string words = now >= nextTypingLine ? "typing" : null;
            if (words != null) nextTypingLine = now + TypingLineGapMs;
            if (clip != Act.Work) { act = Act.Work; line = words; }
            else if (words != null) { said = words; Say(Lines.Pick(words, random)); }      // she had just sat down to it by herself
        }
        else if (watchBegan && !helping && clip != Act.Watch) { act = Act.Watch; line = watchNew && !filming ? "watch" : null; }      // in her seat beside a full-screen film she says so there
        else if (musicBegan && !helping && now >= nextDance && idle < 120000) {
            nextDance = now + DanceAgainMs;
            int feeling = mind.Feeling;
            if (feeling == Mind.Band.Tired || feeling == Mind.Band.Cross) Tell("music");       // not in the mood to dance: a word about the song
            else { act = Act.Dance; line = "music"; }
        }
        else if (breaks && !Playing && !Telling && ambient.WorkMinutes(now) >= BreakMinutes) { ambient.RestTaken(now); act = Act.Coffee; line = "break"; }
        else if (events && !Playing && DateTime.Now.Hour < 5 && idle < 60000 && now >= nextLate) { nextLate = now + LateGapMs; act = Act.Bored; line = "late"; }
        if (act == 0) return false;
        tapDue = 0; taps = 0;
        mind.IdleAction(0, now); taskEnd = now;     // woken or distracted by it: getting bored and sleepy starts over
        Play(act, line);
        return true;
    }

    /// <summary>What follows the clip that just ended.</summary>
    int Next(long now, out string line) {
        line = null;
        if (down) return Act.Idle;              // held or led by the hand: she just stands
        if (clip == Act.Copy && pasteNext) { pasteNext = false; storyAt = -1; line = storyCut ? "moved" : "paste"; return Act.Paste; }     // written down, now stuck
        if (Hello && occasion != null) {        // a special day: said once, right after the hello
            line = occasion;
            int special = occasion == "ramadan" ? Act.Heart : Act.Celebrate;
            occasion = null;
            return special;
        }
        if (Hello && milestone > 0 && !Working) {
            Say(string.Format(Lines.Pick("milestone", random), milestone));
            mind.Feel(Mind.Ev.Special);
            milestone = 0;
            return Act.Heart;
        }
        if (clip == Act.Wake && greetAfterWake) { greetAfterWake = false; line = BackLine(); return line == "missed" ? Act.Celebrate : Act.Greet; }
        if (Awaiting) {                         // an open question comes before the film, the match and her laptop
            if (now >= nextAwaitLine) { nextAwaitLine = now + 90000; line = "waiting_sit"; }
            return Act.Sit;
        }
        int lead = Lead();
        if (lead == FocusGame) {                // a round of sword practice, a few seconds standing, and again
            if (clip == Act.Fight) { fightRestUntil = now + (trialDir != null ? 2500 : 3000 + random.Next(2500)); return Act.Idle; }
            return clip == Act.Idle && now < fightRestUntil ? Act.Idle : Act.Fight;
        }
        if (lead == FocusFilm) return Act.Watch;        // the user is watching a film: so is she, unless they put the helpers first
        if (lead == FocusHelper) return Act.Work;
        if (Watching) return Act.Watch;         // back to the film after whatever interrupted it
        if (filming) return Act.Idle;           // the film is paused: she waits in her seat
        if (scene != null) return SceneNext(now, out line);
        if (!auto || clip != Act.Idle || menu.Visible || Idle() > PresentMs || now < nextSelf) return Act.Idle;
        return SceneBegin(now, out line);
    }

    // ------------------------------------------------------------------ copy, cut, paste
    // A programmer copies and pastes all day, so the clips are a little story told now and then: she
    // writes the copy down, and the paste that follows is the note being stuck. In between, and
    // whenever she is at her laptop or the film, a short line is the whole answer.

    const long StoryGapMs = 2 * 60000, StoryOpenMs = 90000, ClipLineGapMs = 2 * 60000, AnyClipLineGapMs = 45000,
        BurstMs = 60000, BurstQuietMs = 2 * 60000, BurstLineGapMs = 20 * 60000;
    static readonly double[] storyPace = { 1, 1.5, 2.5 };
    long storyAt = -1, nextStory, nextAnyClipLine, burstUntil, nextBurstLine;
    int storyLevel;                         // how the copy was answered: 2 with the clip, 1 with a line, 0 not at all
    bool storyCut, pasteNext;               // pasteNext: the paste came while she was still writing; it follows the writing
    readonly long[] nextClipLine = new long[3], clipTimes = new long[6];
    int clipTimeAt;

    /// <summary>The option "reacts to the computer": the watching starts and stops with it, at once.</summary>
    void SetEvents(bool on) {
        events = on;
        bool trial = Environment.GetEnvironmentVariable("AZUSA_TRIAL") != null;
        if (on) {
            if (clipWatch == null) clipWatch = new ClipWatch(() => clock.ElapsedMilliseconds, !trial);
            if (rift == null && !trial) rift = new Rift(happenings.Post);
        } else {
            if (clipWatch != null) { clipWatch.Dispose(); clipWatch = null; }
            if (rift != null) { rift.Dispose(); rift = null; }
        }
    }

    bool ClipLine(int kind, string key, long now) {
        if (now < nextClipLine[kind] || now < nextAnyClipLine || bubble.Active) return false;
        nextClipLine[kind] = now + ClipLineGapMs; nextAnyClipLine = now + AnyClipLineGapMs;
        said = key; Say(Lines.Pick(key, random));
        return true;
    }

    /// <summary>Answers a copy, a cut, a paste or a screenshot: with a clip (act), with a line, or not at all.</summary>
    void Clipboard(long now, ClipWatch.News n, out int act, out string line) {
        act = 0; line = null;
        bool copied = n.CopyAt >= 0, pasted = n.PasteAt >= 0;
        // Not now: nobody sees her, she is saying something that matters, or she is in the middle of an answer to the user.
        bool not = hiddenByQuiet || asleep || Telling || now < greetingUntil || tapDue != 0 || menu.Visible || (rift != null && rift.InGame)
            || clip == Act.Pat || clip == Act.Paste || Act.IsWalk(clip)
            || (scene == null && (clip == Act.Shy || clip == Act.Mirror || clip == Act.Read || clip == Act.Heart || clip == Act.Coffee));       // those are answers to the user; inside her own story they are only pastime
        if (n.ShotAt >= 0 && !copied && !not && now >= nextShot) { nextShot = now + ShotGapMs; act = Act.Mirror; line = "shot"; return; }
        if (!copied && !pasted) return;
        clipTimes[clipTimeAt] = now; clipTimeAt = (clipTimeAt + 1) % clipTimes.Length;
        if (not) { if (copied) storyAt = -1; return; }

        // Six in a minute: she stops answering each one for a while.
        long oldest = clipTimes[clipTimeAt];
        if (now >= burstUntil && oldest > 0 && now - oldest <= BurstMs) {
            burstUntil = now + BurstQuietMs; storyAt = -1;
            if (now >= nextBurstLine) { nextBurstLine = now + BurstLineGapMs; said = "burst"; Say(Lines.Pick("burst", random)); }
        }
        bool after = pasted && (!copied || n.PasteAt >= n.CopyAt);
        if (clip == Act.Copy) { if (after) pasteNext = true; return; }      // still writing: the paste waits for the pen
        if (now < burstUntil) return;

        bool seated = clip == Act.Work || clip == Act.Watch || clip == Act.Dance || Working || Watching;
        if (copied) {
            storyAt = now; storyCut = n.Cut;
            if (!seated && now >= nextStory) {
                nextStory = now + (long)(StoryGapMs * storyPace[pace]);
                storyLevel = 2; pasteNext = after;
                act = Act.Copy; line = n.Cut ? "cut" : "copy";
                return;
            }
            storyLevel = ClipLine(n.Cut ? 1 : 0, n.Cut ? "cut_line" : "copy_line", now) ? 1 : 0;
            if (!after) return;
        }
        bool open = storyAt >= 0 && now - storyAt <= StoryOpenMs;
        int level = storyLevel;
        storyAt = -1;
        if (!open) { ClipLine(2, "paste_line", now); return; }                // a paste on its own never gets the clip
        if (level == 2 && !seated) { act = Act.Paste; line = storyCut ? "moved" : "paste"; }
        else if (level >= 1 && !copied) { said = storyCut ? "moved" : "paste_pair"; Say(Lines.Pick(said, random)); }
    }

    // ------------------------------------------------------------------ walking

    /// <summary>Distance covered by one walking frame; matches the stride of the clip at this size.</summary>
    int Stride(int frames) { return frames * Height / 68; }

    /// <summary>Walks toward the side that has room; stays put when there is none.</summary>
    int WalkWhere() {
        Rectangle area = Screen.FromRectangle(Bounds).WorkingArea;
        int roomLeft = Left - area.Left, roomRight = area.Right - Right;
        if (Math.Max(roomLeft, roomRight) < Height / 2) return Act.Idle;
        return roomRight >= roomLeft ? Act.WalkRight : Act.WalkLeft;
    }

    void Walk(int frame) {
        int first, end;
        Act.Range(clip, clips[clip].Count, out first, out end);
        Rectangle area = Screen.FromRectangle(Bounds).WorkingArea;
        int x = walkOrigin + (clip == Act.WalkRight ? 1 : -1) * Stride(frame - first);
        int kept = Math.Max(area.Left, Math.Min(area.Right - Width, x));
        if (kept != x) walkBlocked = true;          // reached the edge of the screen: stop instead of walking on the spot
        if (kept != Left) Left = kept;
    }

    // ------------------------------------------------------------------ menu, tray, panel

    ContextMenuStrip menu;
    NotifyIcon tray;
    MoodPanel panel;

    void BuildMenu() {
        menu = new ContextMenuStrip { RightToLeft = RightToLeft.Yes };
        var moodItem = new ToolStripMenuItem("لوحة المزاج");
        moodItem.Click += delegate { TogglePanel(moodItem); };
        menu.Items.Add(moodItem);

        var actions = new ToolStripMenuItem("الحركات");
        for (int i = 1; i <= Act.Count; i++) {
            int k = i;
            if (k == Act.Drag) continue;
            actions.DropDownItems.Add(Act.Names[k], null, delegate { asleep = false; Play(k, null); if (k == Act.Sleep) sleptAt = clock.ElapsedMilliseconds; });
        }
        menu.Items.Add(actions);

        menu.Items.Add("الإعدادات…", null, delegate { ShowSettings(); });
        menu.Items.Add(new ToolStripSeparator());
        Option("إيقاف مؤقت", () => paused, v => { paused = v; if (pacer != null) pacer.Now(); });
        menu.Items.Add("إغلاق", null, delegate { Close(); });
    }

    void Option(string label, Func<bool> read, Action<bool> write) {
        var item = new ToolStripMenuItem(label) { CheckOnClick = true };
        item.Click += delegate { write(item.Checked); };
        menu.Opening += delegate { item.Checked = read(); };
        menu.Items.Add(item);
    }

    // ------------------------------------------------------------------ the settings window

    SettingsWindow prefs;
    static readonly int[] sizeSteps = { 300, 420, DefaultHeight, 720, 900, MaxHeight };

    void Changed() { SaveState(); if (pacer != null) pacer.Now(); }

    void SetPersonality(int k) {
        mind.Select(k);
        long t = clock.ElapsedMilliseconds;
        EndScene(t);
        string words; int first = SceneBegin(t, out words);
        Play(first, words);
    }

    PrefPage[] SettingsPages() {
        Bitmap[] art = {
            SettingsWindow.Picture(clips[Act.Idle], 0, 420, scratch), SettingsWindow.Picture(clips[Act.Work], 60, 420, scratch),
            SettingsWindow.Picture(clips[Act.Watch], 100, 420, scratch), SettingsWindow.Picture(clips[Act.Fight], 60, 420, scratch) };
        return new[] {
            new PrefPage("التركيز", "قد يعمل Claude، ويشتغل فيلم، وتبدأ مباراة في الوقت نفسه. اختر مع من تبقى أزوسا حينها.",
                Pref.Pictures(null,
                    new[] { "تلقائي", "Claude و Codex", "الفيلم", "اللعبة" },
                    new[] { "اللعبة، ثم الفيلم، ثم المساعد", "تبقى على لابتوبها تتابع الشغل", "تبقى جالسة تشاهد معك", "تبقى تتدرّب بسيفها" },
                    art, () => focus, k => { SetFocus(k); Changed(); }),
                Pref.Say("هذا يحدّد ما تفعله بين الأحداث فقط. طلب موافقة من Claude، أو خطأ، أو قتل في المباراة يقاطعها دائماً ثم تعود إلى اختيارك."),
                Pref.Toggle("تتابع Codex و Claude Code", "تجلس على لابتوبها ما دام مساعد يعمل", () => link, v => { link = v; Changed(); }),
                Pref.Toggle("تشاهد معك الفيديو بملء الشاشة", "يوتيوب أو مشغّل فيديو: تجلس في الزاوية بدل أن تختفي", () => film, v => { film = v; Changed(); }),
                Pref.Toggle("تتفاعل مع أحداث الجهاز والألعاب", "League of Legends، النسخ واللصق، الشاحن، الكتابة", () => events, v => { SetEvents(v); Changed(); })),
            new PrefPage("الشخصية", "طبعها يحدّد ما تميل إليه حين تكون وحدها، وكيف تردّ عليك.",
                Pref.Among("الطبع", Mind.Personalities, () => mind.Personality, k => { SetPersonality(k); Changed(); }),
                Pref.Among("النشاط", new[] { "نشيطة", "متوسطة", "هادئة" }, () => pace, k => { SetPace(k, clock.ElapsedMilliseconds); Changed(); }),
                Pref.Among("الحجم", new[] { "صغير", "وسط", "عادي", "كبير", "كبير جداً", "الأصلي" }, SizeStep, k => { SetHeight(sizeSteps[k]); Changed(); }),
                Pref.Toggle("تتصرّف من نفسها", "قصص قصيرة حسب مزاجها حين لا يحدث شيء", () => auto, v => { auto = v; Changed(); }),
                Pref.Toggle("تتكلّم", "فقاعات كلام قصيرة فوق رأسها", () => speech, v => { speech = v; if (!v) bubble.Dismiss(); Changed(); }),
                Pref.Do("لوحة المزاج", "كيف تشعر الآن ولماذا", delegate { TogglePanel((ToolStripMenuItem)menu.Items[0]); })),
            new PrefPage("التفاعلات", "ما تنتبه له حولك. أطفئ ما لا تريده.",
                Pref.Toggle("ترقص مع الموسيقى", "وتشاهد معك الفيديو في نافذة عادية", () => music, v => { music = v; Changed(); }),
                Pref.Toggle("تذكّر بالاستراحة", "كل " + BreakMinutes + " دقيقة من العمل المتواصل", () => breaks, v => { breaks = v; Changed(); }),
                Pref.Toggle("تختفي مع ملء الشاشة", "في الألعاب والعروض حتى لا تغطّي شيئاً", () => quiet, v => { quiet = v; Changed(); }),
                Pref.Toggle("إشعار فوري من Claude Code", "تنبّهك حالما يطلب الموافقة", () => hook, v => { SetHook(v); Changed(); }),
                Pref.Do("عيد ميلادي…", "اليوم الذي تهنّئك فيه", delegate { AskBirthday(); })),
            new PrefPage("النظام", "التشغيل والبطارية.",
                Pref.Toggle("تشتغل مع ويندوز", "تظهر تلقائياً بعد تسجيل الدخول", Autostart, v => { SetAutostart(v); }),
                Pref.Toggle("حركة أخف على البطارية", "إطارات أقل حين يعمل الجهاز على البطارية", () => saver, v => { saver = v; Changed(); }),
                Pref.Toggle("إيقاف مؤقت", "تقف مكانها دون حركة ولا تفاعل", () => paused, v => { paused = v; if (pacer != null) pacer.Now(); }),
                Pref.Do("أعدها إلى الزاوية", "إن ضاعت خارج الشاشة", delegate {
                    Rectangle area = Screen.PrimaryScreen.WorkingArea;
                    Location = new Point(area.Right - Width - 24, area.Bottom - Height);
                    Changed();
                }),
                Pref.Do("إغلاق أزوسا", null, delegate { Close(); })) };
    }

    int SizeStep() {
        int best = 0;
        for (int i = 1; i < sizeSteps.Length; i++) if (Math.Abs(sizeSteps[i] - Height) < Math.Abs(sizeSteps[best] - Height)) best = i;
        return best;
    }

    SettingsWindow MakeSettings() {
        return new SettingsWindow(SettingsPages(), SettingsWindow.Portrait(clips[Act.Idle], 256, scratch),
            () => Mind.Personalities[mind.Personality] + "، " + (days <= 1 ? "أول يوم معاً" : days + " يوماً معاً"), tray != null ? tray.Icon : null);
    }

    void ShowSettings() {
        if (prefs != null && !prefs.IsDisposed) { prefs.Activate(); return; }
        try {
            prefs = MakeSettings();
            prefs.Show();
            prefs.Activate();
        } catch (Exception error) { Log.Write("settings", error); }
    }

    void ShowMenu() {
        Native.SetForegroundWindow(Handle);     // so the menu closes when the user clicks elsewhere
        menu.Show(Cursor.Position);
    }

    void TogglePanel(ToolStripMenuItem item) {
        if (panel != null && !panel.IsDisposed) { panel.Close(); return; }
        panel = new MoodPanel(mind, days);
        item.Checked = true;
        panel.FormClosed += delegate { item.Checked = false; };
        Rectangle area = Screen.FromControl(this).WorkingArea;
        int x = Right + panel.Width < area.Right ? Right : Left - panel.Width;
        panel.Location = new Point(Math.Max(area.Left, x), Math.Max(area.Top, Bottom - panel.Height));
        panel.Show(this);
    }

    void RefreshPanel() {
        if (panel == null || panel.IsDisposed) return;
        panel.Working = Working; panel.Asleep = asleep;
        // What the panel says she leans to is what she then does: the story on screen, or the kind the next one will be.
        int leaning = scene != null ? scene.Family : Working ? mind.Best(true) : mind.Leaning(clock.ElapsedMilliseconds, WalkWhere() != Act.Idle);
        panel.Leaning = leaning < 0 ? mind.Best(false) : leaning;
        panel.Story = scene != null ? scene.Arabic : null;
        panel.Invalidate();
    }

    /// <summary>A tray icon made from her own face, with the same menu.</summary>
    void MakeTrayIcon() {
        try {
            const int w = 256, h = 384, side = 76;
            Frame f = clips[Act.Idle].Read(0, w, h, scratch);
            using (var face = new Bitmap(64, 64, System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) {
                unsafe {
                    fixed (byte* p = f.Pixels)
                        using (var whole = new Bitmap(f.W, f.H, f.W * 4, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, (IntPtr)p))
                        using (var g = Graphics.FromImage(face)) {
                            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                            g.DrawImage(whole, new Rectangle(0, 0, 64, 64), new Rectangle(f.HeadX - side / 2 - f.X, f.Top - 6 - f.Y, side, side), GraphicsUnit.Pixel);
                        }
                }
                IntPtr handle = face.GetHicon();
                tray = new NotifyIcon { Icon = (Icon)Icon.FromHandle(handle).Clone(), Text = "Azusa", Visible = true, ContextMenuStrip = menu };
                Native.DestroyIcon(handle);
            }
            // A double click brings her back to the corner of the main screen, wherever she was left.
            tray.DoubleClick += delegate {
                Rectangle area = Screen.PrimaryScreen.WorkingArea;
                Location = new Point(area.Right - Width - 24, area.Bottom - Height);
                Play(Act.Greet, null);
            };
        } catch (Exception error) { Log.Write("tray", error); }
    }

    // ------------------------------------------------------------------ start with Windows

    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = "AzusaFable";

    static bool Autostart() {
        try { using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey)) return key != null && key.GetValue(RunName) != null; }
        catch (System.Security.SecurityException) { return false; }
    }

    static void SetAutostart(bool on) {
        try {
            using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey)) {
                if (on) key.SetValue(RunName, "\"" + Application.ExecutablePath + "\"");
                else key.DeleteValue(RunName, false);
            }
        } catch (System.Security.SecurityException) { } catch (UnauthorizedAccessException) { }
    }
}
