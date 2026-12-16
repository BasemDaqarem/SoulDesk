using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Threading;

/// <summary>
/// Checks that run without showing the pet:
///   AzusaTest.exe test                      all checks (exit code 1 on failure)
///   AzusaTest.exe render clip frame height out.png   one frame on a dark background
///   AzusaTest.exe sheet clip height out.png          twelve frames of a clip side by side
/// </summary>
static class Tests {
    static readonly string dir = AppDomain.CurrentDomain.BaseDirectory;
    static readonly StringBuilder report = new StringBuilder();

    static void Say(string text) { Console.WriteLine(text); report.AppendLine(text); }
    /// <summary>The part of the clipboard watcher that decides, with a clock, a clipboard and keys made up here.</summary>
    static void Copying() {
        const int C = 0x43, X = 0x58, V = 0x56, Ins = 0x2D, Del = 0x2E;
        Check(ClipWatch.Combo(C, ClipWatch.Ctrl) == ClipWatch.Copy && ClipWatch.Combo(C, ClipWatch.Ctrl | ClipWatch.Shift) == ClipWatch.Copy && ClipWatch.Combo(Ins, ClipWatch.Ctrl) == ClipWatch.Copy, "copy keys");
        Check(ClipWatch.Combo(X, ClipWatch.Ctrl) == ClipWatch.Cut && ClipWatch.Combo(Del, ClipWatch.Shift) == ClipWatch.Cut, "cut keys");
        Check(ClipWatch.Combo(V, ClipWatch.Ctrl) == ClipWatch.Paste && ClipWatch.Combo(Ins, ClipWatch.Shift) == ClipWatch.Paste, "paste keys");
        Check(ClipWatch.Combo(V, 0) == 0 && ClipWatch.Combo(C, ClipWatch.Shift) == 0 && ClipWatch.Combo(V, ClipWatch.Ctrl | ClipWatch.Alt) == 0
            && ClipWatch.Combo(V, ClipWatch.Win) == 0 && ClipWatch.Combo(Del, 0) == 0 && ClipWatch.Combo(Del, ClipWatch.Ctrl) == 0 && ClipWatch.Combo(0x41, ClipWatch.Ctrl) == 0, "everything else means nothing");

        uint seq = 5, idle = 0; int kind = ClipWatch.Text; long now = 100000;
        var watch = new ClipWatch(() => now, false, false);
        watch.Pretend(() => seq, () => kind, () => idle);
        Action<int, int> press = (key, with) => { watch.KeyEvent(true, key, with, now); watch.KeyEvent(false, key, with, now); };
        ClipWatch.News n;

        press(C, ClipWatch.Ctrl); now += 80; seq++; watch.Look(now); now += 300;
        n = watch.Take(now);
        Check(n.CopyAt == 100000 && !n.Cut && n.PasteAt < 0 && n.ShotAt < 0, "a copy is dated by its key press");
        Check(watch.Take(now).CopyAt < 0, "and reported once");

        // Ctrl+C and Ctrl+V in one breath, the clipboard changing only after the paste keys: still copy before paste.
        now += 5000; long copyKey = now;
        press(C, ClipWatch.Ctrl); now += 100; press(V, ClipWatch.Ctrl); now += 50; seq++; watch.Look(now);
        n = watch.Take(now);
        Check(n.CopyAt == copyKey && n.PasteAt == copyKey + 100, "a quick copy and paste keep their order");

        now += 5000; press(X, ClipWatch.Ctrl); now += 60; seq++; watch.Look(now);
        n = watch.Take(now);
        Check(n.CopyAt >= 0 && n.Cut, "a cut is told from a copy");

        now += 5000; press(C, ClipWatch.Ctrl); kind = ClipWatch.Empty; seq++; watch.Look(now);
        Check(watch.Take(now).CopyAt < 0, "an emptied clipboard is not a copy");
        kind = ClipWatch.Text;

        now += 5000; press(V, ClipWatch.Ctrl); watch.Take(now); now += 200; seq++; watch.Look(now);
        Check(watch.Take(now).CopyAt < 0, "a change made by the paste itself is not a copy");

        now += 5000; idle = 60000; seq++; watch.Look(now);
        Check(watch.Take(now).CopyAt < 0, "a change with nobody at the computer is not a copy");
        idle = 0; now += 5000; seq++; watch.Look(now);
        Check(watch.Take(now).CopyAt == now, "a copy from a menu, without keys, is one");

        now += 5000; kind = ClipWatch.Picture; seq++; watch.Look(now);
        n = watch.Take(now);
        Check(n.ShotAt == now && n.CopyAt < 0, "a picture with no keys is a screenshot");
        now += 5000; press(C, ClipWatch.Ctrl); seq++; watch.Look(now);
        n = watch.Take(now);
        Check(n.CopyAt == now && n.ShotAt < 0, "a picture copied with the keys is a copy");
        kind = ClipWatch.Text;

        now += 5000; int before = watch.Pastes;
        for (int i = 0; i < 30; i++) watch.KeyEvent(true, V, ClipWatch.Ctrl, now + i * 33);
        watch.KeyEvent(false, V, ClipWatch.Ctrl, now + 1000);
        Check(watch.Pastes == before + 1, "a held key that repeats is one paste");

        now += 5000; press(C, ClipWatch.Ctrl); seq++; watch.Look(now); now += 4000;
        Check(watch.Take(now).CopyAt < 0, "old news is forgotten, not acted out late");

        now += 5000; press(C, ClipWatch.Ctrl); now += 2000; idle = 60000; seq++; watch.Look(now);
        Check(watch.Take(now).CopyAt < 0, "copy keys with no change (a terminal's Ctrl+C) do not claim a later change");

        // Nothing in the program may be able to read what is copied or which keys are typed.
        foreach (string file in Directory.GetFiles(Path.Combine(dir, "src"), "*.cs")) {
            if (Path.GetFileName(file) == "Tests.cs") continue;
            string text = File.ReadAllText(file);
            foreach (string banned in new[] { "OpenClipboard", "GetClipboardData", "Clipboard.Get", "Clipboard.Contains", "GetKeyboardState", "ToUnicode", "MapVirtualKey", "GetKeyNameText" })
                Check(text.IndexOf(banned, StringComparison.Ordinal) < 0, Path.GetFileName(file) + " must not use " + banned);
        }
        Say("copy, cut and paste ok");
    }

    /// <summary>The League of Legends reader, against a match made up here.</summary>
    static void League() {
        var got = new System.Collections.Generic.List<int>();
        var game = new FakeLeague { Running = false };
        var rift = new Rift(got.Add, game.Fetch, () => game.Running, false);
        Check(!rift.Poll() && !rift.InGame && got.Count == 0, "no game, nothing");
        game.Running = true; game.Up = false;
        for (int i = 0; i < 10; i++) rift.Poll();
        Check(!rift.InGame && got.Count == 0, "the loading screen is not a match");
        game.Up = true; game.ListUp = false; game.Add("GameStart", null);
        rift.Poll();
        Check(rift.InGame && got.Count == 1 && got[0] == Happenings.GameStart, "a match that has just begun is cheered on");
        got.Clear();
        // The player list was not served at first: nothing can be told to be "mine" until it is.
        game.Time = 200; game.Add("Ace", "\"Acer\":\"Friend\",\"AcingTeam\":\"ORDER\"");
        rift.Poll();
        Check(got.Count == 0, "without knowing the player's side nothing is claimed");
        game.ListUp = true;
        for (int i = 0; i < 6; i++) rift.Poll();
        game.Kill("Azu", "Foe", null); rift.Poll();
        Check(got.Count == 1 && got[0] == Happenings.Killed, "the player's kill, once the player is known");
        got.Clear();
        game.Kill("Foe", "Azu", null); rift.Poll();
        game.Kill("Friend", "Foe", "Azu"); rift.Poll();
        game.Kill("Friend", "Foe", null); rift.Poll();
        game.Kill("Foe", "Friend", null); rift.Poll();
        Check(got.Count == 4 && got[0] == Happenings.Died && got[1] == Happenings.Assist && got[2] == Happenings.AllyKill && got[3] == Happenings.AllyDied, "the player's death and assist, a teammate's kill and a teammate's death are told apart");
        got.Clear();
        game.Kill("Foe", "Azu", null); rift.Poll(); game.Kill("Foe", "Azu", null); rift.Poll(); game.Kill("Foe", "Azu", null); rift.Poll();
        Check(got.Count == 3 && got[0] == Happenings.Died && got[1] == Happenings.DiedFunny && got[2] == Happenings.Died, "the third death is the one she laughs at");
        got.Clear();
        game.Kill("azu", "Foe", null); game.Add("Multikill", "\"KillerName\":\"Azu\",\"KillStreak\":2"); rift.Poll();
        Check(got.Count == 1 && got[0] == Happenings.Streak, "a kill and its double kill in one second are one thing, the bigger one");
        got.Clear();
        game.Add("DragonKill", "\"DragonType\":\"Fire\",\"Stolen\":\"False\",\"KillerName\":\"Friend\",\"Assisters\":[]"); rift.Poll();
        game.Add("DragonKill", "\"DragonType\":\"Elder\",\"Stolen\":\"False\",\"KillerName\":\"Friend\",\"Assisters\":[]"); rift.Poll();
        game.Add("BaronKill", "\"Stolen\":\"False\",\"KillerName\":\"Foe\",\"Assisters\":[]"); rift.Poll();
        game.Add("HeraldKill", "\"Stolen\":\"True\",\"KillerName\":\"Azu\",\"Assisters\":[]"); rift.Poll();
        game.Add("Ace", "\"Acer\":\"Foe\",\"AcingTeam\":\"CHAOS\""); rift.Poll();
        game.Add("Ace", "\"Acer\":\"Friend\",\"AcingTeam\":\"ORDER\""); rift.Poll();
        game.Add("TurretKilled", "\"TurretKilled\":\"Turret_T2_L_03_A\",\"KillerName\":\"Azu\",\"Assisters\":[]"); rift.Poll();
        Check(got.Count == 7 && got[0] == Happenings.Objective && got[1] == Happenings.BigObjective && got[2] == Happenings.TheirObjective && got[3] == Happenings.BigObjective
            && got[4] == Happenings.Aced && got[5] == Happenings.Ace && got[6] == Happenings.Turret, "objectives, aces and towers are told by side");
        got.Clear();
        game.AddRaw("{\"EventName\":\"ChampionKill\",\"KillerName\":\"Azu\"}"); game.AddRaw("7"); rift.Poll();
        Check(got.Count == 0 && rift.InGame, "a broken entry is skipped, not fatal");
        game.Time = 1500; game.Add("GameEnd", "\"Result\":\"Win\""); rift.Poll();
        Check(got.Count == 1 && got[0] == Happenings.Won && !rift.InGame, "the result ends the match");
        game.Kill("Azu", "Foe", null); rift.Poll(); game.Running = false; rift.Poll();
        Check(got.Count == 1, "after the result nothing more is said");
        got.Clear();

        // Joined when the match was already running; then the game simply goes away.
        game = new FakeLeague { Time = 700 };
        game.Kill("Azu", "Foe", null);
        rift = new Rift(got.Add, game.Fetch, () => game.Running, false);
        rift.Poll();
        Check(rift.InGame && got.Count == 0, "joining a match under way acts out nothing that already happened");
        game.Running = false; rift.Poll();
        Check(got.Count == 1 && got[0] == Happenings.Ended && !rift.InGame, "a real match that ends without a result still gets a word");
        got.Clear();
        game = new FakeLeague { Time = 10 };
        game.Add("GameStart", null);
        rift = new Rift(got.Add, game.Fetch, () => game.Running, false);
        rift.Poll(); game.Running = false; rift.Poll();
        Check(got.Count == 1 && got[0] == Happenings.GameStart, "a match left in its first minutes does not");
        game = new FakeLeague { Time = 900 };
        game.Add("GameEnd", "\"Result\":\"Lose\"");
        rift = new Rift(got.Add, game.Fetch, () => game.Running, false);
        got.Clear(); rift.Poll();
        Check(got.Count == 0 && !rift.InGame, "a match found already over is not a match");
        Say("league ok");
    }

    static void Check(bool pass, string what) { if (!pass) throw new Exception("FAILED: " + what); }
    static Clip Open(int k) { return new Clip(Path.Combine(dir, "assets", k.ToString("00") + ".az"), Path.Combine(dir, "layout.txt")); }

    public static bool Run(string[] args) {
        try {
            switch (args[0]) {
                case "test": Clips(); Blending(); Moods(); Pulls(); Helpers(); Things(); Copying(); League(); SettingsFile(); Decoder(); Say("ALL OK"); break;
                case "hook": {      // AzusaTest.exe hook on|off|check : the Claude Code hook that points at Azusa.exe
                    if (args[1] == "check") {
                        string text = File.ReadAllText(ClaudeHook.SettingsPath), same = ClaudeHook.Apply(text, ClaudeHook.Installed(), Path.Combine(dir, "Azusa.exe"));
                        Say("settings.json reads back unchanged: " + (ClaudeHook.Apply(same, ClaudeHook.Installed(), Path.Combine(dir, "Azusa.exe")) == same) + ", installed: " + ClaudeHook.Installed());
                        break;
                    }
                    string error = ClaudeHook.Set(args[1] == "on", Path.Combine(dir, "Azusa.exe"));
                    Say(error ?? "hook " + args[1] + ", installed: " + ClaudeHook.Installed());
                    break;
                }
                case "clipwatch": {     // AzusaTest.exe clipwatch [seconds] : what the watcher makes of your copying, cutting and pasting, live
                    int seconds = args.Length > 1 ? int.Parse(args[1]) : 60;
                    var time = System.Diagnostics.Stopwatch.StartNew();
                    using (var watch = new ClipWatch(() => time.ElapsedMilliseconds, true)) {
                        watch.Trace = what => Console.WriteLine("+" + (time.ElapsedMilliseconds / 1000.0).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "  " + what);
                        Say("keyboard hook installed: " + watch.Installed + ", clipboard listener: " + watch.ListenerOk);
                        Say("Copy, cut and paste anywhere for " + seconds + " seconds. Only the kind of each event is shown; nothing copied or typed is read.");
                        while (time.ElapsedMilliseconds < seconds * 1000L) { watch.Take(time.ElapsedMilliseconds); System.Threading.Thread.Sleep(200); }
                        Say("copies " + watch.Copies + ", cuts " + watch.Cuts + ", pastes " + watch.Pastes);
                    }
                    break;
                }
                case "lol": Say(Rift.Probe()); break;       // AzusaTest.exe lol : what League of Legends serves right now
                case "screen": {    // AzusaTest.exe screen : is the "a program keeps the screen on" reading alive?
                    Say("kept on now: " + Ambient.ScreenKeptOn());
                    SetThreadExecutionState(0x80000002u);       // this program asks for it itself
                    bool asked = Ambient.ScreenKeptOn();
                    SetThreadExecutionState(0x80000000u);
                    Say("after asking for it: " + asked + ", after letting go: " + Ambient.ScreenKeptOn());
                    break;
                }
                case "loop": Loops(int.Parse(args[1])); break;      // AzusaTest.exe loop clip : where the clip can repeat without a jump
                case "still": Still(int.Parse(args[1]), int.Parse(args[2]), args[3]); break;    // AzusaTest.exe still clip frame out.png : full size on chroma green
                case "render": Render(int.Parse(args[1]), new[] { int.Parse(args[2]) }, int.Parse(args[3]), args[4]); break;
                case "sheet": {
                    using (Clip c = Open(int.Parse(args[1]))) {
                        var frames = new int[12];
                        for (int i = 0; i < 12; i++) frames[i] = i * (c.Count - 1) / 11;
                        Render(c.Id, frames, int.Parse(args[2]), args[3]);
                    }
                    break;
                }
                default: return false;
            }
        } catch (Exception error) {
            Say(error.ToString());
            Environment.ExitCode = 1;
        }
        if (args[0] == "test") File.WriteAllText(Path.Combine(dir, "checked.txt"), report.ToString());
        return true;
    }

    /// <summary>Every clip opens, has a pose for every frame, and decodes to a clean cut-out.</summary>
    static void Clips() {
        // The smallest sizes halve the picture twice; an odd half-size once read past its buffer there.
        using (var small = new Scratch())
            for (int k = 1; k <= Act.Count; k++)
                using (Clip clip = Open(k))
                    foreach (int width in new[] { 133, 150, 188, 190 })
                        for (int f = 0; f < clip.Count; f += Math.Max(1, clip.Count / 12)) {
                            Frame frame = clip.Read(f, width, width * 3 / 2, small);
                            Check(frame.W > 10 && frame.H > 30 && frame.X >= 0 && frame.X + frame.W <= width, "clip " + k + " frame " + f + " at width " + width);
                        }
        int total = 0; double ms = 0; int decoded = 0;
        using (var scratch = new Scratch())
            for (int k = 1; k <= Act.Count; k++)
                using (Clip clip = Open(k)) {
                    total += clip.Count;
                    foreach (int f in new[] { 0, clip.Count / 2, clip.Count - 1 }) {
                        var watch = Stopwatch.StartNew();
                        Frame frame = clip.Read(f, 376, 564, scratch);
                        ms += watch.Elapsed.TotalMilliseconds; decoded++;
                        Check(frame.W > 40 && frame.H > 100, "clip " + k + " frame " + f + " is empty");
                        Check(frame.X >= 1 && frame.Y >= 1 && frame.X + frame.W <= 376, "clip " + k + " frame " + f + " touches the window edge");
                        Check(frame.Top >= frame.Y && frame.Top < 564 && frame.HeadX > 0 && frame.HeadX < 376, "clip " + k + " head position");
                        long solid = 0;
                        for (int i = 3; i < frame.Pixels.Length; i += 4) {
                            byte a = frame.Pixels[i];
                            if (a > 200) solid++;
                            Check(frame.Pixels[i - 1] <= a && frame.Pixels[i - 2] <= a && frame.Pixels[i - 3] <= a, "clip " + k + " not premultiplied");
                        }
                        Check(solid > 8000, "clip " + k + " frame " + f + " has almost no solid pixels");
                    }
                }
        Say(Act.Count + " clips, " + total + " frames indexed, " + decoded + " decoded at 376x564, " + (ms / decoded).ToString("0.0") + " ms per frame");
    }

    static unsafe void Blending() {
        uint[] a = { 0, 0xFF102030, 0x80402010, 0 }, b = { 0, 0xFF302010, 0, 0xFFFFFFFF }, o = new uint[4];
        fixed (uint* pa = a, pb = b, po = o) {
            Azusa.Blend(pa, pb, po, 4, 0);
            Check(o[1] == a[1] && o[2] == a[2] && o[3] == 0, "blend at 0 keeps the first image");
            Azusa.Blend(pa, pb, po, 4, 128);
            Check(o[0] == 0 && o[1] == 0xFF202020 && o[2] == 0x40201008 && (o[3] >> 24) == 0x7F, "blend halfway");
        }
        Say("blend ok");
    }

    /// <summary>The mood model keeps its promises for every personality.</summary>
    static void Moods() {
        var mind = new Mind(new Random(42));
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            mind.Select(k);
            Check(mind.IdleAction(0, 0) == 0, "no boredom while the user is active");
            int sleep = 0, steps = 0;
            for (uint t = 0; t < 400000 && sleep == 0; t += 500) {
                int action = mind.IdleAction(t, t);
                if (action != 0) steps++;
                if (action == Act.Sleep) sleep = (int)t;
            }
            Check(sleep > 20000 && steps == 3, "bored, then sits, then sleeps (personality " + k + ")");
            int previous = 0;
            for (int i = 1; i < 300; i++) {
                int a = mind.Pick(i * 1000, mind.Repertoire);
                Check(a >= 1 && a <= Act.Count && (a != previous || a == Act.Idle), "never the same clip twice in a row");
                mind.Record(a, i * 1000); previous = a;
            }
            foreach (Zone zone in new[] { Zone.Head, Zone.Body, Zone.Legs })
                for (int n = 1; n <= 8; n++) { int a = mind.Tap(n, zone, 900000 + n); Check(a >= 1 && a <= Act.Count && a != Act.Drag, "tap answer"); }
        }
        mind.Select(Mind.Moody);
        Check(mind.TooMuch(3) && !mind.TooMuch(2), "the moody one protests at the third tap");
        int protest = mind.Tap(3, Zone.Body, 1);
        Check(protest == Act.Scold || protest == Act.Error, "too many taps annoy her");
        mind.Select(Mind.Dynamic);
        int joy = mind.Get(Mind.Joy), bond = mind.Get(Mind.Bond);
        Check(mind.TaskEvent(Agents.Finished, 1, 5) == Act.Celebrate && mind.Get(Mind.Joy) > joy, "a finished task is celebrated");
        Check(mind.TaskEvent(Agents.Finished, 5, 6) == Act.Dance, "every fifth finished task is a dance");
        Check(mind.TaskEvent(Agents.Started, 5, 7) == Act.Think, "a started task makes her think");
        for (int i = 0; i < 5; i++) mind.Stroke(i * 30000);
        Check(mind.Get(Mind.Bond) > bond, "stroking strengthens the bond");
        string saved = mind.Serialize();
        var other = new Mind(new Random(1)); other.Select(Mind.Dynamic); other.Restore(saved);
        for (int i = 0; i < Mind.Levels; i++) Check(other.Get(i) == mind.Get(i), "mood survives a restart");
        other.Restore("1 2 x"); other.Restore("500 1 1 1 1");
        Check(other.Get(0) == mind.Get(0), "a damaged mood entry is ignored");
        Say("mood ok");
    }

    /// <summary>A pull along the ground makes her walk; anything steeper lifts her.</summary>
    static void Pulls() {
        Check(Azusa.Level(40, 0) && Azusa.Level(-40, 0) && Azusa.Level(40, 12) && Azusa.Level(-60, -20), "a level pull, either way, is walking");
        Check(!Azusa.Level(0, 40) && !Azusa.Level(0, -40) && !Azusa.Level(30, 30) && !Azusa.Level(-30, 25) && !Azusa.Level(40, -22), "up, down and diagonal pulls lift her");
        foreach (string key in new[] { "morning", "noon", "evening", "night", "late", "back", "start", "done", "done5", "fail", "fail_cross", "waiting", "stroke", "heart", "annoyed", "shaken", "carry",
            "sleep", "wake", "bored", "break", "music", "battery", "plugged", "unplugged", "charged", "typing", "curious", "sit", "held", "game", "watch", "copy", "cut", "paste", "moved", "copy_line", "cut_line", "paste_pair", "paste_line", "burst", "read", "shot", "caught", "died", "died_funny", "ally_kill", "ally_died", "their_objective", "turret", "turret_lost", "aced", "kill", "streak", "ace", "assist", "objective", "objective_big", "gg", "won", "lost", "milestone",
            "offline", "online", "drive", "download", "headphones", "speakers", "birthday", "newyear", "eid", "ramadan", "missed" }) {
            string line = Lines.Pick(key, new Random(1));
            Check(line != null, "a line for \"" + key + "\"");
            foreach (char c in line) Check(c < 0x0590 || c > 0x06FF, "lines are in English: " + key);
        }
        // Typing: ten seconds of steady key beats, pauses under 2.5 s allowed, over once the keys stop.
        var ambient = new Ambient();
        long t = 100000;
        for (; t < 109000; t += 300) ambient.Beat(t);
        Check(!ambient.Typing, "nine seconds of typing is not enough yet");
        for (; t < 111000; t += 300) ambient.Beat(t);
        Check(ambient.Typing, "ten seconds of typing is noticed");
        ambient.Beat(t += 2000);
        Check(ambient.Typing, "a short pause does not end it");
        ambient.Keys(t + 3000);
        Check(!ambient.Typing, "it is over three seconds after the last key");
        ambient.Beat(t += 6000);
        Check(!ambient.Typing, "a new spell starts counting from zero");
        Say("pulls, lines and typing ok");
    }

    /// <summary>Codex and Claude Code session files are followed, without ever reading old history.</summary>
    static void Helpers() {
        string root = Path.Combine(Path.GetTempPath(), "azusa-test-" + Process.GetCurrentProcess().Id);
        string codex = Path.Combine(root, "codex", "sessions"), claude = Path.Combine(root, "claude", "projects", "demo");
        Directory.CreateDirectory(codex); Directory.CreateDirectory(claude);
        Environment.SetEnvironmentVariable("CODEX_HOME", Path.Combine(root, "codex"));
        Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR", Path.Combine(root, "claude"));
        string rollout = Path.Combine(codex, "rollout-test.jsonl"), session = Path.Combine(claude, "session.jsonl");
        File.WriteAllText(session, "{\"parentUuid\":null,\"isSidechain\":false,\"type\":\"user\",\"message\":{}}\n");    // history: must be ignored
        try {
            using (var agents = new Agents()) {
                long now = 1000;
                Func<int> wait = () => { int got = 0; for (int i = 0; i < 60 && got == 0; i++) { Thread.Sleep(50); got = agents.Poll(now += 50); } return got; };
                Check(agents.Poll(now) == 0 && !agents.Busy, "old history starts nothing");
                string[] kinds = { "task_started", "exec_approval_request", "task_complete", "task_started", "turn_aborted", "task_started", "error" };
                int[] expect = { Agents.Started, Agents.Waiting, Agents.Finished, Agents.Started, Agents.Stopped, Agents.Started, Agents.Failed };
                for (int i = 0; i < kinds.Length; i++) {
                    File.AppendAllText(rollout, "{\"timestamp\":\"2026-01-01T00:00:00Z\",\"type\":\"event_msg\",\"payload\":{\"type\":\"" + kinds[i] + "\"}}\n");
                    int got = wait();
                    Check(got == expect[i] && agents.Busy == (got == Agents.Started || got == Agents.Waiting), "codex " + kinds[i] + " -> " + got);
                }
                string head = "{\"parentUuid\":\"x\",\"isSidechain\":false,";
                string filler = new string('z', 90000);     // real entries are long: the marker sits far into the line
                File.AppendAllText(session, head + "\"type\":\"user\",\"message\":{\"role\":\"user\"}}\n");
                Check(wait() == Agents.Started && agents.Busy, "claude prompt starts a task");
                File.AppendAllText(session, head + "\"message\":{\"type\":\"message\",\"text\":\"" + filler + "\",\"stop_reason\":\"tool_use\"},\"type\":\"assistant\"}\n");
                File.AppendAllText(session, "{\"parentUuid\":\"y\",\"isSidechain\":true,\"message\":{\"stop_reason\":\"end_turn\"}}\n");
                File.AppendAllText(session, head + "\"message\":{\"text\":\"she said \\\"stop_reason\\\":\\\"end_turn\\\"\"},\"type\":\"assistant\"}\n");
                Thread.Sleep(300);
                Check(agents.Poll(now += 300) == 0 && agents.Busy, "tool use, side threads and quoted text do not end the task");
                File.AppendAllText(session, head + "\"message\":{\"text\":\"" + filler + "\",\"stop_reason\":\"end_turn\"},\"type\":\"assistant\"}\n");
                Check(wait() == Agents.Finished && !agents.Busy, "claude end of turn finishes the task");
                // A session file that is held open and grows without any change notice is still followed.
                string quietFile = Path.Combine(claude, "held-open.jsonl");
                using (var held = new FileStream(quietFile, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete)) {
                    agents.Poll(now += 25000);
                    byte[] entry = Encoding.UTF8.GetBytes(head + "\"type\":\"user\",\"message\":{}}\n");
                    held.Write(entry, 0, entry.Length); held.Flush();
                    int got = 0; for (int i = 0; i < 40 && got == 0; i++) { Thread.Sleep(50); got = agents.Poll(now += 1100); }
                    Check(got == Agents.Started, "a held-open session file is followed");
                    entry = Encoding.UTF8.GetBytes(head + "\"message\":{\"stop_reason\":\"end_turn\"},\"type\":\"assistant\"}\n");
                    held.Write(entry, 0, entry.Length); held.Flush();
                    got = 0; for (int i = 0; i < 40 && got == 0; i++) { Thread.Sleep(50); got = agents.Poll(now += 1100); }
                    Check(got == Agents.Finished, "its end of turn is seen");
                }
                File.AppendAllText(session, head + "\"type\":\"user\",\"message\":{}}\n");
                Check(wait() == Agents.Started, "claude second task");
                // A tool request that gets no result: the helper is waiting for the user. Said once.
                File.AppendAllText(session, head + "\"message\":{\"content\":[{\"type\":\"tool_use\",\"name\":\"Bash\"}],\"stop_reason\":\"tool_use\"},\"type\":\"assistant\"}\n");
                Thread.Sleep(300);
                Check(agents.Poll(now += 5000) == 0, "no waiting yet after five seconds");
                Check(agents.Poll(now += 30000) == Agents.Waiting && agents.Busy, "an unanswered tool request means waiting");
                Check(agents.Poll(now += 30000) == 0, "waiting is said once");
                File.AppendAllText(session, head + "\"type\":\"user\",\"message\":{\"content\":[{\"type\":\"tool_result\"}]}}\n");
                // Long-running tools that never ask (sub-agents) do not count as waiting.
                File.AppendAllText(session, head + "\"message\":{\"content\":[{\"type\":\"tool_use\",\"name\":\"Agent\"}],\"stop_reason\":\"tool_use\"},\"type\":\"assistant\"}\n");
                Thread.Sleep(300);
                agents.Poll(now += 1000);
                Check(agents.Poll(now += 60000) == 0 && agents.Busy, "a sub-agent running is not waiting");
                // Esc in the middle of the task.
                File.AppendAllText(session, head + "\"type\":\"user\",\"message\":{\"role\":\"user\",\"content\":[{\"type\":\"text\",\"text\":\"[Request interrupted by user]\"}]}}\n");
                Check(wait() == Agents.Stopped && !agents.Busy, "an interrupted task stops at once");
                File.AppendAllText(session, head + "\"type\":\"user\",\"message\":{}}\n");
                Check(wait() == Agents.Started, "claude third task");
                agents.Alive = () => true;
                agents.Poll(now += 6 * 60 * 1000);
                Check(!agents.Busy, "a silent claude session stops counting as busy");
                // A long tool says nothing for many minutes: still busy while Claude Code runs, over when it is gone.
                File.AppendAllText(session, head + "\"type\":\"user\",\"message\":{}}\n");
                Check(wait() == Agents.Started, "claude fourth task");
                File.AppendAllText(session, head + "\"message\":{\"content\":[{\"type\":\"tool_use\",\"name\":\"Agent\"}],\"stop_reason\":\"tool_use\"},\"type\":\"assistant\"}\n");
                Thread.Sleep(300); agents.Poll(now += 1000);
                for (int i = 0; i < 5; i++) agents.Poll(now += 6 * 60 * 1000);
                Check(agents.Busy, "a long-running tool keeps the session busy");
                agents.Alive = () => false;
                agents.Poll(now += 6 * 60 * 1000);
                Check(!agents.Busy, "until Claude Code is no longer running");
            }
        } finally { try { Directory.Delete(root, true); } catch (IOException) { } }
        Say("helpers ok");
    }

    /// <summary>Downloads, hook signals, special days and the edit of Claude Code's settings.</summary>
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint flags);

    static void Things() {
        string root = Path.Combine(Path.GetTempPath(), "azusa-things-" + Process.GetCurrentProcess().Id);
        Directory.CreateDirectory(root);
        try {
            string signal = Path.Combine(root, "signals.txt");
            File.WriteAllText(signal, "waiting\n");         // left over from before she started: ignored
            using (var things = new Happenings(root, signal)) {
                long now = 0;
                Func<int, bool> seen = want => { for (int i = 0; i < 60; i++) { Thread.Sleep(50); if (things.Take(now += 50) == want) return true; } return false; };
                Check(!seen(Happenings.Asked), "an old signal is not a new request");
                File.WriteAllText(Path.Combine(root, "big.zip.crdownload"), "x");
                File.WriteAllText(Path.Combine(root, "notes.txt"), "x");
                File.Move(Path.Combine(root, "notes.txt"), Path.Combine(root, "notes2.txt"));
                Check(!seen(Happenings.Downloaded), "an ordinary rename is not a download");
                File.Move(Path.Combine(root, "big.zip.crdownload"), Path.Combine(root, "big.zip"));
                Check(seen(Happenings.Downloaded), "a finished download is noticed");
                Happenings.Signal(signal, "waiting");
                Check(seen(Happenings.Asked), "the hook's signal arrives");
                Check(!seen(Happenings.Asked), "and only once");
            }
            string id; bool headphones;
            bool sound = Ambient.DefaultOutput(out id, out headphones);

            Check(Occasions.On(new DateTime(2026, 3, 1), "") == "ramadan" && Occasions.On(new DateTime(2026, 3, 20), "") == "eid", "Ramadan and Eid al-Fitr 1447");
            Check(Occasions.On(new DateTime(2026, 5, 27), "") == "eid" && Occasions.On(new DateTime(2026, 7, 15), "") == null, "Eid al-Adha 1447, and an ordinary day");
            Check(Occasions.On(new DateTime(2026, 7, 15), "07-15") == "birthday" && Occasions.On(new DateTime(2027, 1, 1), "") == "newyear", "birthday and New Year");

            // The hook goes into Claude Code's settings and comes out again without disturbing anything else.
            string exe = @"D:\Some folder\Azusa.exe";
            string sample = "{\"model\":\"x\",\"n\":3,\"ratio\":1.5,\"on\":true,\"none\":null,\"text\":\"\u0639\u0631\u0628\u064A \\\"q\\\" \\\\ \\n\",\"list\":[],\"hooks\":{\"Stop\":[{\"hooks\":[{\"type\":\"command\",\"command\":\"echo hi\"}]}]," +
                "\"Notification\":[{\"matcher\":\"idle_prompt\",\"hooks\":[{\"type\":\"command\",\"command\":\"other.exe\",\"args\":[\"signal\"]}]}]}}";
            string plain = ClaudeHook.Apply(sample, false, exe), with = ClaudeHook.Apply(sample, true, exe);
            Check(with != plain && with.Contains("permission_prompt") && with.Contains("D:\\\\Some folder\\\\Azusa.exe") && with.Contains("other.exe") && with.Contains("echo hi"), "the hook is added beside the others");
            Check(ClaudeHook.Apply(with, true, exe) == with, "adding twice adds once");
            Check(ClaudeHook.Apply(with, false, exe) == plain, "removing restores the rest exactly");
            Check(plain.Contains("\u0639\u0631\u0628\u064A \\\"q\\\" \\\\ \\n") && plain.Contains("\"ratio\": 1.5") && plain.Contains("\"none\": null") && plain.Contains("\"list\": []"), "other values survive");
            Check(ClaudeHook.Apply("{}", false, exe).Trim() == "{}" && ClaudeHook.Apply(ClaudeHook.Apply("{}", true, exe), false, exe).Trim() == "{}", "an empty file stays empty");
            Say("events ok (sound output read: " + sound + (sound ? ", headphones: " + headphones : "") + ")");
        } finally { try { Directory.Delete(root, true); } catch (IOException) { } }
    }

    /// <summary>Compares the frames of a clip with each other and lists the pairs that look most alike.</summary>
    static void Loops(int k) {
        const int w = 188, h = 282;
        using (var scratch = new Scratch())
        using (Clip clip = Open(k)) {
            int n = clip.Count;
            var frames = new byte[n][];
            for (int i = 0; i < n; i++) {
                Frame f = clip.Read(i, w, h, scratch);
                frames[i] = new byte[w * h * 4];
                for (int y = 0; y < f.H; y++) Buffer.BlockCopy(f.Pixels, y * f.W * 4, frames[i], ((f.Y + y) * w + f.X) * 4, f.W * 4);
            }
            Func<int, int, double> diff = (a, b) => { long sum = 0; byte[] p = frames[a], q = frames[b]; for (int i = 0; i < p.Length; i++) sum += Math.Abs(p[i] - q[i]); return sum / (double)(w * h); };
            var steps = new double[n - 1];
            for (int i = 0; i + 1 < n; i++) steps[i] = diff(i, i + 1);
            Array.Sort(steps);
            Say("clip " + k + ": " + n + " frames; one frame to the next differs by " + steps[n / 2].ToString("0.00") + " (median), " + steps[n - 2].ToString("0.00") + " (max); last to first: " + diff(n - 1, 0).ToString("0.00"));
            var best = new System.Collections.Generic.List<Tuple<double, int, int>>();
            for (int a = 0; a < n / 2; a++)
                for (int b = Math.Max(a + 96, n / 2); b < n - 1; b++)
                    best.Add(Tuple.Create(diff(a, b) + diff(a + 1, b + 1), a, b));
            // The seam of the part that repeats now, and the calmest frames near each end (good places to turn round).
            int from, to, first, end;
            Act.Range(k, n, out first, out end);
            if (!Act.Loop(k, n, out from, out to)) { from = first; to = end; }
            Say("  repeats " + from + " -> " + to + ": seam " + diff(to - 1, from).ToString("0.00"));
            Func<int, double> motion = i => { double m = 0; int c = 0; for (int j = Math.Max(0, i - 3); j < Math.Min(n - 1, i + 3); j++) { m += diff(j, j + 1); c++; } return m / c; };
            int span = Math.Min(60, (to - from) / 3), calmA = from, calmB = to - 1;
            for (int i = from; i < from + span; i++) if (motion(i) < motion(calmA)) calmA = i;
            for (int i = to - span; i < to; i++) if (motion(i) < motion(calmB)) calmB = i;
            Say("  calmest near the start: " + calmA + " (" + motion(calmA).ToString("0.00") + "), near the end: " + calmB + " (" + motion(calmB).ToString("0.00") + ")");
            best.Sort((x, y) => x.Item1.CompareTo(y.Item1));
            for (int i = 0; i < Math.Min(3, best.Count); i++)
                Say("  loop " + best[i].Item2 + " -> " + best[i].Item3 + " (" + (best[i].Item3 - best[i].Item2) + " frames): " + (best[i].Item1 / 2).ToString("0.00"));
        }
    }

    /// <summary>One frame at full size on flat chroma-key green: a start and end picture for generating new clips.</summary>
    static unsafe void Still(int k, int index, string output) {
        const int w = 768, h = 1152;
        using (var scratch = new Scratch())
        using (Clip clip = Open(k))
        using (var picture = new Bitmap(w, h, PixelFormat.Format32bppArgb)) {
            Frame f = clip.Read(index, w, h, scratch);
            BitmapData data = picture.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            for (int y = 0; y < h; y++) {
                byte* row = (byte*)data.Scan0 + y * data.Stride;
                for (int x = 0; x < w; x++) {
                    int b = 0x40, g = 0xB1, r = 0x00;       // #00B140
                    if (x >= f.X && x < f.X + f.W && y >= f.Y && y < f.Y + f.H) {
                        int p = ((y - f.Y) * f.W + x - f.X) * 4, keep = 255 - f.Pixels[p + 3];      // premultiplied figure over green
                        b = f.Pixels[p] + (b * keep + 127) / 255; g = f.Pixels[p + 1] + (g * keep + 127) / 255; r = f.Pixels[p + 2] + (r * keep + 127) / 255;
                    }
                    row[x * 4] = (byte)b; row[x * 4 + 1] = (byte)g; row[x * 4 + 2] = (byte)r; row[x * 4 + 3] = 255;
                }
            }
            picture.UnlockBits(data);
            picture.Save(output, ImageFormat.Png);
        }
        Say("saved " + output);
    }

    static void SettingsFile() {
        string path = Path.Combine(Path.GetTempPath(), "azusa-settings-" + Process.GetCurrentProcess().Id + ".txt");
        try {
            var s = new Settings(path);
            Check(s.Int("height", 564, 200, 1152) == 564 && s.Flag("auto", true), "defaults");
            s.Set("height", 720); s.Set("auto", false); s.Set("mood", "1 2 3 4 5"); s.Save(); s.Save();
            var again = new Settings(path);
            Check(again.Int("height", 564, 200, 1152) == 720 && !again.Flag("auto", true) && again.Text("mood", "") == "1 2 3 4 5", "round trip");
            File.WriteAllText(path, "height=99999\nnonsense\nauto=maybe\n");
            var bad = new Settings(path);
            Check(bad.Int("height", 564, 200, 1152) == 564 && bad.Flag("auto", true), "out-of-range values fall back");
        } finally { File.Delete(path); }
        Say("settings ok");
    }

    /// <summary>The background decoder keeps up with 24 fps and its cache stays inside the budget.</summary>
    static void Decoder() {
        var clips = new Clip[Act.Count + 1];
        for (int k = 1; k <= Act.Count; k++) clips[k] = Open(k);
        int arrived = 0;
        using (var player = new Player(clips, 24L << 20, Stopwatch.StartNew(), () => Interlocked.Increment(ref arrived))) {
            player.Resize(376, 564);
            var canvas = new byte[376 * 564 * 4];
            int top = 0, headX = 0, shown = 0, painted = -1, worstGap = 0, lastShown = 0;
            var watch = Stopwatch.StartNew();
            int[] want = new int[7];
            for (int f = 0; f < 96; f++) {              // four seconds of the standing clip in real time
                int step = player.Step(watch.ElapsedMilliseconds);
                for (int i = 0; i < 7; i++) want[i] = Player.Key(Act.Idle, f + step - 1 + i * step);
                player.Want(want, 7);
                long due = (f + 1) * 1000L / Clip.Fps;
                while (watch.ElapsedMilliseconds < due) Thread.Sleep(1);
                int key = player.PaintLatest(Act.Idle, f, 10, painted, canvas, ref top, ref headX);
                if (key >= 0 && key != painted) { painted = key; shown++; worstGap = Math.Max(worstGap, f - lastShown); lastShown = f; }
            }
            // On a throttled CPU fewer frames are shown, but playback must keep moving without long stalls.
            double possible = Math.Min(96, 4000 / Math.Max(1, player.DecodeMs));
            Check(shown >= possible * .6, "playback stalls: only " + shown + " frames shown, " + player.DecodeMs.ToString("0") + " ms per frame");
            Check(worstGap <= 8, "playback froze for " + worstGap + " frames");
            Check(player.CachedBytes <= (24L << 20) + (2L << 20), "cache over budget");
            Check(!player.Paint(Player.Key(Act.Idle, 200), canvas, out top, out headX), "an undecoded frame is not shown");
            player.Resize(200, 300);
            Check(player.CachedFrames == 0, "resize empties the cache");
            Say("decoder ok: " + shown + "/96 frames shown in real time (" + player.DecodeMs.ToString("0") + " ms per frame, step " + player.Step(watch.ElapsedMilliseconds) + ")");
        }
        foreach (Clip c in clips) if (c != null) c.Dispose();
    }

    static unsafe void Render(int k, int[] frames, int height, string output) {
        int w = height * 2 / 3;
        using (Clip clip = Open(k)) using (var scratch = new Scratch())
        using (var sheet = new Bitmap(w * frames.Length, height, PixelFormat.Format32bppPArgb))
        using (var g = Graphics.FromImage(sheet)) {
            g.Clear(Color.FromArgb(24, 24, 28));
            for (int i = 0; i < frames.Length; i++) {
                Frame f = clip.Read(frames[i], w, height, scratch);
                fixed (byte* p = f.Pixels) using (var image = new Bitmap(f.W, f.H, f.W * 4, PixelFormat.Format32bppPArgb, (IntPtr)p)) g.DrawImage(image, i * w + f.X, f.Y, f.W, f.H);     // explicit size: the two bitmaps can differ in DPI
                using (var pen = new Pen(Color.Lime)) g.DrawLine(pen, i * w + f.HeadX - 12, f.Top, i * w + f.HeadX + 12, f.Top);
                g.DrawString(frames[i].ToString(), SystemFonts.DefaultFont, Brushes.Yellow, i * w + 4, 4);
            }
            sheet.Save(output, ImageFormat.Png);
        }
    }
}

/// <summary>A League of Legends match that exists only here: the pages the game would serve, written by the tests and the trial.</summary>
sealed class FakeLeague {
    public bool Running = true, Up = true, ListUp = true;
    public double Time;         // game time of the events added next, in seconds
    readonly System.Collections.Generic.List<string> events = new System.Collections.Generic.List<string>();
    int id;

    /// <param name="fields">More JSON members of the event, or null.</param>
    public void Add(string name, string fields) {
        events.Add("{\"EventID\":" + id++ + ",\"EventName\":\"" + name + "\",\"EventTime\":" + Time.ToString(System.Globalization.CultureInfo.InvariantCulture) + (fields == null ? "" : "," + fields) + "}");
    }
    public void Kill(string killer, string victim, string helper) {
        Add("ChampionKill", "\"KillerName\":\"" + killer + "\",\"VictimName\":\"" + victim + "\",\"Assisters\":[" + (helper == null ? "" : "\"" + helper + "\"") + "]");
    }
    public void AddRaw(string json) { events.Add(json); }

    public string Fetch(string what) {
        if (!Up) throw new System.Net.WebException("refused");
        switch (what) {
            case "eventdata": return "{\"Events\":[" + string.Join(",", events.ToArray()) + "]}";
            case "activeplayername": return "\"Azu#EUW\"";
            case "playerlist":
                if (!ListUp) throw new System.Net.WebException("not yet");
                return "[{\"riotId\":\"Azu#EUW\",\"riotIdGameName\":\"Azu\",\"riotIdTagLine\":\"EUW\",\"summonerName\":\"Azu\",\"team\":\"ORDER\"},"
                    + "{\"riotId\":\"Friend#EUW\",\"riotIdGameName\":\"Friend\",\"riotIdTagLine\":\"EUW\",\"summonerName\":\"Friend\",\"team\":\"ORDER\"},"
                    + "{\"riotId\":\"Foe#EUW\",\"riotIdGameName\":\"Foe\",\"riotIdTagLine\":\"EUW\",\"summonerName\":\"Foe\",\"team\":\"CHAOS\"}]";
        }
        throw new System.Net.WebException("no such page");
    }
}
