using System;
using System.Drawing;
using System.Windows.Forms;

/// <summary>
/// Mouse input. Because the window is transparent per pixel, Windows only delivers the mouse where
/// she is actually drawn, so every event here is on the figure itself.
/// </summary>
sealed partial class Azusa {
    const int TapMs = 350;                  // taps closer than this belong together
    const int HoldMs = 700;                 // a still press this long is a "hold"
    const int StillMs = 1200;               // ... and held this long she says so at once, without waiting for the button (a hand that only pauses before it drags is quicker)
    const int GoneMs = 200;                 // the button up this long with no word of it: the press is over
    /// <summary>Pixels before a press becomes a drag (and its direction is read): more on a large figure and a fine screen, where a hand resting on the button drifts further.</summary>
    int DragStart { get { return Math.Max(10, Height / 32); } }
    const double ThrowSpeed = .45, StopSpeed = .05, FrictionMs = 620, Bounce = .6;   // pixels per ms; an ordinary throw from the middle of a wide screen reaches its edge
    // Swung into the side or the top of the screen at this speed (the same measure) she slips out of the hand and flies back at once.
    const double SlamSpeed = 2.0, TopSpeed = 6;
    const int ImpactMs = 70;                // a hit is seen: for so long she stays where she hit before she flies back
    // Let go of in the middle of a walk at this speed (pixels per ms at her usual size) she was flung, not led.
    const double FlingSpeed = 1.0;
    const int WallMs = 250;                 // swung into the edge of the screen and let go within this long: she still bounces off it
    // Rough handling, measured from the hand itself: quick reversals in any direction add up (and fade in about a
    // second), and so does distance covered at great speed. Speeds are in pixels per millisecond at her usual height.
    const double RoughFadeMs = 1200, HardThrow = 2.2, BumpSpeed = .8, SoftSpeed = .25, RushSpeed = 2.4, ShakeSpeed = .5, RushFadeMs = 2000;
    static readonly double[] roughSteps = { 4, 8, 13 };      // reversals at which she protests, then protests again
    const double LevelSlope = .75;          // a drag flatter than about 37 degrees is "along the ground": no hand goes perfectly straight, least of all a quick one
    const int TurnPixels = 14;              // travel against the walking direction before she turns round
    const int RestMs = 450;                 // with the pointer still this long, she stops mid-walk and stands
    // A pull that begins a little too steep and then goes level was meant as a walk: for so long after she is picked up
    // a level pull still sets her down. After that she is in the hand, and moving her sideways carries her: she floats on.
    const int SettleMs = 700;

    /// <summary>How she is being moved: led along the ground (she walks) or lifted (she floats).</summary>
    enum Carry { None, Walk, Float }

    bool down, dragging, gliding, heldSaid;
    Carry carry;
    Point pressAt, anchor;
    long pressTime, lastTap = -5000, tapDue, goneSince;
    int taps;
    Zone tapZone;

    // Being led: the walking clip is advanced by distance, so her feet never slide.
    double walkPhase;                       // frames walked, counted from the first frame of the stride
    int walkLastX, walkTurn;                // last pointer x, and travel against the current direction
    long walkMovedAt;

    // The last pointer positions of a drag, to measure the throw and to tell a level pull from a lift.
    // (Room for a third of a second of a mouse that reports a thousand times a second.)
    readonly long[] trailTime = new long[512];
    readonly Point[] trail = new Point[512];
    int trailCount;
    double velocityX, velocityY, glideX, glideY;
    long glideAt, wallAt = -WallMs - 1;     // when the hand last swung her into the edge of the screen,
    double wallX, wallY;                    // ... how fast,
    Point wallPlace;                        // ... and where she was then
    double rough, rushed;                   // reversals lately, and body lengths covered at great speed in this drag
    int roughLevel, turnX, turnY, runX, runY, bumps;
    long roughAt, roughHitAt, nextDizzy;
    bool hardThrow, rushSaid, dazed;        // dazed: she was shaken just before she flew

    // Stroking: the pointer going back and forth over her head with no button pressed.
    int strokeX, strokeDirection, strokeTurns, strokeRun, strokeTotal;
    long strokeAt, strokeReady;

    void HookInput() {
        // During a trial the input is scripted; the real mouse is ignored so it cannot disturb the run.
        MouseDown += (s, e) => { if (trialDir == null && e.Button == MouseButtons.Left) Press(e.Location, Cursor.Position); };
        MouseMove += (s, e) => { if (trialDir != null) return; if (down) Drag(Cursor.Position); else if (!Native.ButtonDown()) Hover(e.Location); };      // after she slipped out of the hand the button may still be down: that is no stroking
        MouseUp += (s, e) => { if (trialDir != null) return; if (e.Button == MouseButtons.Left) { Release(); SaveSoon(); } else if (e.Button == MouseButtons.Right) ShowMenu(); };
        MouseWheel += (s, e) => { if (!down && trialDir == null) { SetHeight((int)Math.Round(Height * Math.Pow(1.08, e.Delta / 120.0))); SaveSoon(); } };
        MouseEnter += delegate {
            long now = clock.ElapsedMilliseconds;
            if (trialDir == null && auto && !paused && !down && tapDue == 0 && clip == Act.Idle && now > nextLook && !Working && !Playing) {
                nextLook = now + 45000;
                if (random.Next(3) == 0 && mind.Taking <= Mind.Side.Calm) Play(Act.Curious, "curious");      // it smiles
            }
        };
    }

    /// <summary>Which part of her a window point is on, from where the shown frame has her head.</summary>
    Zone ZoneAt(Point p) {
        if (p.Y < top + Height * .16) return Zone.Head;
        return p.Y > top + (Height - top) * .62 ? Zone.Legs : Zone.Body;
    }

    /// <summary>True for a movement that goes along the ground rather than up, down or diagonally.</summary>
    internal static bool Level(int dx, int dy) { return Math.Abs(dy) <= Math.Abs(dx) * LevelSlope; }

    void Press(Point at, Point screen) {
        down = Capture = true; dragging = heldSaid = false; gliding = false; carry = Carry.None; goneSince = 0;
        pressAt = screen; anchor = Location; pressTime = clock.ElapsedMilliseconds;
        tapZone = ZoneAt(at);
        pressLeft = Left; slipped = false;
        trailCount = 0; ledSaid = false; carrySaid = false; wallAt = -WallMs - 1; settleUntil = 0;
        rough = rushed = 0; roughLevel = turnX = turnY = runX = runY = 0; rushSaid = false; wiggled = false;
    }

    double Sized { get { return Math.Max(.35, Height / 564.0); } }

    /// <summary>
    /// The hand moved from "from" to "to" in "ms": is she being shaken or whirled about? Each time it gets worse she
    /// feels it and says so at once, still in the hand, instead of only when she is let go.
    /// </summary>
    void Handled(Point from, Point to, long ms, long now) {
        int dx = to.X - from.X, dy = to.Y - from.Y;
        double speed = Math.Sqrt(dx * dx + dy * dy) / Math.Max(1, ms) / Sized;
        rough *= Math.Exp(-(now - roughAt) / RoughFadeMs); rushed *= Math.Exp(-(now - roughAt) / RushFadeMs); roughAt = now;
        int need = (int)(Height * .06);
        bool brisk = speed >= ShakeSpeed;          // a slow circle or an unhurried walk to and fro is not a shake
        if (dx != 0 && Math.Sign(dx) != turnX) { if (runX > need && brisk) rough++; turnX = Math.Sign(dx); runX = 0; }
        if (dy != 0 && Math.Sign(dy) != turnY) { if (runY > need && brisk) rough++; turnY = Math.Sign(dy); runY = 0; }
        runX += Math.Abs(dx); runY += Math.Abs(dy);
        // A little wiggle in the hand is a game: she giggles. Only when it goes on does it become a shaking.
        if (!wiggled && roughLevel == 0 && rough >= 1.8 && rough < roughSteps[0]) {      // two turns of the hand (the count fades a little between them)
            wiggled = true;
            mind.Feel(Mind.Ev.Tossed);
            if (Answers(.8, now)) Tell(carry == Carry.Walk ? "zigzag" : "wiggle");
        }
        if (roughLevel < roughSteps.Length && rough >= roughSteps[roughLevel]) {
            roughLevel++; roughHitAt = now;
            mind.Feel(Mind.Ev.Shaken);
            if (now >= nextDizzy) { nextDizzy = now + 2500; Tell("dizzy"); }
        }
        if (speed >= RushSpeed) rushed += Math.Sqrt(dx * dx + dy * dy) / (double)Height;
        if (!rushSaid && rushed >= 4 && roughLevel == 0) {         // swept across the screen and back: a thrill or too much, by how she feels
            rushSaid = true;
            mind.Feel(mind.Thrilled ? Mind.Ev.Tossed : Mind.Ev.Rushed);
            if (now >= nextDizzy) { nextDizzy = now + 2500; Tell("rushed"); }
        }
    }

    /// <summary>The pointer moved with the button down. "p" is in screen pixels.</summary>
    void Drag(Point p) {
        if (!down) return;
        long now = clock.ElapsedMilliseconds;
        int dx = p.X - pressAt.X, dy = p.Y - pressAt.Y;
        if (paused) {           // she is only put somewhere else: no walk, no flight, and nothing she would feel
            if (!dragging && dx * dx + dy * dy <= DragStart * DragStart) return;
            dragging = true;
            int before = Left;
            Location = Keep(new Rectangle(anchor.X + dx, anchor.Y + dy, Width, Height)).Location;
            walkOrigin += Left - before;        // paused on a walk of her own, she goes on from where she was put
            return;
        }
        if (!dragging) {
            int slack = DragStart;
            if (dx * dx + dy * dy <= slack * slack) return;
            dragging = true; tapDue = 0; taps = 0;
            if (Level(dx, dy)) Lead(p, now); else Lift(p, now, true);
        }
        if (trailCount > 0) { int before = (trailCount - 1) % trail.Length; Handled(trail[before], p, now - trailTime[before], now); }
        trail[trailCount % trail.Length] = p; trailTime[trailCount % trail.Length] = now; trailCount++;

        if (carry == Carry.Walk) {
            // However fast the hand goes sideways, she keeps to the ground; let go of at speed she is thrown all the same (Throw).
            // No hand keeps a straight line across the screen, and a wrist draws an arc: every pixel it goes along
            // sideways forgives one pixel of what it has drifted up or down, so a long walk never adds up to a lift.
            // Only a pull that is steeper than it is long lifts her. (Counted over the whole way, not move by move:
            // the mouse reports a slow slanted pull as single pixels, now across, now down.)
            if (trailCount > 1) {
                int along = Math.Abs(p.X - trail[(trailCount - 2) % trail.Length].X);
                int forgiven = Math.Sign(dy) * Math.Min(Math.Abs(dy), along);
                pressAt.Y += forgiven; dy -= forgiven;
            }
            // Pulled clearly off the ground line: she is lifted and floats instead.
            if (Math.Abs(dy) > Math.Max(36, Height / 9)) { Lift(p, now, false); return; }
            int leftBefore = Left;
            Location = Keep(new Rectangle(anchor.X + dx, anchor.Y, Width, Height)).Location;
            if (SameScreen(p)) { if (SwungInto(p, now, anchor.X + dx - Left, 0)) return; anchor.X = Left - dx; }        // at the edge of the screen: the pull counts from here, so turning back moves her at once
            Step(p.X, Left - leftBefore, now);
            return;
        }
        Location = Keep(new Rectangle(anchor.X + dx, anchor.Y + dy, Width, Height)).Location;
        if (SameScreen(p)) {
            if (SwungInto(p, now, anchor.X + dx - Left, anchor.Y + dy - Top)) return;
            if (Left != anchor.X + dx) anchor.X = Left - dx;
            if (Top != anchor.Y + dy) anchor.Y = Top - dy;
        }
        if (roughLevel == 0 && now <= settleUntil && RecentlyLevel(now)) { Lead(p, now); return; }       // picked up by a pull that at once goes level: put her down to walk (not while she is being shaken)
    }

    /// <summary>Is the pointer on the screen she is on? Where two screens meet there is no wall: there the pull goes on counting until she is across.</summary>
    bool SameScreen(Point p) { return Screen.FromPoint(p).Bounds == Screen.FromPoint(new Point(Left + Width / 2, Top + Height / 2)).Bounds; }

    /// <summary>Starts leading her along the ground from where she is now.</summary>
    void Lead(Point p, long now) {
        carry = Carry.Walk;
        pressAt = p; anchor = Location;             // measured from here on, so nothing jumps
        walkLastX = p.X; walkTurn = 0; walkMovedAt = now; walkPhase = 0;
        int recent = trailCount > 1 ? p.X - trail[(trailCount - 2) % trail.Length].X : 0;
        int toward = recent != 0 ? recent : p.X - (Left + Width / 2);
        bool word = !ledSaid && now >= nextWalkLine && Answers(.4, now);     // once a press at most
        ledSaid = true;
        if (word) nextWalkLine = now + 30000;
        Play(toward >= 0 ? Act.WalkRight : Act.WalkLeft, word ? "walk" : null);
    }

    /// <summary>Starts carrying her through the air.</summary>
    void Lift(Point p, long now, bool fresh) {
        carry = Carry.Float; airAt = now;
        settleUntil = fresh ? now + SettleMs : 0;       // lifted out of a walk she was lifted on purpose: she stays in the air until she is let go
        pressAt = p; anchor = Location;
        if (fresh) trailCount = 0;          // out of a walk the way the hand came still counts: it may be the beginning of a throw upwards
        bool word = !carrySaid && Answers(.5, now);       // once a press at most, whether she was picked up at once or out of a walk
        carrySaid = carrySaid || fresh || word;
        Play(Act.Drag, word ? fresh ? "carry" : "liftoff" : null);
    }
    bool carrySaid, wiggled;
    int pressLeft;                          // where she stood when the button went down
    bool slipped;                           // she flies because she hit the edge in the hand, not because she was thrown
    long airAt;                             // when she was last lifted off the ground
    long settleUntil;                       // until then a level pull still sets her down to walk

    /// <summary>
    /// Advances her stride by the distance the pointer moved, turns her round when it clearly goes
    /// the other way, and lets her stand when it rests.
    /// </summary>
    void Step(int x, int travelled, long now) {
        int moved = x - walkLastX;
        walkLastX = x;
        if (moved == 0) return;
        if (!Act.IsWalk(clip)) {                    // she was resting: set off again in the direction of the pull
            if (travelled == 0) return;             // ... unless the edge of the screen is in the way
            walkTurn = 0; walkPhase = 0; walkMovedAt = now;
            Play(moved > 0 ? Act.WalkRight : Act.WalkLeft, null);
            return;
        }
        int facing = clip == Act.WalkLeft ? -1 : 1;
        if (Math.Sign(moved) != facing) {
            walkTurn += Math.Abs(moved);
            if (walkTurn > TurnPixels) { walkTurn = 0; walkPhase = 0; walkMovedAt = now; Play(facing > 0 ? Act.WalkLeft : Act.WalkRight, null); }
            return;
        }
        walkTurn = 0;
        if (travelled == 0) return;                 // against the edge of the screen she does not walk on the spot: she stops
        double most = Math.Max(1, now - walkMovedAt) * Clip.Fps * 5 / 1000.0;      // pulled along very fast her legs do not turn into a blur
        walkMovedAt = now;
        walkPhase += Math.Min(most, Math.Abs(travelled) * 68.0 / Height);      // one frame of the clip covers Height / 68 pixels
    }

    /// <summary>The frame of the walking clip for the distance she has been led.</summary>
    int LedFrame() {
        int first, end;
        Act.Range(clip, clips[clip].Count, out first, out end);
        return first + (int)walkPhase % Math.Min(Act.StrideFrames, end - first);       // whole strides, so the repeat has no hitch
    }

    /// <summary>While she is led, a resting pointer lets her stand still instead of freezing mid-stride.</summary>
    void RestWhileLed(long now) {
        if (down && carry == Carry.Walk && Act.IsWalk(clip) && now - walkMovedAt > RestMs) Play(Act.Idle, null);
    }

    /// <summary>The last moments of a carry went clearly sideways, at walking height.</summary>
    bool RecentlyLevel(long now) {
        if (trailCount < 4) return false;
        int last = (trailCount - 1) % trail.Length, oldest = last, along = 0, across = 0, least = trail[last].X, most = least;
        for (int i = 1; i < Math.Min(trailCount, trail.Length); i++) {
            int k = (trailCount - 1 - i) % trail.Length;
            if (now - trailTime[k] > 260 || trailTime[k] < airAt) break;        // how she walked before she was lifted says nothing
            along += Math.Abs(trail[oldest].X - trail[k].X); across += Math.Abs(trail[oldest].Y - trail[k].Y);
            least = Math.Min(least, trail[k].X); most = Math.Max(most, trail[k].X);
            oldest = k;
        }
        int dx = trail[last].X - trail[oldest].X, dy = trail[last].Y - trail[oldest].Y, enough = Math.Max(60, Height / 8);
        // From there to here, or, for a hand that sweeps to and fro, by the whole way it went (a shaking on the spot is no walk).
        return now - trailTime[oldest] > 140 && ((Math.Abs(dx) > enough && Level(dx, dy)) || (most - least > enough * 2 && Level(along, across)));       // the same tolerance as at the start of a pull
    }

    /// <summary>
    /// A press whose end never reached her (the screen was locked, a system prompt took the mouse) must not leave her
    /// stuck to the pointer. Asked of the button itself at every step, not of what the window was told: if it has
    /// been up for a moment, she is let go. In the air that is an ordinary putting down; a press that never moved
    /// simply ends, with none of the answers a tap or a long press gets.
    /// </summary>
    void WatchPress(long now) {
        if (down && !dragging && !heldSaid && !paused && clip != Act.Sleep && now - pressTime > StillMs && (trialDir != null || Native.ButtonDown())) { heldSaid = true; Held(); }
        if (!down || trialDir != null) return;
        if (Native.ButtonDown()) { goneSince = 0; return; }
        if (goneSince == 0) { goneSince = now; return; }
        if (now - goneSince < GoneMs) return;
        if (dragging) Release(); else { down = Capture = false; carry = Carry.None; }
    }

    /// <summary>The button came up. What that was is decided here, and only here: the end of a carry, a long still press, or a tap.</summary>
    void Release() {
        if (!down) return;
        down = Capture = false;
        long now = clock.ElapsedMilliseconds;
        Carry was = carry;
        carry = Carry.None;
        if (paused) dragging = false;                   // the hand is gone, and that is all
        else if (dragging) { dragging = false; PutDown(was, now); }
        else if (clip == Act.Sleep) { greetAfterWake = false; mind.IdleAction(0, now); mind.Feel(Mind.Ev.Woken); Play(Act.Wake, "wake"); }
        else if (heldSaid) { }                          // she has said it already
        else if (now - pressTime > HoldMs) Held();
        else Tapped(now);
    }

    /// <summary>In this press she was shaken or swept about: no merry word about the trip afterwards.</summary>
    bool Swung { get { return roughLevel > 0 || rushSaid; } }

    /// <summary>
    /// She is on her feet again and goes back to what she was at. With a word that is not merry (she is cross, low or worn out)
    /// she stands a while without a smile first.
    /// </summary>
    void Settled(string line) {
        int rest = Rest();
        if (rest == Act.Idle && line != null && speech && mind.Taking >= Mind.Side.Low) { rest = Upright(); glimpse = true; Hold(6000); }
        Play(rest, line);
    }

    /// <summary>She was moved and is let go: dizzy from a shaking, set down where she was led or carried, or thrown.</summary>
    void PutDown(Carry was, long now) {
        bool led = was == Carry.Walk, thrown = Throw(now, led);
        dazed = roughLevel > 0 && now - roughHitAt < 2500;
        // Shaken and then set down, she is dizzy at once (she already felt it while it happened: here she only shows it). Shaken and then flung, she flies first.
        if (dazed && !(thrown && Math.Sqrt(velocityX * velocityX + velocityY * velocityY) >= FlingSpeed * Math.Max(1, Sized))) { gliding = false; Play(mind.Dizzy(), "shaken"); return; }
        if (led && !thrown) { Settled(Math.Abs(Left - pressLeft) > Width && !Swung && !bubble.Active && Answers(.3, now) ? "arrived" : null); return; }         // she stops where she was led to, and goes back to what she was at
        if (led) Play(Act.Drag, null);                              // flung out of the walk: off her feet
        if (!thrown) { Settled(Answers(.35, now) ? "put_down" : null); return; }
        // Thrown: a toss is fun, a hard throw is not. She glides on in the same clip and says so.
        hardThrow = Math.Sqrt(velocityX * velocityX + velocityY * velocityY) / Math.Max(1, Sized) >= HardThrow; bumps = 0;      // small, she is not thrown "harder" by the same hand
        if (hardThrow) { mind.Feel(Mind.Ev.Hurled); Tell("thrown_hard"); }
        else { mind.Feel(Mind.Ev.Tossed); if (Answers(.6, now)) Tell("thrown"); }
    }

    /// <summary>
    /// A long press that has not moved her. She does not like being held on to: she draws her arms in and asks to be let
    /// go, and it weighs on her mood. Always this one clip, whatever her mood: the upset ones belong to being shaken.
    /// </summary>
    void Held() { tapDue = 0; taps = 0; Play(Act.Shy, "held"); }

    /// <summary>A short press: counted, and answered when no further tap follows.</summary>
    void Tapped(long now) {
        taps = now - lastTap < TapMs ? taps + 1 : 1;
        lastTap = now; tapDue = now + TapMs;
        if (pacer != null) pacer.Now();
    }

    /// <summary>The taps are over: she answers according to how many there were and where.</summary>
    void ResolveTaps(long now) {
        tapDue = 0;
        bool tooMuch = mind.TooMuch(taps);
        int count = taps, answer = mind.Tap(taps, tapZone, now);
        taps = 0;
        string key = TapLine(count, answer, tooMuch);
        if (key == "curious" && mind.Shyly) key = "tap_shy";
        // A protest, a heart and a cross answer always come with their word; the other taps mostly do.
        bool always = key == "annoyed" || key == "heart" || key == "heart_dance" || key == "tap_scold" || key == "tap_pout" || key == "tap_huff";
        Answer(answer, key != null && (always || Answers(count == 1 ? .7 : .85, now)) ? key : null);
        answering = answer != Act.Idle;         // a copy made right after a touch does not cut her answer short
    }

    void Hover(Point at) {
        if (paused) { strokeTurns = 0; strokeTotal = 0; return; }
        long now = clock.ElapsedMilliseconds;
        if (ZoneAt(at) != Zone.Head || clip == Act.Drag || clip == Act.Sleep || clip == Act.Pat || now < strokeReady) { strokeTurns = 0; strokeTotal = 0; strokeX = at.X; strokeAt = now; return; }
        if (now - strokeAt > 600) { strokeTurns = 0; strokeTotal = 0; strokeRun = 0; strokeDirection = 0; }
        int step = at.X - strokeX;
        strokeX = at.X; strokeAt = now;
        if (step == 0) return;
        int direction = Math.Sign(step);
        if (direction != strokeDirection) {
            if (strokeRun > Width * .05) strokeTurns++;
            strokeDirection = direction; strokeRun = 0;
        }
        strokeRun += Math.Abs(step); strokeTotal += Math.Abs(step);
        if (strokeTurns >= 3 && strokeTotal > Width * .45) {
            strokeTurns = 0; strokeTotal = 0; strokeReady = now + 3500;
            tapDue = 0; taps = 0;
            int answer = mind.Stroke(now);
            Answer(answer, answer == Act.Contented ? "tap_content" : "stroke");
            answering = true;
        }
    }

    // ------------------------------------------------------------------ being thrown

    /// <summary>
    /// The speed of the hand (pixels per ms) over its last tenth of a second. False if it was at rest already. When the
    /// computer is busy the moves come far apart: then the one before the last counts, although it is older.
    /// </summary>
    internal static bool Swing(long[] times, Point[] points, int count, long now, out double x, out double y) {
        x = y = 0;
        if (count < 2) return false;
        int last = (count - 1) % times.Length, oldest = last;
        for (int i = 1; i < Math.Min(count, times.Length); i++) {
            int k = (count - 1 - i) % times.Length;
            if (now - times[k] > (times[last] - times[oldest] < 30 ? 300 : 110)) break;      // two moves a moment apart say little
            oldest = k;
        }
        long dt = times[last] - times[oldest];
        if (dt < 12 || now - times[last] > 80) return false;        // one pixel in a millisecond (a quick mouse, a click that slipped a little) is no speed yet
        x = (points[last].X - points[oldest].X) / (double)dt;
        y = (points[last].Y - points[oldest].Y) / (double)dt;
        return true;
    }

    /// <summary>
    /// The hand pulls her "overX", "overY" pixels past the edge of the screen. Hard against a side or the top she slips out of
    /// the hand and flies back at once (true). Slower, or against the floor, only this: if the pointer itself runs into the edge at
    /// speed, that is kept for a moment: it can go no further, so such a throw is let go of when nothing moves any more.
    /// (A hand that stops by itself short of the edge has set her down: brisk or not, that is no throw.)
    /// Held by her outer side, the pointer is stopped by the screen before she touches the edge: that counts as pushing too.
    /// </summary>
    bool SwungInto(Point p, long now, int overX, int overY) {
        double x, y;
        Rectangle whole = Screen.FromPoint(p).Bounds;
        bool stopped = p.X >= whole.Right - 1 || p.X <= whole.Left || p.Y <= whole.Top;
        if (overX == 0) overX = p.X >= whole.Right - 1 ? 1 : p.X <= whole.Left ? -1 : 0;
        if (overX != 0 && Beyond(overX > 0 ? whole.Right : whole.Left - 1, p.Y)) overX = 0;
        if (overY != 0 && Beyond(p.X, overY > 0 ? whole.Bottom : whole.Top - 1)) overY = 0;
        if ((overX == 0 && overY == 0) || !Swing(trailTime, trail, trailCount, now, out x, out y)) return false;
        double hard = Math.Max(overX != 0 ? x * Math.Sign(overX) : 0, overY < 0 ? -y : 0);
        // The last move of a pointer that the screen stopped was cut short: there the one before it counts too.
        if (hard >= SlamSpeed * Math.Max(1, Sized) && (StillFast(trailCount, overX, overY, SlamSpeed) || (stopped && StillFast(trailCount - 1, overX, overY, SlamSpeed)))) { Slam(x, y, now); return true; }
        if (p.X > whole.Left && p.X < whole.Right - 1) overX = 0;
        if (p.Y > whole.Top && p.Y < whole.Bottom - 1) overY = 0;
        if (overX == 0 && overY == 0) return false;
        double into = Math.Max(overX != 0 ? x * Math.Sign(overX) : 0, overY != 0 ? y * Math.Sign(overY) : 0);
        if (into < FlingSpeed * Math.Max(1, Sized) || !(StillFast(trailCount, overX, overY, FlingSpeed) || StillFast(trailCount - 1, overX, overY, FlingSpeed))) return false;
        wallAt = now; wallPlace = Location; wallX = x; wallY = y;
        return false;
    }

    /// <summary>Another screen lies there: no wall, she can be taken across.</summary>
    static bool Beyond(int x, int y) {
        foreach (Screen screen in Screen.AllScreens) if (screen.Bounds.Contains(x, y)) return true;
        return false;
    }

    /// <summary>The hand goes at the edge that hard at this very moment, too: one that was quick and is braking is about to set her down there.</summary>
    bool StillFast(int count, int overX, int overY, double least) {
        if (count < 2) return false;
        int last = (count - 1) % trail.Length, oldest = last;
        for (int i = 1; i < Math.Min(count, trail.Length - 1); i++) {
            int k = (count - 1 - i) % trail.Length;
            if (trailTime[last] > trailTime[oldest] && trailTime[last] - trailTime[k] > 24) break;
            oldest = k;
        }
        double dt = trailTime[last] - trailTime[oldest];
        if (dt <= 0) return false;
        double x = (trail[last].X - trail[oldest].X) / dt, y = (trail[last].Y - trail[oldest].Y) / dt;
        return Math.Max(overX != 0 ? x * Math.Sign(overX) : 0, overY != 0 ? y * Math.Sign(overY) : 0) >= least * Math.Max(1, Sized);
    }

    /// <summary>She hits the edge of the screen in the hand, slips out of it, and flies back. The button is still down; its release then means nothing.</summary>
    void Slam(double x, double y, long now) {
        dazed = roughLevel > 0 && now - roughHitAt < 2500;
        down = Capture = dragging = false; carry = Carry.None; hardThrow = false; bumps = 0;
        if (clip != Act.Drag) Play(Act.Drag, null);
        slipped = true;
        Fly(x, y, now);
        SaveSoon();
    }

    void Fly(double x, double y, long now) {
        double fast = Math.Sqrt(x * x + y * y), most = TopSpeed * Math.Max(1, Sized);
        if (fast > most) { x *= most / fast; y *= most / fast; }
        velocityX = x; velocityY = y;
        gliding = true; glideX = Left; glideY = Top; glideAt = now;
    }

    /// <summary>Lets her slide on when she is released while moving fast. False if she was simply put down, or led to where she is.</summary>
    bool Throw(long now, bool led) {
        double x, y;
        bool swung = Swing(trailTime, trail, trailCount, now, out x, out y) && Math.Sqrt(x * x + y * y) >= (led ? FlingSpeed * Math.Max(1, Sized) : ThrowSpeed);
        if (!swung) {
            if (now - wallAt > WallMs || Location != wallPlace) return false;
            x = wallX; y = wallY;
        }
        Fly(x, y, now);
        return true;
    }

    /// <summary>How fast she goes into a side or the top of the screen; the floor, on which she stands, is left out.</summary>
    double Aside(Rectangle area) { return Math.Max(glideX < area.Left || glideX > area.Right - Width ? Math.Abs(velocityX) : 0, glideY < area.Top ? Math.Abs(velocityY) : 0); }

    /// <summary>Moves her along after a throw, slowing down and bouncing softly off the screen edges.</summary>
    bool Glide(long now) {
        if (!gliding) return false;
        if (now < glideAt) return true;             // pressed against the edge she has just hit
        double dt = Math.Min(50, now - glideAt);
        glideAt = now;
        glideX += velocityX * dt; glideY += velocityY * dt;
        double slow = Math.Exp(-dt / FrictionMs);
        velocityX *= slow; velocityY *= slow;
        Rectangle area = Screen.FromPoint(new Point((int)glideX + Width / 2, (int)glideY + Height / 2)).WorkingArea;
        area = Reach(area, Width, Height);          // it is she who hits the edge, not the empty part of her window
        // How fast she goes into the wall, not along it: a toss along the floor she stands on is no bump.
        double into = Math.Max(glideX < area.Left || glideX > area.Right - Width ? Math.Abs(velocityX) : 0, glideY < area.Top || glideY > area.Bottom - Height ? Math.Abs(velocityY) : 0);
        if (into / Math.Max(1, Sized) >= BumpSpeed && bumps++ == 0) { mind.Feel(Mind.Ev.Bumped); Tell(slipped ? "slipped" : "bumped"); }      // she hit the edge of the screen, and it hurt
        else if (bumps == 0 && !dazed && !hardThrow && !bubble.Active && Aside(area) / Math.Max(1, Sized) >= SoftSpeed && Answers(.7, now)) Tell("boing");      // only a soft bounce: that is fun
        if (glideX < area.Left) { glideX = area.Left; velocityX = -velocityX * Bounce; }
        if (glideX > area.Right - Width) { glideX = area.Right - Width; velocityX = -velocityX * Bounce; }
        if (glideY < area.Top) { glideY = area.Top; velocityY = -velocityY * Bounce; }
        if (glideY > area.Bottom - Height) { glideY = area.Bottom - Height; velocityY = -velocityY * Bounce; }
        Location = new Point((int)Math.Round(glideX), (int)Math.Round(glideY));
        if (into / Math.Max(1, Sized) >= BumpSpeed) glideAt = now + ImpactMs;
        if (Math.Sqrt(velocityX * velocityX + velocityY * velocityY) < StopSpeed) {
            gliding = false;
            if (clip == Act.Drag) { if (hardThrow || bumps > 0 || dazed) Play(mind.Dizzy(), null); else Settled(!Swung && !bubble.Active && Answers(.3, now) ? "landed" : null); }       // anything that started meanwhile plays on
            hardThrow = dazed = slipped = false; bumps = 0;
        }
        return gliding;
    }
}
