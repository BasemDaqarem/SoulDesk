using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

/// <summary>What she decides to do: reactions to the helpers, to the computer and to being left alone.</summary>
sealed partial class Azusa {
    const int PollMs = 450;
    const uint PresentMs = 22000;           // input within this time means the user is at the computer
    const long BatteryGapMs = 20 * 60000, AwayGreetMs = 5 * 60000;
    static readonly int[] breakSteps = { 30, 50, 75, 100 };
    int breakEvery = 50;                    // minutes of unbroken work before she suggests a pause
    const long TypingLineGapMs = 3 * 60000, LateGapMs = 45 * 60000, DanceAgainMs = 60000;

    // Options (menu and settings.txt).
    bool auto, link, speech, music, breaks, quiet, film, saver, events;
    bool evGame = true, evClip = true, evDevice = true, evTyping = true, evKeys = true;      // the kinds of things on the computer she reacts to, each of which can be turned off
    int days;                               // calendar days she has been started on

    bool asleep, greetAfterWake, walkBlocked;
    int walkOrigin, finished;
    long nextPoll, nextMood, taskEnd, nextDance, nextBattery, nextLook, sleptAt;
    uint lastIdle;
    long nextTypingLine, nextLate = 10 * 60000, greetingUntil;
    bool wasTyping, wasWatching, wasBusy;
    bool songNew, songDue;                  // music begins at this look; it has begun and she has not answered it yet
    bool Sound { get { return music && ambient.Music && !Watching && !Playing; } }      // the sound of a video is not music to dance to
    long cheerUntil, nextShot, nextMirror;
    const long ShotGapMs = 60000, MirrorGapMs = 10 * 60000;
    /// <summary>She is in the middle of saying something that matters: small things do not cut it short.</summary>
    bool Telling { get { return scene == null && (clip == Act.Celebrate || clip == Act.Thrilled || clip == Act.Error || clip == Act.Scold || clip == Act.Greet || clip == Act.Glad || clip == Act.Victory || clip == Act.Cheer || clip == Act.Laugh || clip == Act.Wake || clip == Act.Flashed || clip == Act.Tut || clip == Act.Defeat || clip == Act.Bow || clip == Act.Potion || answering); } }
    bool answering;                         // the clip on screen is a short answer to news (a task, the match, the battery) or to a touch, or the second half of one
    /// <summary>The hello for someone who was away: a wave, or open arms when she missed them.</summary>
    bool Hello { get { return helloShown && (clip == Act.Greet || clip == Act.Glad || clip == Act.GreetBrief); } }

    bool nextAnswers;                       // what Next has just returned is an answer of Mind's, to be played as one
    int follow;                             // the second half of her answer: it comes after the clip on screen, unless anything else begins first (0: none)
    string takenTone; bool toneTaken;       // the colour of the words that go with an answer: her feeling as it was when the event came (Mind.AnswerTone)

    /// <summary>Plays an answer that Mind has just given. Its words have the colour of the feeling the clip was chosen by, not of what the event made of it.</summary>
    void Answer(int next, string line) {
        int then = mind.Then;
        takenTone = mind.AnswerTone; toneTaken = true;
        if (next == Act.Idle) { if (line != null) Tell(line); }        // not in the mood for a clip: a word is all
        else Play(next, line);
        toneTaken = false;
        follow = then;
    }

    /// <summary>One of the short looks between two stories is on screen. She is as free as when she stands.</summary>
    bool glancing;
    long nextGlimpse;
    bool Free { get { return clip == Act.Idle || glancing; } }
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
        filming = true;
        EndScene(now);
        Rectangle screen = (window != IntPtr.Zero ? Screen.FromHandle(window) : Screen.FromRectangle(Bounds)).Bounds;
        if (screen.Contains(Left + Width / 2, Top + Height / 2)) {       // on another screen she is in nobody's way: she watches from where she is
            home = Bounds; homeSaved = true;
            Bounds = FilmSeat(screen, Height);
            ApplySize();
        }
        if (clip != Act.Watch && Lead() == FocusFilm && !Awaiting) Play(Act.Watch, null);       // a helper's open question keeps her on her shelf
        filmHello = clip == Act.Watch;          // "let's watch" only when she does sit down to watch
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
    static readonly string[] smallTalk = { "heart", "heart_dance", "annoyed", "curious", "held", "stroke", "carry", "walk", "thrown", "wiggle", "dizzy", "rushed", "thrown_hard", "bumped", "slipped", "boing", "landed", "zigzag", "liftoff", "arrived", "download_more", "put_down", "sit", "sulk", "sulk_own", "fight_quiet", "game_back" };
    static bool Small(string key) { return key.StartsWith("tap_") || key.StartsWith("self_") || key.StartsWith("watch_") || key.StartsWith("work_") || Array.IndexOf(smallTalk, key) >= 0; }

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
            case Act.Error: return "tap_shy";              // the gentle ones when they are cross
            case Act.Victory: return "tap_dance";
            case Act.Dance: return taps == 2 ? "heart_dance" : "tap_dance";
            case Act.Pat: case Act.PatBrief: return "tap_pat";
            case Act.Shy: case Act.Bashful: return "tap_shy";
            case Act.DanceBrief: return "tap_dance";
            case Act.Warm: case Act.Pleased: return "tap_warm";
            case Act.Contented: return "tap_content";
            case Act.Chuckle: return "tap_chuckle";
            case Act.Giggle: return "tap_giggle";
            case Act.Wink: return "tap_wink";
            case Act.Aside: return "tap_aside";
            case Act.Pout: return "tap_pout";
            case Act.Huff: return "tap_huff";
            case Act.Joke: return "tap_joke";
            case Act.Laugh: return "tap_laugh";
            case Act.Butterfly: return "tap_butterfly";
            case Act.Curious: case Act.CuriousBrief: case Act.Glance: return "curious";
            case Act.Greet: case Act.GreetBrief: return "tap_greet";
            case Act.Scold: return "tap_scold";
        }
        return null;
    }
    /// <summary>A match is running (League of Legends says so itself): her place is sword practice beside the player.</summary>
    bool Playing { get { return events && evGame && rift != null && rift.InGame; } }
    bool clickThrough;                      // during a match clicks pass through her to the game
    long nextDownload, nextDownloadLine, nextAssist, nextObjective, nextAllyClip, nextTeamLine;

    // ------------------------------------------------------------------ in a match
    GameKeys gameKeys;                      // the two keys, while the user allows it
    int flashChoice;                        // the key Flash is on, when the user says so: 0, GameKeys.D or GameKeys.F
    bool fallen;                            // struck down with the player, she lies on the ground until they are alive again
    int kills;                              // the player's kills in this match that she answered: the bow takes turns with a small gladness
    long nextBow, nextGlad, nextSmallWord, itemDue, potionDue, nextQuietRibbons;
    int quietLast; bool quietNext;          // what she did last in a quiet match, and whether the sword has opened this one
    bool quietOn;                           // such a clip is running as that, and not as the answer to something
    int quietMatch;                         // the match this count belongs to: every match begins with the sword
    const long BowGapMs = 3 * 60000, GladGapMs = 30000, SmallWordGapMs = 20000, PotionOpenMs = 25000, ItemOpenMs = 60000, QuietRibbonsGapMs = 12 * 60000;
    /// <summary>The player is dead right now, as far as the game tells.</summary>
    bool PlayerDead { get { return Playing && rift.Dead; } }
    /// <summary>She is on the ground: falling, or waiting there with her hourglass.</summary>
    bool Fallen { get { return clip == Act.Defeat || clip == Act.Hourglass; } }
    /// <summary>One of the clips she fills a quiet match with, between two rounds of the sword.</summary>
    static bool QuietTurn(int clip) { return clip == Act.Tense || clip == Act.Cheer || clip == Act.Ribbons || (Act.Shield != 0 && clip == Act.Shield); }

    /// <summary>
    /// A quiet match is no sword practice with breaks: the sword opens it, and from then on she takes turns, never the same
    /// twice in a row. By lot: the sword and the shield as often as each other (twice in seven each), watching anxiously
    /// twice, cheering once; without a shield film the sword twice in five, watching twice, cheering once. Rarely the ribbons.
    /// </summary>
    int QuietClip(long now) {
        NewMatch();
        quietOn = false;
        int pick;
        if (!quietNext) { quietNext = true; pick = Act.Fight; }
        else if (now >= nextQuietRibbons && quietLast != Act.Ribbons && random.Next(7) == 0) pick = Act.Ribbons;
        else {
            var lot = new System.Collections.Generic.List<int> { Act.Fight, Act.Fight, Act.Tense, Act.Tense, Act.Cheer };
            if (Act.Shield != 0) { lot.Add(Act.Shield); lot.Add(Act.Shield); }
            lot.RemoveAll(k => k == quietLast);
            pick = lot[random.Next(lot.Count)];
        }
        if (pick == Act.Ribbons) nextQuietRibbons = now + QuietRibbonsGapMs;
        if (pick == Act.Tense) Hold(6000 + random.Next(6000));       // she stays in its calm stand for a while
        quietOn = pick != Act.Fight;
        return quietLast = pick;
    }

    /// <summary>Another match than the one her turns were counted in: the count begins again, with the sword.</summary>
    void NewMatch() { if (rift != null && rift.Match != quietMatch) { quietMatch = rift.Match; quietNext = false; quietLast = 0; potionDue = itemDue = 0; } }

    /// <summary>A word about the match that needs no clip, not more often than every 20 seconds, and never over another word.</summary>
    void SmallWord(string key, long now) {
        if (now < nextSmallWord || bubble.Active) return;
        nextSmallWord = now + SmallWordGapMs;
        Tell(key);
    }

    /// <summary>The words for what the player's side took: by its name where she knows it.</summary>
    string ObjectiveLine(bool big) {
        string name = rift != null ? rift.Objective : null;
        return name != null && Lines.Has("objective_" + name) ? "objective_" + name : big ? "objective_big" : "objective";
    }

    int milestone;                          // a round number of days together, celebrated after the greeting
    int sessionEvent;                       // set by Windows when the session is locked (1) or unlocked (2)

    void OnSessionSwitch(object sender, Microsoft.Win32.SessionSwitchEventArgs e) {
        if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionLock) System.Threading.Interlocked.Exchange(ref sessionEvent, 1);
        else if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionUnlock) System.Threading.Interlocked.Exchange(ref sessionEvent, 2);
    }

    bool heldAsk;                           // ... and among it a question, which something else came before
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
    bool Working { get { return (link && (agents.Busy || trialHelper) && (!Playing || focus == FocusHelper)) || (events && evTyping && ambient.Typing && !Playing); } }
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

    /// <summary>She is in the user's hand, or still sliding from a throw.</summary>
    bool InHand { get { return down || dragging || gliding; } }

    /// <summary>What she goes back to when a reaction is over or she is put down.</summary>
    int Rest() { if (Awaiting) return Act.Sit; if (fallen && PlayerDead) return Act.Hourglass; int lead = Lead(); return lead == FocusGame ? Act.Fight : lead == FocusFilm ? Act.Watch : lead == FocusHelper ? Act.Work : readPhase ? Act.Read : Act.Idle; }

    // Reading along. While the user has a PDF in front she reads her own book beside them, in turns: two minutes over the
    // book, then three minutes to herself (her little stories, a look around), and again, for as long as the PDF is there.
    // Like her place at the laptop or beside a film, whatever happens interrupts it and she goes back to it afterwards.
    // A match, a film and a helper at work come before it.
    const long ReadMs = 2 * 60000, ReadFreeMs = 3 * 60000, ReadLineGapMs = 10 * 60000;
    bool readOpen, readPhase, trialPdf;     // a PDF is in front; and this is one of the turns over her book
    long readFrom, nextReadLine;

    /// <summary>Is a PDF in front, and is this one of her turns over the book? Kept up to date at every look, also while she is held or the computer is locked.</summary>
    void ReadTurns(long now) {
        bool open = events && evClip && (trialDir == null ? happenings.PdfOpen : trialPdf);
        if (open && !readOpen) readFrom = now;          // the turns are counted from the moment the reading began
        readOpen = open;
        readPhase = open && (now - readFrom) % (ReadMs + ReadFreeMs) < ReadMs;
    }

    /// <summary>Her turn over the book has come and she is free: she picks it up.</summary>
    void ReadAlong(long now) {
        if (!readPhase || InHand || asleep || tapDue != 0 || menu.Visible || Awaiting || Lead() != FocusAuto) return;
        if (scene != null) EndScene(now);
        if (!Free) return;                              // a reaction plays out first; she picks the book up after it (see Next)
        bool word = now >= nextReadLine && !Telling;
        if (word) nextReadLine = now + ReadLineGapMs;
        Play(Act.Read, word ? "read" : null);
    }

    /// <summary>The words for the user's return: what was finished meanwhile, or a plain welcome.</summary>
    string BackLine() { if (missed == 0) return "back"; missed = 0; return "missed"; }

    DateTime moodAt = DateTime.MinValue;
    bool resumed;                           // a pause has just ended
    long presentAt;                         // the last moment the user was certainly there without touching anything: watching
    long lockedAt, nextSulk, nextSave = 300000;
    bool toldLosing;
    string saidTone;                        // the colour of the last line, when it had one
    internal static readonly System.Collections.Generic.Dictionary<string, int> feltBy = new System.Collections.Generic.Dictionary<string, int> {
        { "back", Mind.Ev.Back }, { "missed", Mind.Ev.Back }, { "held", Mind.Ev.Held }, { "waiting", Mind.Ev.Waiting }, { "music", Mind.Ev.Music }, { "watch", Mind.Ev.Video },
        { "drive", Mind.Ev.Small }, { "headphones", Mind.Ev.Small }, { "speakers", Mind.Ev.Small }, { "read", Mind.Ev.Small }, { "copy", Mind.Ev.Small }, { "cut", Mind.Ev.Small }, { "shot", Mind.Ev.Small },
        { "download", Mind.Ev.Good }, { "plugged", Mind.Ev.Good }, { "charged", Mind.Ev.Good }, { "online", Mind.Ev.Good }, { "offline", Mind.Ev.Bad }, { "limit", Mind.Ev.Bad },
        { "double", Mind.Ev.Big }, { "died_flash", Mind.Ev.DiedFunny }, { "revived", Mind.Ev.Small }, { "healed", Mind.Ev.Small }, { "item", Mind.Ev.Good }, { "recall", Mind.Ev.Small },
        { "objective_baron", Mind.Ev.Big }, { "objective_elder", Mind.Ev.Big }, { "unplugged", Mind.Ev.Bad }, { "battery", Mind.Ev.Battery },
        { "game", Mind.Ev.GameStart }, { "kill", Mind.Ev.Kill }, { "ally_kill", Mind.Ev.AllyKill }, { "streak", Mind.Ev.Big }, { "ace", Mind.Ev.Big }, { "objective_big", Mind.Ev.Big },
        { "died", Mind.Ev.Died }, { "died_funny", Mind.Ev.DiedFunny }, { "aced", Mind.Ev.Aced }, { "won", Mind.Ev.Won }, { "lost", Mind.Ev.Lost }, { "gg", Mind.Ev.Ended },
        { "birthday", Mind.Ev.Special }, { "newyear", Mind.Ev.Special }, { "eid", Mind.Ev.Special }, { "ramadan", Mind.Ev.Special } };

    /// <summary>
    /// Says the line for this moment in the colour of her feeling, and lets the moment move her. The words of an answer go by
    /// the feeling the answer was chosen by (see Answer).
    /// </summary>
    void Tell(string key) {
        string tone = toneTaken ? takenTone : mind.Tone; bool toned;
        if (mind.Gentle && (tone == "cross" || key == "annoyed" || key == "thrown_hard" || key == "slipped" || key == "battery") && Lines.Has(key + ".gentle")) tone = "gentle";      // she asks, she does not scold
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
        if ((Free || clip == Act.Think || clip == Act.Puzzled) && tapDue == 0 && !menu.Visible) Play(Act.Work, null);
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
    readonly System.Collections.Generic.List<int> sceneTrace = new System.Collections.Generic.List<int>();
    static readonly long[] sceneLineGap = { 6 * 60000, 10 * 60000, 18 * 60000 };

    /// <summary>Begins the story that fits her now. Returns its first clip, or Idle when there is none to tell.</summary>
    int SceneBegin(long now, out string line) {
        line = null;
        int index = mind.Plan(now, WalkWhere() != Act.Idle);
        return index < 0 ? Act.Idle : SceneStart(index, now, out line);
    }

    int SceneStart(int index, long now, out string line) {
        scene = Scenes.All[index]; sceneIndex = index; sceneDone = false; pauseUntil = 0;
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
            if (step.Line != null && (step.Line != "sulk" || (now >= nextSulk && mind.Feeling == Mind.Band.Cross))       // "hmph" is for when she is cross, not for when she is only grumpy
                && Chats("scene", 1, (long)(sceneLineGap[pace] * (.8 + .6 * random.NextDouble())), true, now)) {
                line = step.Line;
                if (line == "sulk") { nextSulk = now + 60 * 60000; line = SulkLine(); }
            }
            if (step.HoldMs > 0) Hold(step.HoldMs);
            return next;
        }
        mind.Told(sceneIndex, now);
        sceneDone = true;
        bool low = Low(scene.Family);
        EndScene(now);
        // A low story does not end in the smile she stands with: on her stool she stays seated, or stands without a smile, for a good part of the time until the next.
        // At the lively pace the next story would follow in seconds: low, she takes her time.
        if (low && (trialDir == null || trialGlimpse) && mind.Feeling != Mind.Band.Happy && mind.Feeling != Mind.Band.Excited) { nextSelf = Math.Max(nextSelf, now + 14000 + random.Next(12000)); glimpse = true;
            bool tears = Seated(clip) && clip != Act.Tearful && mind.Feeling == Mind.Band.Sad && trialDir == null && random.Next(2) == 0;       // sad, she is as often near to tears as lost in thought
            Hold((int)Math.Min(nextSelf - now, tears ? 12000 : 25000 + random.Next(20000)));
            if (tears) return Act.Tearful;
            return AfterLow(clip, Upright(), trialDir != null || random.Next(100) >= 60);
        }
        return Act.Idle;
    }

    static bool Seated(int clip) { return clip == Act.Stare || clip == Act.Sigh || clip == Act.Tearful; }

    /// <summary>
    /// What a low story passes into, by its last clip. On her stool she stays there; having sat there already, she more often gets
    /// up. From her feet she stands on without a smile. "upright": the way of standing her feeling asks for.
    /// </summary>
    internal static int AfterLow(int last, int upright, bool stay) {
        if (Seated(last)) return last == Act.Stare && !stay ? upright : Act.Stare;
        return upright == last ? Act.Quiet : upright;
    }

    /// <summary>Standing without a smile, in the way of her feeling: sad, often with her eyes on the ground; cross, often with folded arms (the gentle ones do not).</summary>
    int Upright() {
        int own = mind.Feeling == Mind.Band.Sad ? Act.Sorrow : mind.Feeling == Mind.Band.Cross && !mind.Gentle ? Act.Folded : Act.Quiet;
        return random.Next(2) == 0 ? own : Act.Quiet;
    }

    static bool Low(int family) { return family == Mind.Family.Tired || family == Mind.Family.Sulky || family == Mind.Family.Blues; }
    /// <summary>
    /// A word while she is cross. When it came over her by itself it is nobody's doing, and she says so. The reason the panel
    /// gives decides, not whether some moment of her own holds her: a dull book does not explain being shaken.
    /// </summary>
    string SulkLine() { return SulkLine(mind.WhyKey); }
    internal static string SulkLine(string why) { return why == "cross.own" ? "sulk_own" : "sulk"; }

    bool glimpse;                           // the Play that follows is a look between two stories
    /// <summary>While she stands between two stories: a short look now and then that suits her feeling, or Idle to stand on.</summary>
    int Glimpse(long now) {
        if (trialDir != null && !trialGlimpse) return Act.Idle;      // the trial counts her clips: it asks for these when it wants them
        if (now < nextGlimpse) return Act.Idle;
        nextGlimpse = now + 14000 + random.Next(14000);
        int look = mind.Glimpse(now);
        if (look == Act.Stare || look == Act.Quiet || look == Act.Folded || look == Act.Sorrow) Hold(10000 + random.Next(12000));
        glimpse = true;
        return look;
    }
    bool trialGlimpse;
    int shownBrought;                       // how much had happened when a story was last brought forward
    int shownFeeling;                       // the feeling the last short look was asked for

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
        if (mind.Jars(sceneIndex)) { EndScene(now); return Act.Idle; }       // her feeling has turned meanwhile: the rest of it would not be true any more
        return SceneStep(sceneStep + 1, now, out line);
    }

    /// <summary>The story is over or was cut: the standing that the pace option asks for starts now.</summary>
    void EndScene(long now) {
        if (scene == null) return;
        int family = scene.Family;
        scene = null; pauseUntil = 0; sceneOwn = false;
        double gap = paceGap[pace] * (.7 + .6 * random.NextDouble());
        if (Low(family)) gap = gap * 1.5 + 8000;       // worn out, sulking or sad, she does less
        nextSelf = now + (long)gap;
    }

    // ------------------------------------------------------------------ how much she talks
    // Words she adds by herself (a comment, a line of a story) are rationed: never over another bubble, never
    // within three minutes of anything she said (a line of her own story: a minute and a half), each kind with its own
    // gap, and only so many an hour, by the pace option. News (a task finished, a kill, the battery) is not rationed: it is said when it happens.

    static readonly int[] chatsPerHour = { 9, 6, 3 };
    readonly long[] chatTimes = { long.MinValue / 2, long.MinValue / 2, long.MinValue / 2, long.MinValue / 2, long.MinValue / 2, long.MinValue / 2, long.MinValue / 2, long.MinValue / 2, long.MinValue / 2 };
    readonly System.Collections.Generic.Dictionary<string, long> chatNext = new System.Collections.Generic.Dictionary<string, long>();
    int chatAt;
    long shownEnd = long.MinValue / 2;      // when the last bubble has been read
    bool trialSure;                         // the trial: every chance comes up
    const long QuietMs = 3 * 60000, OwnQuietMs = 90000;

    bool Chats(string key, double odds, long gapMs, bool capped, long now) {
        if (!speech || hiddenByQuiet || locked || bubble.Active || now - shownEnd < (key == "scene" ? OwnQuietMs : QuietMs)) return false;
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
            // A real rest is a long gap, a locked screen or half an hour away. Her own nap while the user reads is only a nap,
            // and a pause of a few minutes is still the user being there.
            // A pause is neither: the time it lasted counts as whatever goes on when it ends.
            bool rested = (seconds > 300 && !resumed) || (locked && now - lockedAt >= 600000) || (idle >= 1800000 && !Watching && !hiddenByQuiet);       // two hours of a film without a touch are no rest: the user is there
            resumed = false;
            // The user gone for minutes is "away" even when she has dozed off meanwhile; her nap counts as one only while they are there.
            int doing = rested ? Mind.Doing.Resting
                : Playing ? Mind.Doing.Playing : Watching || hiddenByQuiet ? Mind.Doing.Watching        // behind a film or a game the user is still there
                : locked || idle > 300000 ? Mind.Doing.Away : clip == Act.Sleep ? Mind.Doing.Napping : Working ? Mind.Doing.Working
                : music && ambient.Music ? Mind.Doing.Watching : readOpen || idle > PresentMs ? Mind.Doing.Reading : Mind.Doing.Present;
            mind.Advance(seconds, doing);
            // What has happened goes on in a story of its kind soon after her answer, not only when the pace would have the next one.
            if (mind.BroughtCount != shownBrought) { shownBrought = mind.BroughtCount; nextSelf = Math.Min(nextSelf, now + 12000 + random.Next(18000)); }
            // A new feeling shows soon: the next short look does not wait its turn. (Only while she stands: at her laptop the film
            // of her work runs on without a cut, and her feeling is in her words.)
            if (mind.Feeling != shownFeeling) { shownFeeling = mind.Feeling; nextGlimpse = Math.Min(nextGlimpse, now); }
            // Still cross: she lets it show now and then, without a clip.
            if (mind.Feeling == Mind.Band.Cross && Free && now >= nextSulk && idle < PresentMs && !hiddenByQuiet && !bubble.Active && tapDue == 0) { nextSulk = now + 60 * 60000; Tell(SulkLine()); }
            if (now >= nextSave) { nextSave = now + 300000; NewDayCheck(); SaveState(); }
            // What the user chooses is not being kept: said once, to somebody who is there. The settings window shows it for as long as it lasts.
            if (!settings.Losing) toldLosing = false;
            else if (!toldLosing && speech && trialDir == null && !hiddenByQuiet && !locked && !asleep && !Watching && !Playing && !bubble.Active && idle < PresentMs) { toldLosing = true; Tell("unsaved"); }
            RefreshPanel();
        }
        if (trialDir != null) ambient.Pretend(now, trialTyping);
        else if (events && evTyping) ambient.Keys(now);
        else ambient.Pretend(now, false);          // turned off: she does not look
        if (now >= nextPoll) { nextPoll = now + PollMs; Sense(now); }
    }

    void Sense(long now) {
        uint idle = Idle();
        ambient.Sample(now, idle, music || film);         // the film option also needs to hear whether a video is running
        player.MinStep = saver && ambient.OnBattery ? 2 : 1;       // on battery the CPU is throttled: prepare half as many new frames

        SenseScreen(now);
        if (screenChanged) {
            // Not while a program has the screen (a game may change the resolution), nor in the moment one takes it or gives it back.
            if (wasBusy || filming || locked || displayOff) screenAt = now;
            else if (!InHand && now - screenAt >= 2000) { screenChanged = false; Refit(); }
        }

        int evt, power, session, thing; ClipWatch.News news;
        TakeEvents(now, out evt, out power, out session, out thing, out news);
        ReadTurns(now);
        // Her own story stops when there is work, a film or a match, and when nobody can see her. This also covers the
        // step in which she sits at her laptop by herself: typing that begins then starts no clip, so nothing else would end it.
        if (scene != null && (Working || Watching || Playing || filming || hiddenByQuiet || locked || asleep || Awaiting)) EndScene(now);

        // Listened to also while she is held, locked away or hidden: music that went on all the time does not begin when she is back.
        songNew = ambient.SongBegins(Sound, now);
        if (songNew) songDue = true;
        if (HeldBack(ref evt, ref power, ref thing, session, idle)) return;
        if (link && evt != 0) { HelperEvent(evt, now, idle); return; }

        // Sitting through a film the user touches nothing, and is there all the same: that time is no absence.
        if (Watching || filming) { presentAt = now; taskEnd = now; }
        uint was = (uint)Math.Min((long)lastIdle, now - presentAt);
        lastIdle = idle;
        bool awaiting = Awaiting;
        if (wasAwaiting && !awaiting && clip == Act.Sit && scene == null) Play(Rest(), null);       // answered: straight back to what goes on
        wasAwaiting = awaiting;
        if (React(now, idle, power, session, thing, news)) return;
        ReadAlong(now);
        if (awaiting && clip == Act.Sit && now >= nextAwaitLine && !bubble.Active) { nextAwaitLine = now + 90000; Tell("waiting_sit"); }       // a gentle reminder now and then
        SmallTalk(now);
        LeftAlone(now, idle, was);
    }

    int ScreenNow() { return trialDir == null ? Native.ScreenState() : trialScreen ? trialState : 0; }

    void StepAside(bool away) { hiddenByQuiet = away; Native.ShowWindow(Handle, away ? Native.SW_HIDE : Native.SW_SHOWNOACTIVATE); }

    /// <summary>
    /// What has the screen: a game, a film, a presentation, or nothing in particular. From that she takes her small seat
    /// beside a film, steps aside for a full-screen program, and lets clicks through to a match.
    /// </summary>
    void SenseScreen(long now) {
        // Stay out of the way of full-screen apps, games and presentations.
        int screen = ScreenNow();
        bool busyNow = screen >= 2 && screen <= 4;
        string front = "", title = ""; bool self = false; IntPtr frontWindow = IntPtr.Zero;
        // Only when something depends on it: with films and events both turned off she does not look what the program is.
        if (busyNow && !film && !events && !filming) self = trialDir == null && Native.OwnFront();
        else if (busyNow || filming) { if (trialDir == null) frontWindow = Native.Foreground(out front, out title, out self); else front = trialFront ?? ""; }
        int kind = Native.Kind(front, title);
        // The window in front is not always the one that has the screen: a player opened from elsewhere may not have the focus.
        if (busyNow && !self && film && kind != Native.KindPlayer && trialDir == null) {       // also behind a program she does not know: players are often started from one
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
        if (!InHand) {
            if (!filming && fits) EnterFilm(now, frontWindow);
            else if (filming && !fits) LeaveFilm();
        }
        if (clickThrough && !Playing) cheerUntil = Math.Max(cheerUntil, now + 1000);       // the match has ended in this very look: she stays to tell how
        bool busyScreen = quiet && busyNow && now >= cheerUntil && !Playing && !filming;       // she stays for a match she reacts to, and for a film
        if (Playing != clickThrough) {          // over a game a click meant for the game must not land on her
            clickThrough = Playing; lastRiftAt = now;
            Native.ClickThrough(Handle, clickThrough);
        }
        if (busyScreen != hiddenByQuiet) {
            if (busyScreen) { bubble.Dismiss(); gliding = false; }      // unseen she would never come to rest, and count as in the hand
            StepAside(busyScreen);
        }
        if (filmHello && !hiddenByQuiet) { filmHello = false; if (now >= nextFilmHello) { nextFilmHello = now + 20 * 60000; Tell("watch_full"); } }
        if (gameBack && !hiddenByQuiet) { gameBack = false; if (Chats("game_back", 1, 30 * 60000, false, now)) Tell("game_back"); }
    }

    /// <summary>Follows Codex and Claude Code only while the user wants it. Turned on again, she begins with what is written from then on.</summary>
    void FollowHelpers() {
        if (agents.On == link) return;
        agents.Dispose();
        agents = new Agents(link) { Infer = !hook };
    }

    /// <summary>Collects what happened since the last look: from the helpers, the power, the session, the computer, the clipboard. What the user turned off is dropped here.</summary>
    void TakeEvents(long now, out int evt, out int power, out int session, out int thing, out ClipWatch.News news) {
        FollowHelpers();
        evt = agents.Poll(now);
        power = ambient.TakePowerEvent();
        session = System.Threading.Interlocked.Exchange(ref sessionEvent, 0);
        thing = happenings.Take(now, events && evDevice, events && evClip);
        news = clipWatch != null ? clipWatch.Take(now) : ClipWatch.News.None;     // never kept for later: an old copy is no news
        if (trialDir != null) {                 // the trial supplies the events itself; only the hook's signal is real
            if (thing != Happenings.Asked && thing < Happenings.GameStart) thing = 0;      // ... and what the trial's own pretended match reports
            if (trialThing != 0) { thing = trialThing; trialThing = 0; }
            power = trialPower; trialPower = 0;
        }
        // What the user turned off never reaches her: neither as a clip, nor as a line, nor as a feeling.
        if (!evGame && thing >= Happenings.GameStart) thing = 0;
        if (!evDevice) { power = 0; if (thing >= Happenings.Drive && thing <= Happenings.Speakers) thing = 0; }
        if (!evClip) news = ClipWatch.News.None;
        if (thing == Happenings.Asked) { thing = 0; agents.Ask(); if (evt == 0) evt = Agents.Waiting; else heldAsk = true; }      // Claude Code said so itself, through its hook
        if (thing >= Happenings.GameStart) lastRiftAt = now;
        if (session == 1) { locked = true; bubble.Dismiss(); SaveState(); }
        else if (session == 2) {
            locked = false; if (clipWatch != null) clipWatch.Refresh();
            // The hello comes first; what arrived with the unlocking (the network back, the headphones) is told right after it.
            // Of the same thing the news of this moment is the newer one.
            if (thing != 0 && (heldThing == 0 || SameKind(thing, heldThing))) heldThing = thing;
            if (power != 0) heldPower = power;
            thing = 0; power = 0;
        }
    }

    /// <summary>
    /// Nobody can see an answer now (she is in the user's hand, the computer is locked, she is hidden): what happened is
    /// kept for later, and true is returned. Otherwise what was kept earlier is handed back to be answered now.
    /// </summary>
    bool HeldBack(ref int evt, ref int power, ref int thing, int session, uint idle) {
        // Whatever happens while she is in the user's hand, or while the computer is locked, waits until
        // she is free again: a finished task is still celebrated, a plugged charger still noticed.
        if (heldEvt == Agents.Waiting && !agents.Asking) heldEvt = 0;           // answered meanwhile
        if (evt == Agents.Waiting || heldEvt == Agents.Waiting) heldAsk = true;
        bool kept = Ends(heldEvt);
        if (evt == 0 || (kept && !Ends(evt))) evt = heldEvt;
        if (power != 0) heldPower = 0;          // the newer news of the same thing
        if (thing != 0 && (hiddenByQuiet || SameKind(thing, heldThing))) heldThing = 0;
        if (session != 2 && (!answering || hiddenByQuiet)) {       // the hello, or the news of a task, is shown to its end first
            if (power == 0) power = heldPower;
            if (thing == 0) { thing = heldThing; heldThing = 0; }
            heldPower = 0;
        }
        heldEvt = 0;
        // Hidden behind a full-screen program nobody would see her answer either. What a helper reported waits like the
        // rest; what happened to the computer meanwhile (a charger, the headphones) is let go: told hours later it is no news.
        // (The end of a match is the exception: its result brings her out over the closing screen.)
        bool result = thing == Happenings.Won || thing == Happenings.Lost;
        if (InHand || locked || (hiddenByQuiet && !result)) {
            if (Ends(evt) || evt == Agents.Waiting) heldEvt = evt;       // a question asked meanwhile is still open afterwards
            if (!hiddenByQuiet || locked) { if (power != 0) heldPower = power; if (thing != 0) heldThing = thing; }
            lastIdle = idle;
            return true;
        }
        if (evt != 0) { if (power != 0) heldPower = power; if (thing != 0) heldThing = thing; }      // the task is told now; this after it
        if (heldAsk) {
            heldAsk = false;
            if (agents.Asking) {
                if (!Ends(evt)) evt = Agents.Waiting;
                else { awaitSince = clock.ElapsedMilliseconds; nextAwaitLine = 0; }      // the celebration first; then she sits down with the question (see Next)
            }
        }
        if (evt == 0 && power != 0 && thing != 0 && thing < Happenings.GameStart) { heldThing = thing; thing = 0; }       // one after the other
        return false;
    }

    /// <summary>The news that closes a task: it is done, it failed, or the helper's allowance is used up.</summary>
    static bool Ends(int evt) { return evt == Agents.Finished || evt == Agents.Failed || evt == Agents.Limited; }

    /// <summary>Two pieces of news about the same thing: the newer one is the one that counts.</summary>
    static bool SameKind(int a, int b) {
        return a == b || (a == Happenings.Online || a == Happenings.Offline) && (b == Happenings.Online || b == Happenings.Offline)
            || (a == Happenings.Headphones || a == Happenings.Speakers) && (b == Happenings.Headphones || b == Happenings.Speakers);
    }

    /// <summary>A helper started, finished, failed, stopped, asked, or reported on its own helpers.</summary>
    void HelperEvent(int evt, long now, uint idle) {
        taskEnd = now; lastIdle = idle;
        if (evt == Agents.Handed || evt == Agents.Progress) { HelperNews(evt, now, idle); return; }
        if (evt == Agents.Waiting) {            // she waves: the helper needs an answer. Then she sits and waits (see Next).
            if (!Awaiting || clip != Act.Sit) { Play(Act.Greet, "waiting"); answering = true; }       // nothing smaller cuts it short
            awaitSince = now; nextAwaitLine = 0;
            return;
        }
        if (evt == Agents.Stopped) { if (!Telling && clip != Rest() && !(Playing && Lead() == FocusGame)) Play(Rest(), null); return; }     // helpers may still be at work in the background: then she stays at hers
        // Claude's allowance is used up: nobody's fault. She gets up from her work, sad, and says so.
        if (evt == Agents.Limited) { Answer(mind.Answer(Mind.On.Limit, now), "limit"); answering = true; return; }
        if (evt == Agents.Finished) { finished++; if (idle > 60000 && !Watching && !filming) missed++; }     // watching a film without a touch is not being away
        int answer = mind.TaskEvent(evt, finished, now);
        bool party = answer == Act.Dance && finished % 5 == 0;
        // A task that was already running when she appeared does not cut her hello short.
        if (evt == Agents.Started && now < greetingUntil) return;
        Answer(answer, evt == Agents.Started ? "start" : evt == Agents.Failed ? (answer == Act.Scold ? "fail_cross" : "fail") : party ? "done5" : mind.Relieved ? "relief" : agents.WithHelpers ? "team_done" : "done");
        answering = evt != Agents.Started;
    }

    long nextWorkLine; bool trialWorkTalk;     // the trial hears these words only in the step that is about them
    /// <summary>
    /// At her laptop she says now and then, about every 45 seconds, what the work is: writing, running something,
    /// reading, looking something up, or waiting for helpers. Known from the name of the helper's last tool alone.
    /// </summary>
    void WorkTalk(long now) {
        if (trialDir != null && !trialWorkTalk) return;
        if (clip != Act.Work || !Working) { nextWorkLine = now + (trialDir != null ? 1500 : 20000); return; }      // the first word comes a while after she sat down
        if (now < nextWorkLine || !speech || hiddenByQuiet || locked || bubble.Active || Awaiting || InHand) return;
        nextWorkLine = now + (trialDir != null ? 4000 : 38000 + random.Next(16000));
        int doing = link && agents.Busy ? agents.Doing : -1;
        Tell(doing < 0 ? "work_typing" : doing == Agents.DoingWrite ? "work_write" : doing == Agents.DoingRun ? "work_run" : doing == Agents.DoingRead ? "work_read"
            : doing == Agents.DoingWeb ? "work_web" : doing == Agents.DoingTeam ? "work_team" : "work_any");
    }

    /// <summary>A rare word beside a film, and during a long quiet stretch of a match.</summary>
    void SmallTalk(long now) {
        WorkTalk(now);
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
    }

    const long BoredLineGapMs = 50 * 60000;
    long nextBoredLine;
    /// <summary>With nothing happening: the news she kept for the user's return, the sword again, boredom, sleep and waking, the welcome back.</summary>
    void LeftAlone(long now, uint idle, uint was) {
        // Back at the computer after a task finished unseen: she tells the good news.
        if (missed > 0 && !asleep && was > 60000 && idle < 1500 && !(link && agents.Busy)) {
            missed = 0; mind.IdleAction(0, now); taskEnd = now;
            Answer(mind.Answer(Mind.On.Done, now), "missed");
            return;
        }
        // Back from a longer absence while a helper is still at work: she stays at it, and is glad all the same.
        if (was > AwayGreetMs && idle < 1500 && !asleep && link && agents.Busy) mind.Feel(Mind.Ev.Back);
        // During a match: after a short stand she takes up the sword again.
        if (Playing && Lead() == FocusGame && clip == Act.Idle && now >= fightRestUntil && !asleep && !down && tapDue == 0 && !menu.Visible) { Play(fallen && PlayerDead ? Act.Hourglass : QuietClip(now), null); return; }
        if (!auto || tapDue != 0 || menu.Visible) return;

        uint away = (uint)Math.Min(Math.Min((long)idle, now - taskEnd), now - presentAt);
        if (asleep) {
            if (away < 1500) {      // the user is back
                mind.IdleAction(0, now);
                greetAfterWake = now - sleptAt > AwayGreetMs || missed > 0;
                Play(Act.Wake, greetAfterWake ? "wake_up" : "wake");        // the welcome that follows speaks of the return, this only of the nap
            }
            return;
        }
        if ((link && agents.Busy) || Watching || filming || readPhase) return;      // nor does she get bored or sleepy during a film, or over her book
        if (Playing) return;                    // no boredom, sleep or mirror while the player is in a match
        int bored = (scene != null || glancing) && clip != Act.Idle ? 0 : mind.IdleAction(away, now);       // a step on screen plays out first
        if (bored != 0) {
            if (bored == Act.Sleep) sleptAt = now;
            // The sigh is always seen; "I'm bored" is said only when that is what she feels, and not at every pause of the user.
            bool word = bored == Act.Bored && (Mind.Dull(mind.Feeling, mind.Mild) || trialSure) && now >= nextBoredLine;
            if (word) nextBoredLine = now + BoredLineGapMs;
            Play(bored, bored == Act.Sleep ? "sleep" : word ? "bored" : null);
            return;
        }
        if (Free && was > AwayGreetMs && idle < 1500) Answer(mind.Welcome(now), BackLine());
        // Back after a minute or a few: caught fixing her hair.
        else if (was > 60000 && was <= AwayGreetMs && idle < 1500 && now >= nextMirror && mind.Taking <= Mind.Side.Calm && !Telling && !Working && clip != Act.Mirror && trialDir == null) {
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
        bool typing = events && evTyping && ambient.Typing && !Playing, sound = Sound;
        bool helping = link && agents.Busy;
        bool typingBegan = typing && !wasTyping;
        if (!songNew && !helping && idle >= 120000) songDue = false;       // begun while a helper is at work, it is answered when she stands about again
        bool musicBegan = sound && songDue && (songNew || Free);
        wasTyping = typing; wasWatching = watching;
        int act = 0, on = -1; string line = null;      // "on": the row of her table of answers; without one the clip is always the same
        int clipAct = 0; string clipLine = null;
        if (events && session != 2 && power == 0 && thing == 0) Clipboard(now, news, out clipAct, out clipLine);
        // In a match the small things get a word, not a clip: the sword goes on.
        bool lying = Fallen || (fallen && PlayerDead);
        // What waited for her to be free (a potion, the gladness about an item) comes now, as if it had just happened: never over
        // other news, never over her own words, and never after its time.
        if (events && thing == 0 && (potionDue > 0 || itemDue > 0) && !lying && (!Telling || (quietOn && QuietTurn(clip))) && !bubble.Active && clip != Act.Potion && clip != Act.GladBrief) {
            bool potion = potionDue > 0; long until = potion ? potionDue : itemDue;
            if (potion) potionDue = 0; else itemDue = 0;
            if (now < until && Playing) thing = potion ? Happenings.Healed : Happenings.Item;
        }
        if (events && thing == Happenings.GameStart) { kills = 0; nextBow = nextGlad = itemDue = 0; fallen = false; quietNext = false; quietLast = 0; }
        if (events && thing == Happenings.Level) { thing = 0; int level = rift != null ? rift.ReachedLevel : 6; SmallWord(level >= 16 ? "level16" : level >= 11 ? "level11" : "level6", now); }
        else if (events && thing == Happenings.Farm) { thing = 0; SmallWord("farm", now); }
        else if (events && thing == Happenings.Survived) { thing = 0; SmallWord("survived", now); }
        // The player is alive again. On the ground she first ends her waiting and gets up; on her feet a word is all.
        else if (events && thing == Happenings.Revived) { thing = 0; if (!Fallen) { fallen = false; if (!bubble.Active) Tell("revived"); } }      // on the ground she first ends her waiting: see Next
        // While she lies there with the player, what happens in the match gets a word and nothing more: she does not jump up for it.
        else if (events && lying && (thing == Happenings.Killed || thing == Happenings.Double || thing == Happenings.Streak || thing == Happenings.BigObjective || thing == Happenings.AllyKill || thing == Happenings.Ace || thing == Happenings.Aced)) {
            string words = thing == Happenings.Aced ? "aced" : thing == Happenings.Killed ? "kill" : thing == Happenings.Double ? "double" : thing == Happenings.Streak ? "streak" : thing == Happenings.Ace ? "ace" : thing == Happenings.AllyKill ? "ally_kill" : ObjectiveLine(true);
            thing = 0; if (!bubble.Active) Tell(words);
        }
        else if (events && lying && (thing == Happenings.Item || thing == Happenings.Healed || thing == Happenings.Recall)) { if (thing == Happenings.Item) itemDue = now + ItemOpenMs; if (thing == Happenings.Healed) potionDue = now + PotionOpenMs; thing = 0; }
        // A finished item bought while she drinks, or tells something bigger: she is glad about it right after, if that is soon.
        else if (events && thing == Happenings.Item && (clip == Act.Potion || clip == Act.GladBrief || (Telling && !(quietOn && QuietTurn(clip))))) { thing = 0; itemDue = now + ItemOpenMs; }
        // The way home: the ribbons, from standing or from what she fills a quiet match with. Never over the bow or a celebration.
        else if (events && thing == Happenings.Recall && !(clip == Act.Idle || clip == Act.Fight || (QuietTurn(clip) && clip != Act.Ribbons))) thing = 0;
        // Health filled up while she tells something bigger: the potion waits for it, it is not lost.
        else if (events && thing == Happenings.Healed && ((Telling && clip != Act.Ribbons) || clip == Act.GladBrief)) { thing = 0; potionDue = now + PotionOpenMs; }
        // A second double kill while the bow is still drawn: the same arrow counts for both.
        else if (events && thing == Happenings.Double && clip == Act.Bow) { thing = 0; Tell("double"); }
        else if (events && thing == Happenings.Killed && clip == Act.Bow) { thing = 0; if (!bubble.Active) Tell("kill"); }
        else if (events && thing == Happenings.Assist) { thing = 0; if (now >= nextAssist && !(bubble.Active && shownNews)) { nextAssist = now + 30000; said = "assist"; Say(Lines.Pick("assist", random)); } }
        else if (events && thing == Happenings.Objective) { thing = 0; if (now >= nextObjective && !(bubble.Active && shownNews)) { nextObjective = now + 10000; string words = ObjectiveLine(false); said = words; Say(Lines.Pick(words, random)); } }
        else if (events && (thing == Happenings.AllyDied || thing == Happenings.TheirObjective || thing == Happenings.Turret || thing == Happenings.TurretLost
            || (thing == Happenings.AllyKill && now < nextAllyClip))) {
            string words = thing == Happenings.AllyDied ? "ally_died" : thing == Happenings.TheirObjective ? "their_objective" : thing == Happenings.Turret ? "turret"
                : thing == Happenings.TurretLost ? "turret_lost" : "ally_kill";
            // A tower or an inhibitor is rare and big enough to be said every time; the small news of the team shares one gap.
            bool building = thing == Happenings.Turret || thing == Happenings.TurretLost;
            if (building && rift != null && rift.Structure == "inhibitor") words = thing == Happenings.Turret ? "inhibitor" : "inhibitor_lost";
            thing = 0;
            if (building || (now >= nextTeamLine && !(bubble.Active && shownNews))) { if (!building) nextTeamLine = now + 8000; said = words; Say(Lines.Pick(words, random)); }
        }
        else if (events && thing == Happenings.Downloaded && now < nextDownload) { thing = 0; if (!bubble.Active && now >= nextDownloadLine) { nextDownloadLine = now + 15000; Tell("download_more"); } }      // one file after another: a word is enough, and not for each
        // A kill: the bow for the first of the match and then in turns with a small gladness; too soon after either, a word.
        else if (events && thing == Happenings.Killed && now < nextGlad && (kills % 2 == 1 || now < nextBow)) { thing = 0; Tell("kill"); }
        if (clipAct != 0) { act = clipAct; line = clipLine; }
        else if (events && session == 2) {                            // the computer was unlocked
            greetAfterWake = false;
            // Good news first: what finished meanwhile.
            on = missed > 0 ? Mind.On.Done : Mind.On.Back; act = on == Mind.On.Back ? mind.Welcome(now) : mind.Answer(on, now); line = BackLine();
        }
        else if (events && power == Ambient.Charged) { on = Mind.On.GoodNews; line = "charged"; }
        else if (events && power == Ambient.Plugged) { on = Mind.On.GoodNews; line = "plugged"; }
        else if (events && power == Ambient.Unplugged) { on = Mind.On.BadNews; line = "unplugged"; }
        else if (events && thing == Happenings.Offline) { on = Mind.On.BadNews; line = "offline"; }
        else if (events && thing == Happenings.Online) { on = Mind.On.GoodNews; line = "online"; }
        else if (events && thing == Happenings.Drive) { on = Mind.On.NewThing; line = "drive"; }
        else if (events && thing == Happenings.Downloaded) { nextDownload = now + (trialDir != null ? 3000 : 25000); on = Mind.On.GoodNews; line = "download"; }
        else if (events && thing == Happenings.Headphones) { on = Mind.On.NewThing; line = "headphones"; }
        else if (events && thing == Happenings.Speakers) { on = Mind.On.NewThing; line = "speakers"; }
        else if (events && thing == Happenings.GameStart && now >= cheerUntil) { cheerUntil = now + 160L * 1000 / Clip.Fps; act = Act.Cheer; line = "game"; }
        // The player's death. Flash wasted first, then every third one, else she falls with them (and waits there: see Next).
        else if (events && thing == Happenings.DiedFlashed) { act = Act.Flashed; line = "died_flash"; }
        else if (events && thing == Happenings.DiedFunny) { act = Act.Tut; line = "died_funny"; }
        else if (events && thing == Happenings.Died) { act = Act.Defeat; line = "died"; }
        else if (events && thing == Happenings.Killed) {
            bool bow = kills++ % 2 == 0 && now >= nextBow;
            nextGlad = now + GladGapMs;
            if (bow) { nextBow = now + BowGapMs; act = Act.Bow; } else on = Mind.On.Kill;      // in between, the answer of her mood, as ever
            line = "kill";
        }
        else if (events && thing == Happenings.Double) { nextBow = now + BowGapMs; nextGlad = now + GladGapMs; act = Act.Bow; line = "double"; }
        else if (events && thing == Happenings.Healed) { potionDue = 0; act = Act.Potion; line = "healed"; }
        else if (events && thing == Happenings.Item) { itemDue = 0; nextGlad = now + GladGapMs; act = Act.GladBrief; line = "item"; }
        else if (events && thing == Happenings.Recall) { nextQuietRibbons = now + QuietRibbonsGapMs; act = Act.Ribbons; line = "recall"; }
        else if (events && thing == Happenings.AllyKill) { nextAllyClip = now + 40000; nextTeamLine = now + 8000; on = Mind.On.Team; line = "ally_kill"; }
        else if (events && thing == Happenings.Aced) { on = Mind.On.Lost; line = "aced"; }
        else if (events && thing == Happenings.Streak) { on = Mind.On.Streak; line = "streak"; }
        else if (events && thing == Happenings.Ace) { on = Mind.On.Streak; line = "ace"; }
        else if (events && thing == Happenings.BigObjective) { on = Mind.On.Team; line = ObjectiveLine(true); }
        // The result is shown before the game's closing screen hides her.
        else if (events && thing == Happenings.Won) { cheerUntil = now + 8000; on = Mind.On.Won; line = "won"; }
        else if (events && thing == Happenings.Lost) { cheerUntil = now + 8000; on = Mind.On.Lost; line = "lost"; }
        else if (events && thing == Happenings.Ended) { cheerUntil = now + 8000; on = Mind.On.GoodNews; line = "gg"; }
        // Almost empty: she asks for the charger, but only of someone who is there, and without cutting what she was just telling.
        else if (events && evDevice && (trialDir == null ? ambient.BatteryLow : trialLow) && now >= nextBattery && idle < PresentMs && !Telling) { nextBattery = now + BatteryGapMs; line = "battery"; int side = mind.Taking; if (side == Mind.Side.Low || side == Mind.Side.Worn || mind.Gentle) on = Mind.On.BadNews; else act = Act.Scold; }       // sad or tired, or gentle by nature, she asks for it without scolding
        else if (typingBegan && !helping) {                       // ten seconds of typing: she works alongside, for as long as it lasts
            string words = now >= nextTypingLine ? "typing" : null;
            if (words != null) nextTypingLine = now + TypingLineGapMs;
            if (clip != Act.Work) { act = Act.Work; line = words; }
            else if (words != null) { said = words; Say(Lines.Pick(words, random)); }      // she had just sat down to it by herself
        }
        else if (watchBegan && !helping && clip != Act.Watch) { act = Act.Watch; line = watchNew && !filming ? "watch" : null; }      // in her seat beside a full-screen film she says so there
        else if (musicBegan && !helping && now >= nextDance && idle < 120000) {
            nextDance = now + DanceAgainMs; songDue = false;
            act = mind.Answer(Mind.On.Music, now); on = Mind.On.Music; line = "music";
            if (act == Act.Idle) { Answer(act, line); return false; }       // not in the mood to dance: a word about the song
        }
        else if (breaks && !Playing && !Telling && ambient.WorkMinutes(now) >= breakEvery) { ambient.RestTaken(now); act = mind.Taking >= Mind.Side.Low ? Act.CoffeeQuiet : Act.Coffee; line = "break"; }
        else if (events && !Playing && !Telling && DateTime.Now.Hour < 5 && idle < 60000 && now >= nextLate) { nextLate = now + LateGapMs; act = mind.Taking == Mind.Side.Good ? Act.Tilt : Act.Bored; line = "late"; }      // in high spirits she does not droop
        if (act == 0 && on >= 0) act = mind.Answer(on, now);      // how she feels decides the clip, and the same feeling colours the words
        if (act == 0) return false;
        tapDue = 0; taps = 0;
        mind.IdleAction(0, now); taskEnd = now;     // woken or distracted by it: getting bored and sleepy starts over
        if (on >= 0) { Answer(act, line); answering = on != Mind.On.Music; } else Play(act, line);
        return true;
    }

    /// <summary>What follows the clip that just ended.</summary>
    int Next(long now, out string line) {
        line = null;
        if (down) return Act.Idle;              // held or led by the hand: she just stands
        if (follow != 0) { int then = follow; follow = 0; second = true; return then; }       // the second half of an answer
        if (pasteNext) {
            // Written down, now stuck. If a task that began, a word about the charger or anything else cut the writing short, the
            // note is stuck when that is over, as long as the copy is not too long ago. Not from her seat, and not when a new copy has taken its place.
            if (storyAt < 0 || now - storyAt > StoryOpenMs) pasteNext = false;
            else if (clip == Act.Copy || PasteFits) { pasteNext = false; storyAt = -1; line = storyCut ? "moved" : "paste"; return Act.Paste; }
        }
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
        if (clip == Act.Wake && greetAfterWake) {
            greetAfterWake = false; line = BackLine();
            nextAnswers = true;
            return line == "missed" ? mind.Answer(Mind.On.Done, now) : mind.Welcome(now);
        }
        if (Fallen) {                           // struck down with the player: she waits on the ground until they are alive again
            if (PlayerDead) return Act.Hourglass;
            fallen = false; quietNext = false;      // on her feet again: the sword first
            fightRestUntil = now + 2500;            // ... when she has got up: the sword must not cut into that
            line = Playing && rift.TellsDead ? "revived" : null;        // a game that never said they were dead does not say they are back
            return Act.Idle;
        }
        if (Awaiting) {                         // an open question comes before the film, the match and her laptop
            if (now >= nextAwaitLine) { nextAwaitLine = now + 90000; line = "waiting_sit"; }
            return Act.Sit;
        }
        int lead = Lead();
        if (lead == FocusGame) {                // a round of sword practice, a few seconds standing, and again
            if (fallen && PlayerDead) return Act.Hourglass;      // put down again, or done with a word: back to her waiting
            if (clip == Act.Fight || (quietOn && QuietTurn(clip))) { quietOn = false; fightRestUntil = now + (trialDir != null ? 2500 : 3000 + random.Next(2500)); return Act.Idle; }
            return clip == Act.Idle && now < fightRestUntil ? Act.Idle : QuietClip(now);      // after an answer too, the next turn: not the sword every time
        }
        if (lead == FocusFilm) return Act.Watch;        // the user is watching a film: so is she, unless they put the helpers first
        if (lead == FocusHelper) return Act.Work;
        if (Watching) return Act.Watch;         // back to the film after whatever interrupted it
        if (filming) return Act.Idle;           // the film is paused: she waits in her seat
        if (readPhase) return Act.Read;         // back to her book beside the reader
        if (scene != null) return SceneNext(now, out line);
        if (!auto || menu.Visible || Idle() > PresentMs) return Act.Idle;
        if (glancing) return Act.Idle;          // a look between two stories: she stands again before the next one
        if (clip != Act.Idle) return Act.Idle;
        if (now < nextSelf) return Glimpse(now);
        int begun = SceneBegin(now, out line);
        return begun == Act.Idle ? Glimpse(now) : begun;       // nothing fits that has rested: she only looks about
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
    bool storyCut, pasteNext;               // pasteNext: the paste came while she was still writing, or busy with something that cut the writing short; it follows that
    readonly long[] nextClipLine = new long[3], clipTimes = new long[6];
    int clipTimeAt;

    /// <summary>The option "reacts to the computer": the watching starts and stops with it, at once.</summary>
    void SetEvents(bool on) {
        events = on;
        bool trial = Environment.GetEnvironmentVariable("AZUSA_TRIAL") != null;
        // What is turned off is not merely ignored: nothing looks at the keyboard or asks the game any more.
        if (on && evClip) { if (clipWatch == null) clipWatch = new ClipWatch(() => clock.ElapsedMilliseconds, !trial); }
        else if (clipWatch != null) { clipWatch.Dispose(); clipWatch = null; }
        // The two keys of a match are looked at only while a match is followed, and only if the user left that on.
        if (rift != null && (!on || !evGame || (gameKeys != null) != evKeys)) { rift.Dispose(); rift = null; if (gameKeys != null) { gameKeys.Dispose(); gameKeys = null; } }
        if (on && evGame && rift == null && !trial) { if (evKeys) gameKeys = new GameKeys(); rift = new Rift(happenings.Post, gameKeys); }
        if (rift != null) rift.FlashChoice = flashChoice;
    }

    bool ClipLine(int kind, string key, long now) {
        if (now < nextClipLine[kind] || now < nextAnyClipLine || bubble.Active) return false;
        nextClipLine[kind] = now + ClipLineGapMs; nextAnyClipLine = now + AnyClipLineGapMs;
        said = key; Say(Lines.Pick(key, mind.Tone, random));
        return true;
    }

    /// <summary>For a paste that had to wait: she is standing free, where the pen and the note are in place.</summary>
    bool PasteFits { get { return scene == null && !asleep && !hiddenByQuiet && !Awaiting && !Watching && !filming && !readPhase && (Lead() == FocusAuto || Lead() == FocusHelper) && !(rift != null && rift.InGame); } }       // at her laptop she looks up for it and goes back to work

    /// <summary>Answers a copy, a cut, a paste or a screenshot: with a clip (act), with a line, or not at all.</summary>
    void Clipboard(long now, ClipWatch.News n, out int act, out string line) {
        act = 0; line = null;
        bool copied = n.CopyAt >= 0, pasted = n.PasteAt >= 0;
        // Not now: nobody sees her, she is saying something that matters, or she is in the middle of an answer to the user.
        bool not = hiddenByQuiet || asleep || Telling || now < greetingUntil || tapDue != 0 || menu.Visible || (rift != null && rift.InGame)
            || clip == Act.Pat || clip == Act.Paste || Act.IsWalk(clip)
            || (scene == null && (clip == Act.Shy || clip == Act.Mirror || clip == Act.Read || clip == Act.Heart || clip == Act.Coffee));       // those are answers to the user; inside her own story they are only pastime
        // Beside a film she answers with a word at most: neither the pen nor the mirror takes her from her seat.
        // At her laptop she does look up for a copy and its paste, and goes back to work after them.
        bool seated = clip == Act.Watch || clip == Act.Dance || Watching;
        if (n.ShotAt >= 0 && !copied && !not && !seated && now >= burstUntil && now >= nextShot) { nextShot = now + ShotGapMs; act = mind.Taking <= Mind.Side.Calm ? Act.Mirror : Act.Glance; line = "shot"; return; }       // she smiles at her mirror only when she feels like it
        if (!copied && !pasted) return;
        // Six copies in a minute: she stops answering each one for a while. Copies made while she is out of it altogether
        // (hidden, asleep, beside a match) are not counted; those made while she was only busy with an answer are.
        bool away = hiddenByQuiet || asleep || (rift != null && rift.InGame);
        if (copied && !away) {
            clipTimes[clipTimeAt] = now; clipTimeAt = (clipTimeAt + 1) % clipTimes.Length;
            long oldest = clipTimes[clipTimeAt];
            if (now >= burstUntil && oldest > 0 && now - oldest <= BurstMs) {
                burstUntil = now + BurstQuietMs; storyAt = -1;
                if (now >= nextBurstLine) { nextBurstLine = now + BurstLineGapMs; said = "burst"; Say(Lines.Pick("burst", mind.Tone, random)); }
            }
        }
        bool after = pasted && (!copied || n.PasteAt >= n.CopyAt), again = n.Again && !copied;      // the same thing pasted once more
        if (not) {
            if (copied) { storyAt = -1; pasteNext = false; }
            else if (after && clip != Act.Paste && storyAt >= 0 && storyLevel == 2 && now - storyAt <= StoryOpenMs) pasteNext = true;       // busy with an answer: the paste of what she wrote down follows it
            return;
        }
        if (clip == Act.Copy) { if (after) pasteNext = true; return; }      // still writing: the paste waits for the pen
        if (now < burstUntil) return;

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
        if (!open) { ClipLine(2, again ? "paste_line" : "paste_pair", now); return; }                // a paste on its own never gets the clip
        if (level == 2 && !seated) { act = Act.Paste; line = storyCut ? "moved" : "paste"; }
        else if (level >= 1 && !copied) { said = storyCut ? "moved" : "paste_pair"; Say(Lines.Pick(said, mind.Tone, random)); }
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
        int kept = Math.Max(Math.Min(area.Left, walkOrigin), Math.Min(Math.Max(area.Right - Width, walkOrigin), x));
        if (kept != x) walkBlocked = true;          // reached the edge of the screen: stop instead of walking on the spot
        if (kept != Left) Left = kept;
    }
}
