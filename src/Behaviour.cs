using System;
using System.Drawing;
using System.Windows.Forms;

/// <summary>What she decides to do: reactions to the helpers, to the computer and to being left alone.</summary>
sealed partial class Azusa {
    const int PollMs = 450;
    const uint PresentMs = 22000;           // input within this time means the user is at the computer
    const long DanceGapMs = 4 * 60000, BatteryGapMs = 20 * 60000, AwayGreetMs = 5 * 60000;
    const int BreakMinutes = 50;
    const long TypingLineGapMs = 3 * 60000, LateGapMs = 45 * 60000, DanceAgainMs = 60000;

    // Options (menu and settings.txt).
    bool auto, link, speech, music, breaks, quiet, saver, events;
    int days;                               // calendar days she has been started on

    bool asleep, greetAfterWake, walkBlocked;
    int walkOrigin, finished;
    long nextPoll, nextMood, taskEnd, nextDance, nextBattery, nextLook, sleptAt;
    uint lastIdle;
    long nextTypingLine, nextLate = 10 * 60000, greetingUntil;
    bool wasTyping, wasMusic;
    int milestone;                          // a round number of days together, celebrated after the greeting
    int sessionEvent;                       // set by Windows when the session is locked (1) or unlocked (2)

    void OnSessionSwitch(object sender, Microsoft.Win32.SessionSwitchEventArgs e) {
        if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionLock) System.Threading.Interlocked.Exchange(ref sessionEvent, 1);
        else if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionUnlock) System.Threading.Interlocked.Exchange(ref sessionEvent, 2);
    }

    /// <summary>Runs the slow decisions: taps that are now complete, mood drift, the senses.</summary>
    void Think(long now) {
        if (tapDue > 0 && !down && now >= tapDue) ResolveTaps(now);
        if (now >= nextMood) {
            nextMood = now + 2000;
            mind.Tick(clip, Native.IdleMs());
            RefreshPanel();
        }
        ambient.Keys(now);
        if (now >= nextPoll) { nextPoll = now + PollMs; Sense(now); }
    }

    void Sense(long now) {
        uint idle = Native.IdleMs();
        ambient.Sample(now, idle, music);
        player.MinStep = saver && ambient.OnBattery ? 2 : 1;       // on battery the CPU is throttled: prepare half as many new frames

        // Stay out of the way of full-screen apps, games and presentations.
        bool busyScreen = quiet && Native.ScreenIsBusy();
        if (busyScreen != hiddenByQuiet) {
            hiddenByQuiet = busyScreen;
            if (busyScreen) bubble.Dismiss();
            Native.ShowWindow(Handle, busyScreen ? Native.SW_HIDE : Native.SW_SHOWNOACTIVATE);
        }

        int evt = agents.Poll(now);
        int power = ambient.TakePowerEvent();
        int session = System.Threading.Interlocked.Exchange(ref sessionEvent, 0);
        int thing = happenings.Take(now);
        if (thing == Happenings.Asked) { thing = 0; if (evt == 0) evt = Agents.Waiting; }      // Claude Code said so itself, through its hook
        if (link && evt != 0 && !down && !dragging) {
            taskEnd = now; lastIdle = idle;
            if (evt == Agents.Waiting) { Play(Act.Greet, "waiting"); return; }      // she waves: the helper needs an answer
            if (evt == Agents.Stopped) { Play(Act.Idle, null); return; }
            if (evt == Agents.Finished) finished++;
            int answer = mind.TaskEvent(evt, finished, now);
            // A task that was already running when she appeared does not cut her hello short.
            if (evt == Agents.Started && now < greetingUntil) return;
            Play(answer, evt == Agents.Started ? "start" : evt == Agents.Failed ? "fail" : finished % 5 == 0 ? "done5" : "done");
            return;
        }
        uint was = lastIdle;
        lastIdle = idle;
        if (events && session == 1) bubble.Dismiss();
        if (React(now, idle, power, session, thing)) return;
        if (!auto || down || dragging || gliding || tapDue != 0 || menu.Visible || (link && agents.Busy)) return;

        uint away = (uint)Math.Min((long)idle, now - taskEnd);
        if (asleep) {
            if (away < 1500) {      // the user is back
                mind.IdleAction(0, now);
                greetAfterWake = now - sleptAt > AwayGreetMs;
                Play(Act.Wake, "wake");
            }
            return;
        }
        int bored = mind.IdleAction(away, now);
        if (bored != 0) {
            if (bored == Act.Sleep) sleptAt = now;
            Play(bored, bored == Act.Sleep ? "sleep" : bored == Act.Bored ? "bored" : null);
            return;
        }
        if (clip == Act.Idle && was > AwayGreetMs && idle < 1500) Play(Act.Greet, "back");
    }

    /// <summary>
    /// Reactions to what happens on the computer. Each one starts the moment its event happens and
    /// replaces whatever she was doing, so what she shows always matches the latest event.
    /// </summary>
    bool React(long now, uint idle, int power, int session, int thing) {
        bool typing = events && ambient.Typing, sound = music && ambient.Music;
        bool typingBegan = typing && !wasTyping, musicBegan = sound && !wasMusic;
        wasTyping = typing; wasMusic = sound;
        if (down || dragging || gliding) return false;          // not while she is in the user's hand
        bool helping = link && agents.Busy;
        int act = 0; string line = null;
        if (events && session == 2) {                            // the computer was unlocked
            mind.IdleAction(0, now); taskEnd = now; greetAfterWake = false;
            act = Act.Greet; line = "back";
        }
        else if (events && power == Ambient.Charged) { act = Act.Celebrate; line = "charged"; }
        else if (events && power == Ambient.Plugged) { act = Act.Heart; line = "plugged"; }
        else if (events && power == Ambient.Unplugged) { act = Act.Think; line = "unplugged"; }
        else if (events && thing == Happenings.Offline) { act = Act.Error; line = "offline"; }
        else if (events && thing == Happenings.Online) { act = Act.Celebrate; line = "online"; }
        else if (events && thing == Happenings.Drive) { act = Act.Curious; line = "drive"; }
        else if (events && thing == Happenings.Downloaded) { act = Act.Heart; line = "download"; }
        else if (events && thing == Happenings.Headphones) { act = Act.Curious; line = "headphones"; }
        else if (events && thing == Happenings.Speakers) { act = Act.Curious; line = "speakers"; }
        else if (ambient.BatteryLow && now >= nextBattery) { nextBattery = now + BatteryGapMs; act = Act.Error; line = "battery"; }
        else if (typingBegan && !helping && clip != Act.Work) {   // ten seconds of typing: she works alongside, for as long as it lasts
            act = Act.Work;
            if (now >= nextTypingLine) { nextTypingLine = now + TypingLineGapMs; line = "typing"; }
        }
        else if (musicBegan && !helping && now >= nextDance && idle < 120000) { nextDance = now + DanceAgainMs; act = Act.Dance; line = "music"; }
        else if (breaks && ambient.WorkMinutes(now) >= BreakMinutes) { ambient.RestTaken(now); act = Act.Coffee; line = "break"; }
        else if (events && DateTime.Now.Hour < 5 && idle < 60000 && now >= nextLate) { nextLate = now + LateGapMs; act = Act.Bored; line = "late"; }
        if (act == 0) return false;
        tapDue = 0; taps = 0;
        Play(act, line);
        return true;
    }

    /// <summary>What follows the clip that just ended.</summary>
    int Next(long now, out string line) {
        line = null;
        if (down) return Act.Idle;              // held or led by the hand: she just stands
        if (clip == Act.Greet && occasion != null) {        // a special day: said once, right after the hello
            line = occasion;
            int special = occasion == "ramadan" ? Act.Heart : Act.Celebrate;
            occasion = null;
            return special;
        }
        if (link && agents.Busy) return Act.Work;
        if (clip == Act.Greet && milestone > 0) {
            Say(string.Format(Lines.Pick("milestone", random), milestone));
            milestone = 0;
            return Act.Heart;
        }
        if (clip == Act.Wake && greetAfterWake) { greetAfterWake = false; line = "back"; return Act.Greet; }
        if (!auto || clip != Act.Idle || menu.Visible || Native.IdleMs() > PresentMs) return Act.Idle;
        int next = mind.Pick(now, mind.Repertoire);
        if (Act.IsWalk(next)) next = WalkWhere();
        return next;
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

        var kinds = new ToolStripMenuItem("الشخصية");
        for (int i = 0; i < Mind.Personalities.Length; i++) {
            int k = i;
            kinds.DropDownItems.Add(Mind.Personalities[k], null, delegate { mind.Select(k); Play(mind.Repertoire[0], null); });
        }
        kinds.DropDownOpening += delegate { for (int j = 0; j < kinds.DropDownItems.Count; j++) ((ToolStripMenuItem)kinds.DropDownItems[j]).Checked = j == mind.Personality; };
        menu.Items.Add(kinds);

        var sizes = new ToolStripMenuItem("الحجم");
        string[] names = { "صغير", "وسط", "عادي", "كبير", "كبير جداً", "الحجم الأصلي" };
        int[] heights = { 300, 420, DefaultHeight, 720, 900, MaxHeight };
        for (int i = 0; i < names.Length; i++) { int h = heights[i]; sizes.DropDownItems.Add(names[i], null, delegate { SetHeight(h); }); }
        sizes.DropDownItems.Add(new ToolStripSeparator());
        sizes.DropDownItems.Add(new ToolStripMenuItem("أو حرّك عجلة الفأرة فوقها") { Enabled = false });
        menu.Items.Add(sizes);

        menu.Items.Add(new ToolStripSeparator());
        Option("تتصرّف من نفسها", () => auto, v => auto = v);
        Option("تتكلّم", () => speech, v => { speech = v; if (!v) bubble.Dismiss(); });
        Option("تتابع Codex و Claude Code", () => link, v => link = v);
        Option("ترقص مع الموسيقى", () => music, v => music = v);
        Option("تذكّر بالاستراحة كل " + BreakMinutes + " دقيقة", () => breaks, v => breaks = v);
        Option("تختفي مع ملء الشاشة", () => quiet, v => quiet = v);
        Option("حركة أخف على البطارية", () => saver, v => saver = v);
        Option("تتفاعل مع أحداث الجهاز", () => events, v => events = v);
        Option("إشعار فوري من Claude Code عند طلب الموافقة", () => hook, SetHook);
        Option("تشتغل مع ويندوز", Autostart, SetAutostart);
        menu.Items.Add("عيد ميلادي…", null, delegate { AskBirthday(); });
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

    void RefreshPanel() { if (panel != null && !panel.IsDisposed) panel.Invalidate(); }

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
