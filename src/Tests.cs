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

    static bool listing;        // "moods": every failed check is listed, instead of stopping at the first
    static void Check(bool pass, string what) { if (pass) return; if (listing) Say("FAILED: " + what); else throw new Exception("FAILED: " + what); }
    /// <summary>Writes the program's icon: her smiling face in six sizes, each stored as a PNG.</summary>
    static void MakeIcon(string path) {
        int[] sizes = { 256, 64, 48, 32, 24, 16 };
        var images = new System.Collections.Generic.List<byte[]>();
        using (Clip greet = Open(Act.Greet)) using (var scratch = new Scratch()) using (System.Drawing.Bitmap face = SettingsWindow.Portrait(greet, 512, scratch))
            foreach (int size in sizes)
                using (var icon = new System.Drawing.Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                using (var g = System.Drawing.Graphics.FromImage(icon))
                using (var disc = new System.Drawing.Drawing2D.GraphicsPath())
                using (var back = new System.Drawing.Drawing2D.LinearGradientBrush(new System.Drawing.Rectangle(0, 0, size, size), System.Drawing.Color.FromArgb(255, 226, 234), System.Drawing.Color.FromArgb(244, 168, 190), 90f))
                using (var stream = new MemoryStream()) {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                    disc.AddEllipse(0, 0, size - 1, size - 1);
                    g.FillPath(back, disc);
                    g.SetClip(disc);
                    g.DrawImage(face, new System.Drawing.Rectangle(0, 0, size, size));
                    icon.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
                    images.Add(stream.ToArray());
                }
        using (var file = new BinaryWriter(File.Create(path))) {
            file.Write((short)0); file.Write((short)1); file.Write((short)sizes.Length);
            int at = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++) {
                file.Write((byte)(sizes[i] == 256 ? 0 : sizes[i])); file.Write((byte)(sizes[i] == 256 ? 0 : sizes[i]));
                file.Write((byte)0); file.Write((byte)0); file.Write((short)1); file.Write((short)32);
                file.Write(images[i].Length); file.Write(at);
                at += images[i].Length;
            }
            foreach (byte[] image in images) file.Write(image);
        }
    }

    static Clip Open(int k) { return new Clip(Path.Combine(dir, "assets", k.ToString("00") + ".az"), Path.Combine(dir, "layout.txt")); }

    public static bool Run(string[] args) {
        try {
            switch (args[0]) {
                case "test": Clips(); Blending(); Moods(); Stories(); Words(); Pulls(); Helpers(); Things(); Copying(); League(); SettingsFile(); Decoder(); Say("ALL OK"); break;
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
                case "moods": listing = true; Moods(); Stories(); Words(); break;
                case "front": {     // AzusaTest.exe front [seconds] : what she would make of the program in front, once a second (for checking a real full-screen video)
                    var ears = new Ambient();
                    for (int i = 0, n = (args.Length > 1 ? int.Parse(args[1]) : 30) * 2; i < n; i++) {
                        ears.Sample(i * 500L, 0, true);
                        if (i % 2 == 1) {
                            string process, title; bool self;
                            Native.Foreground(out process, out title, out self);
                            int state = Native.ScreenState();
                            IntPtr playerWindow; string player, playing;
                            bool full = Native.FullScreenPlayer(out playerWindow, out player, out playing);
                            Say(string.Format("screen={0} front={1} kind={2} sound={3} kept-on={4} video={5} full-screen player={6}", state, process, Native.KindNames[Native.Kind(process, title)], ears.Music, ears.KeptOn, ears.Video, full ? player : "none"));
                        }
                        System.Threading.Thread.Sleep(500);
                    }
                    break;
                }       // AzusaTest.exe moods : the mood checks alone, listing every failure
                case "mood": MoodDay(args.Length > 1 ? args[1] : "0", args.Length > 2 ? args[2] : "productive"); break;      // AzusaTest.exe mood [0-6|all] [scenario] : her levels over a scripted day
                case "lol": Say(Rift.Probe()); break;       // AzusaTest.exe lol : what League of Legends serves right now
                case "screen": {    // AzusaTest.exe screen : is the "a program keeps the screen on" reading alive?
                    Say("kept on now: " + Ambient.ScreenKeptOn());
                    SetThreadExecutionState(0x80000002u);       // this program asks for it itself
                    bool asked = Ambient.ScreenKeptOn();
                    SetThreadExecutionState(0x80000000u);
                    Say("after asking for it: " + asked + ", after letting go: " + Ambient.ScreenKeptOn());
                    break;
                }
                case "pack": PackAll(args.Length > 1 ? int.Parse(args[1]) : 741); break;      // AzusaTest.exe pack [height] : every frame of every clip comes back from its packed form pixel for pixel
                case "loop": Loops(int.Parse(args[1])); break;      // AzusaTest.exe loop clip : where the clip can repeat without a jump
                case "still": Still(int.Parse(args[1]), int.Parse(args[2]), args[3]); break;    // AzusaTest.exe still clip frame out.png : full size on chroma green
                case "render": Render(int.Parse(args[1]), new[] { int.Parse(args[2]) }, int.Parse(args[3]), args[4]); break;
                case "icon": MakeIcon(args[1]); break;      // AzusaTest.exe icon azusa.ico : the program's icon, her face on a soft disc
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

    /// <summary>Draws a frame plainly and from its packed form and compares every byte. Returns the packed size.</summary>
    static int PackedSame(Frame f, string what) {
        Packed packed = Packed.From(f, null);
        byte[] plain = new byte[f.CanvasW * f.CanvasH * 4], drawn = new byte[plain.Length];
        for (int y = 0; y < f.H; y++) Buffer.BlockCopy(f.Pixels, y * f.W * 4, plain, ((f.Y + y) * f.CanvasW + f.X) * 4, f.W * 4);
        packed.Draw(drawn);
        int differ = -1;
        for (int i = 0; i < plain.Length && differ < 0; i++) if (plain[i] != drawn[i]) differ = i;
        Check(differ < 0, "the packed frame is not the frame: " + what + " (byte " + differ + ")");
        Check(packed.Top == f.Top && packed.HeadX == f.HeadX, "the packed frame keeps the head position: " + what);
        return packed.Length;
    }

    /// <summary>AzusaTest.exe pack: all frames of all clips at one size, compared pixel for pixel, with what it saves.</summary>
    static void PackAll(int height) {
        long plain = 0, packed = 0; int frames = 0;
        using (var scratch = new Scratch())
            for (int k = 1; k <= Act.Count; k++)
                using (Clip clip = Open(k)) {
                    long own = packed;
                    for (int f = 0; f < clip.Count; f++) {
                        Frame frame = clip.Read(f, height * 2 / 3, height, scratch);
                        plain += frame.Bytes; packed += PackedSame(frame, "clip " + k + " frame " + f); frames++;
                    }
                    Say("clip " + k + ": " + clip.Count + " frames, all the same, " + ((packed - own) >> 20) + " MB packed");
                }
        Say(frames + " frames at height " + height + ": " + (plain >> 20) + " MB plain, " + (packed >> 20) + " MB packed (" + (packed * 100 / Math.Max(1, plain)) + "%), every pixel the same");
    }

    /// <summary>Every clip opens, has a pose for every frame, and decodes to a clean cut-out.</summary>
    static void Clips() {
        // Packing loses nothing, whatever the picture: empty rows, single pixels, colour left under zero alpha, runs to the very edge.
        var dice = new Random(7);
        uint[] kinds = { 0, 0, 0x00102030, 0x80402010, 0xFF112233, 0xFFFFFFFF, 0x01010101 };
        for (int round = 0; round < 40; round++) {
            var made = new Frame { W = 1 + dice.Next(70), H = 1 + dice.Next(9), X = dice.Next(5), Y = dice.Next(4), Top = 3, HeadX = 9 };
            made.CanvasW = made.X + made.W + dice.Next(3); made.CanvasH = made.Y + made.H + dice.Next(3);
            made.Pixels = new byte[made.W * made.H * 4 + 16];
            int run = 0; uint kind = 0;
            for (int i = 0; i < made.W * made.H; i++) {
                if (run-- <= 0) { run = dice.Next(round % 2 == 0 ? 2 : 12); kind = kinds[dice.Next(kinds.Length)]; }
                uint v = kind == 0x01010101 ? (uint)dice.Next() << 1 : kind;
                made.Pixels[i * 4] = (byte)v; made.Pixels[i * 4 + 1] = (byte)(v >> 8); made.Pixels[i * 4 + 2] = (byte)(v >> 16); made.Pixels[i * 4 + 3] = (byte)(v >> 24);
            }
            PackedSame(made, "made-up picture " + round);
        }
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
                        for (int i = 3; i < frame.Bytes; i += 4) {
                            byte a = frame.Pixels[i];
                            if (a > 200) solid++;
                            Check(frame.Pixels[i - 1] <= a && frame.Pixels[i - 2] <= a && frame.Pixels[i - 3] <= a, "clip " + k + " not premultiplied");
                        }
                        Check(solid > 8000, "clip " + k + " frame " + f + " has almost no solid pixels");
                        Check(PackedSame(frame, "clip " + k + " frame " + f) < frame.Bytes * 3 / 4, "clip " + k + " frame " + f + " packs to less than three quarters");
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

    static Mind NewMind(int kind, DateTime[] time) {
        var mind = new Mind(new Random(42));
        mind.Clock = () => time[0];
        mind.Select(kind); mind.Settle();
        return mind;
    }

    static int FirstScold(int kind, DateTime[] time) {
        Mind mind = NewMind(kind, time);
        for (int n = 1; n <= 8; n++) {
            if (mind.TaskEvent(Agents.Failed, 0, 0) == Act.Scold) return n;
            mind.Advance(120, Mind.Doing.Working);
        }
        return 0;
    }

    static bool Same(Mind a, Mind b) {
        for (int i = 0; i < Mind.Levels; i++) if (Math.Abs(a.Get(i) - b.Get(i)) > 1) return false;
        return true;
    }

    /// <summary>What she says: every line is short, in English, said by one moment only, and not said twice running.</summary>
    static void Words() {
        string[] banned = { "love you", "in love", "kiss", "sexy", "hot", "body", "date", "darling", "babe", "touch", "naughty", "cuddle", "bed with" };
        string[] often = { "tap_pat", "tap_shy", "tap_joke", "tap_greet", "tap_laugh", "tap_butterfly", "tap_dance", "curious", "heart", "annoyed", "held", "carry", "walk", "thrown", "put_down",
            "start", "done", "kill", "died", "watch", "watch_mid", "fight_quiet", "typing", "music" };
        var where = new System.Collections.Generic.Dictionary<string, string>();
        int keys = 0, lines = 0;
        foreach (string key in Lines.Keys) {
            string[] set = Lines.All(key);
            keys++; lines += set.Length;
            bool plain = key.IndexOf('.') < 0;
            Check(set.Length >= (Array.IndexOf(often, key) >= 0 ? 6 : plain ? 2 : 1), "enough lines for " + key + " (" + set.Length + ")");
            foreach (string line in set) {
                string shown = string.Format(line, 12);
                Check(shown.Length > 0 && shown.Length <= 45, "a line fits its bubble: " + key + " \"" + line + "\" (" + shown.Length + ")");
                foreach (char c in line) Check((c >= ' ' && c < 127) || c == '\u2661' || c == '\u266A', "plain characters only: " + key + " \"" + line + "\"");
                string lower = " " + line.ToLowerInvariant() + " ";
                foreach (string word in banned)
                    foreach (string edge in new[] { " ", ".", "!", "?", ",", "~" }) Check(lower.IndexOf(" " + word + edge, StringComparison.Ordinal) < 0, "nothing that could be read the wrong way: " + key + " \"" + line + "\"");
                string other;
                if (where.TryGetValue(line, out other)) Check(other.Split('.')[0] == key.Split('.')[0] && other != key, "a sentence belongs to one moment: \"" + line + "\" (" + other + ", " + key + ")");
                else where[line] = key;
            }
        }
        // Not twice running, and with eight lines not within five.
        var dice = new Random(7);
        foreach (string key in Lines.Keys) {
            string[] set = Lines.All(key);
            if (set.Length < 2 || key.IndexOf('.') >= 0) continue;
            Lines.Forget();
            var said = new System.Collections.Generic.List<string>();
            int bar = set.Length * 2 / 3;
            for (int i = 0; i < 300; i++) {
                string line = Lines.Pick(key, dice);
                for (int back = 1; back <= bar && back <= said.Count; back++) Check(said[said.Count - back] != line, "not said again so soon: " + key);
                said.Add(line);
            }
            var all = new System.Collections.Generic.HashSet<string>(said);
            Check(all.Count == set.Length, "every line of " + key + " gets its turn");
        }
        Lines.Forget();
        bool toned;
        string first = Lines.Pick("back", "lonely", dice, out toned), second = Lines.Pick("back", "lonely", dice, out toned);
        Check(toned && first != second, "the lines in a tone do not repeat either");
        Lines.Forget();
        // Every answer to a tap has its words.
        foreach (int answer in new[] { Act.Heart, Act.Dance, Act.Pat, Act.Shy, Act.Joke, Act.Laugh, Act.Butterfly, Act.Curious, Act.Greet, Act.Scold })
            for (int n = 1; n <= 3; n++) Check(Lines.Pick(Azusa.TapLine(n, answer, false), dice) != null, "a tap answered with " + Act.Names[answer] + " has words");
        Check(Azusa.TapLine(9, Act.Error, true) == "annoyed" && Azusa.TapLine(2, Act.Dance, false) == "heart_dance" && Azusa.TapLine(1, Act.Idle, false) == null, "protest, the dance after a heart, and nothing for nothing");
        Lines.Forget();
        // The program in front.
        foreach (string name in new[] { "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "vlc", "mpv", "mpc-hc", "mpc-hc64", "mpc-be64", "wmplayer", "video.ui", "applicationframehost", "powerpnt",
            "explorer", "photos", "obs64", "zoom", "ms-teams", "teams", "acrobat", "acrord32", "code", "devenv", "windowsterminal", "league of legends", "leagueclientux", "leagueclient", "riot client" })
            Check(Native.Kind(name, "") != Native.KindGame && Native.Kind(name, "") != Native.KindUnknown, "an ordinary full-screen program is not taken for a game: " + name);
        Check(Native.Kind("qqplayer", "") == Native.KindPlayer && Native.Kind("someplayer", "holiday.MP4 - Some Player") == Native.KindPlayer && Native.Kind("someplayer", "film.mkv") == Native.KindPlayer
            && Native.Kind("somegame", "Level.tsx editor") == Native.KindGame && Native.Kind("somegame", ".mp4") == Native.KindGame, "a program showing a video file is a player, whatever it is called");
        { int w0, w1, s0, s1;
          Act.Range(Act.Watch, 771, out w0, out w1);
          Check(w0 == 0 && w1 == 771 && !Act.Swing(Act.Watch, 771, out s0, out s1) && Act.Loop(Act.Watch, 771, out s0, out s1) && s0 == 0 && s1 == 771, "the popcorn clip is a true loop and is played whole"); }
        {
            const int A = Azusa.FocusAuto, H = Azusa.FocusHelper, F = Azusa.FocusFilm, G = Azusa.FocusGame;
            Check(Azusa.Lead(A, true, true, true) == G && Azusa.Lead(A, false, true, true) == F && Azusa.Lead(A, false, false, true) == H && Azusa.Lead(A, false, false, false) == A,
                "left to her: the match, then the film, then the helper");
            Check(Azusa.Lead(H, true, true, true) == H && Azusa.Lead(F, true, true, true) == F && Azusa.Lead(G, true, true, true) == G, "the user's choice comes first when all three are going on");
            Check(Azusa.Lead(H, true, true, false) == G && Azusa.Lead(F, true, false, true) == G && Azusa.Lead(G, false, true, true) == F && Azusa.Lead(F, false, false, true) == H,
                "a choice that is not going on changes nothing");
        }
        Check(Native.Kind("eldenring", "ELDEN RING") == Native.KindGame && Native.Kind("", "") == Native.KindUnknown, "an unknown program in full screen is taken for a game");
        Check(Native.Kind("chrome", "Cats - YouTube - Google Chrome") == Native.KindBrowser && Native.Kind("vlc", "film.mkv") == Native.KindPlayer && Native.Kind("applicationframehost", "Films & TV") == Native.KindPlayer && Native.Kind("applicationframehost", "Calculator") == Native.KindFrame, "browsers and players can show a film");
        Check(Native.Kind("cursor", "app.ts - proj - Cursor") == Native.KindGame && Native.Kind("someplayer", "holiday.mp4 - Some Player") == Native.KindPlayer, "a TypeScript file in an editor's title is not a video; a video file's name is");
        Check(Native.Kind("chrome", "Meet - abc-defg-hij - Google Chrome") == Native.KindCall && Native.Kind("zoom", "Zoom Meeting") == Native.KindCall && Native.Kind("powerpnt", "Slides") == Native.KindSlides, "a call or a presentation is not a film");
        // Her seat beside a film.
        foreach (Rectangle screen in new[] { new Rectangle(0, 0, 1920, 1080), new Rectangle(0, 0, 1366, 768), new Rectangle(1920, 0, 2560, 1440), new Rectangle(-1280, 0, 1280, 1024), new Rectangle(0, 0, 3840, 2160) })
            foreach (int own in new[] { 200, 300, 564, 900, 1152 }) {
                Rectangle seat = Azusa.FilmSeat(screen, own);
                Check(screen.Contains(seat) && seat.Width == seat.Height * 2 / 3 && seat.Height <= own && seat.Height <= Math.Max(200, screen.Height * 28 / 100), "her seat is small, never larger than she is, and inside the screen (" + screen.Width + "x" + screen.Height + ", " + own + ")");
                Check(seat.Right > screen.Right - screen.Width / 4 && screen.Bottom - seat.Bottom >= screen.Height / 12, "in the bottom right corner, clear of the player's bar");
            }
        // Listening for a film.
        var ear = new Ambient();
        ear.PretendVideo(true, true);
        long at = 0;
        for (int i = 0; i < 21; i++) ear.Sample(at += 450, 0, true);
        Check(!ear.Video && !ear.Steady, "nine seconds of sound are not yet a video");
        ear.Sample(at += 450, 0, true);
        Check(ear.Video && ear.Steady && ear.Music && ear.VideoAt == at, "ten seconds of sound while the display is kept on: a video");
        ear.PretendVideo(false, true);
        ear.Sample(at += 450, 0, true);
        Check(ear.Music && !ear.Steady, "one quiet moment: still playing, but no longer without a gap");
        ear.Sample(at += 450, 0, true);
        Check(!ear.Video && ear.KeptOn && at - ear.VideoAt <= 450, "a quiet scene ends the sound, not the display being kept on");
        ear.PretendVideo(true, true);
        for (int i = 0; i < 21; i++) ear.Sample(at += 450, 0, true);
        Check(ear.Video && !ear.Steady, "the sound is back, but only just");
        ear.Sample(at += 450, 0, true);
        Check(ear.Steady, "ten seconds without a gap again");
        ear.PretendVideo(true, false);
        ear.Sample(at += 450, 0, true);
        Check(!ear.Video && ear.Music, "sound without the display kept on is music, not a video");
        ear.Sample(at += 450, 0, false);
        Check(!ear.Video && !ear.Music && !ear.Steady, "not listening: nothing is heard");
        Say("words ok: " + keys + " keys, " + lines + " lines");
    }

    static int Frames(int clip) {
        using (Clip c = Open(clip == Scenes.Walk ? Act.WalkRight : clip)) { return Act.Shown(c.Id, c.Count); }
    }

    /// <summary>The stories she tells by herself: the catalogue keeps its rules, and the choice follows her feeling without repeating itself.</summary>
    static void Stories() {
        int[] allowed = { Act.Bored, Act.Coffee, Act.Butterfly, Act.Sit, Act.Curious, Act.Dance, Act.Shy, Act.Joke, Act.Read, Act.Mirror, Act.Glad, Act.Heart, Act.Laugh, Act.Work, Act.Victory, Scenes.Walk };
        var perFamily = new int[Mind.Family.Count]; var open = new int[Mind.Family.Count];
        var names = new System.Collections.Generic.HashSet<string>();
        var length = new System.Collections.Generic.Dictionary<int, int>();
        foreach (int k in allowed) length[k] = Frames(k);
        foreach (Scene s in Scenes.All) {
            string n = "story " + s.Name + ": ";
            Check(names.Add(s.Name) && s.Arabic.Length > 0, n + "has a name of its own");
            Check(s.Steps.Length >= 2 && s.Steps.Length <= 4, n + "two to four steps");
            int ms = 0, lines = 0, walks = 0; bool special = s.Only != 0 || s.Never != 0 || s.MinBond > 0 || s.MinEnergy > 0;
            for (int i = 0; i < s.Steps.Length; i++) {
                Step step = s.Steps[i]; int c = step.Clip; bool last = i == s.Steps.Length - 1;
                Check(Array.IndexOf(allowed, c) >= 0, n + "only clips that mean nothing else");
                ms += length[c] * 1000 / Clip.Fps + (last ? 0 : step.PauseMs);
                Check(step.PauseMs >= 0 && step.PauseMs <= Scenes.MaxPauseMs, n + "short pauses");
                Check(i == 0 || s.Steps[i - 1].Clip != c, n + "no clip twice in a row");
                if (c == Scenes.Walk) walks++;
                if (Scenes.Rest(c) > 0) special = true;
                if (step.Line != null) {
                    lines++;
                    Check((step.Line.StartsWith("self_") || step.Line == "sulk") && Lines.Pick(step.Line, new Random(1)) != null, n + "its line exists and is a line of her own: " + step.Line);
                }
                if (c == Act.Sit) Check(last, n + "sitting down is how a story ends");
                if (c == Act.Bored) Check(last || step.PauseMs >= 2000, n + "after the stool she stands a moment");
                if (c == Act.Laugh) Check(i > 0 && s.Steps[i - 1].Clip == Act.Joke, n + "she laughs only at her own joke");
                if (c == Act.Glad) Check(i > 0, n + "open arms never come first");
                if (c == Act.Mirror && !last) Check(Array.IndexOf(new[] { Act.Joke, Act.Glad, Act.Heart }, s.Steps[i + 1].Clip) >= 0, n + "after the mirror comes something glad");
                if (c == Act.Heart) Check(s.MinBond >= 50, n + "a heart out of nowhere only for a friend");
                if (c == Act.Work) Check(s.Only == 1 << Mind.Diligent && last, n + "only the diligent one sits down to work by herself, and last");
                if (s.Family == Mind.Family.Tired || s.Family == Mind.Family.Sulky) Check(Array.IndexOf(new[] { Act.Joke, Act.Dance, Act.Glad, Act.Heart, Act.Laugh, Act.Victory }, c) < 0, n + "nothing merry when worn out or sulking");
                if (s.Family == Mind.Family.Playful || s.Family == Mind.Family.Affectionate) Check(c != Act.Bored, n + "no boredom in a merry story");
            }
            Check(ms <= Scenes.MaxMs, n + "not longer than " + Scenes.MaxMs / 1000 + " s (" + ms / 1000 + ")");
            Check(lines <= 1 && walks <= 1, n + "one line and one walk at most");
            perFamily[s.Family]++; if (!special) open[s.Family]++;
        }
        for (int f = 0; f < Mind.Family.Count; f++) Check(perFamily[f] >= 3 && open[f] >= 2, "every kind has three stories, two of them for everyone and any time: " + Mind.Family.English[f]);
        foreach (string key in Lines.Keys) if (key.StartsWith("self_")) Check(!Azusa.feltBy.ContainsKey(key), "her own pastime does not move her mood: " + key);

        var time = new[] { new DateTime(2026, 1, 5, 14, 0, 0) };
        // The same seed tells the same stories.
        Mind one = NewMind(0, time), two = NewMind(0, time);
        for (int i = 0; i < 50; i++) {
            long now = i * 40000L; int a = one.Plan(now, true), b = two.Plan(now, true);
            Check(a == b && a >= 0, "the choice is repeatable");
            one.Begin(a, now); two.Begin(b, now);
        }
        // What she feels decides the kind; every kind can be reached.
        Func<int, Mind> fresh = k => NewMind(k, time);
        Mind m = fresh(0);
        Check(m.Leaning(0, true) == Mind.Family.Calm, "at rest: calm stories");
        m.Put(Mind.Joy, 80); Check(m.Leaning(0, true) == Mind.Family.Playful, "merry: playful stories");
        m = fresh(0); m.Put(Mind.Company, 85); m.Put(Mind.Bond, 60); Check(m.Leaning(0, true) == Mind.Family.Affectionate, "missing the user: stories about being near");
        m = fresh(0); m.Put(Mind.Boredom, 80); Check(m.Leaning(0, true) == Mind.Family.Restless, "bored: restless stories");
        m = fresh(0); m.Put(Mind.Energy, 95); Check(m.Leaning(0, true) == Mind.Family.Tired, "worn out: tired stories");
        Check(fresh(Mind.Diligent).Leaning(0, true) == Mind.Family.Focused && fresh(Mind.Cheerful).Leaning(0, true) == Mind.Family.Playful, "temperament shows in the stories");
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            m = fresh(k); m.Put(Mind.Joy, 85); m.Put(Mind.Irk, 70);
            Check(m.Leaning(0, true) == Mind.Family.Sulky, "cross: she sulks and never plays, however merry she was (personality " + k + ")");
        }
        // Over a long quiet afternoon, for every personality and state.
        for (int k = 0; k < Mind.Personalities.Length; k++)
            for (int state = 0; state < 5; state++) {
                m = fresh(k);
                if (state == 1) m.Put(Mind.Joy, 80); else if (state == 2) m.Put(Mind.Boredom, 80); else if (state == 3) m.Put(Mind.Energy, 95); else if (state == 4) m.Put(Mind.Irk, 70);
                m.Put(Mind.Bond, state == 1 ? 70 : 20);
                int previous = -1, told = 0; var at = new long[Scenes.All.Length]; var free = new System.Collections.Generic.Dictionary<int, long>();
                var count = new int[Scenes.All.Length]; var kinds = new System.Collections.Generic.HashSet<int>();
                for (int i = 0; i < at.Length; i++) at[i] = long.MinValue / 2;
                for (int i = 0; i < 300; i++) {
                    long now = i * 37000L;
                    int leaning = m.Leaning(now, true), a = m.Plan(now, true);
                    Check((a < 0) == (leaning < 0), "she leans to nothing exactly when there is no story to tell");
                    if (a < 0) continue;
                    Scene s = Scenes.All[a];
                    Check(s.Family == leaning, "the story is of the kind she leans to");
                    Check(a != previous && now - at[a] >= 180000, "never the same story twice in a row, nor within three minutes");
                    Check((s.Only == 0 || (s.Only & 1 << k) != 0) && (s.Never & 1 << k) == 0 && m.Get(Mind.Bond) >= s.MinBond, "a story suits who she is (" + s.Name + ", personality " + k + ")");
                    foreach (Step step in s.Steps) {
                        long until;
                        Check(!free.TryGetValue(step.Clip, out until) || now >= until, "the special clips do not come round too often (" + s.Name + ")");
                        if (Scenes.Rest(step.Clip) > 0) free[step.Clip] = now + Scenes.Rest(step.Clip);
                    }
                    m.Begin(a, now); m.Told(a, now);
                    previous = a; at[a] = now; count[a]++; told++; kinds.Add(s.Family);
                }
                Check(told >= 60, "there is something to tell most of the time (personality " + k + ", state " + state + ": " + told + ")");
                if (state == 0) Check(kinds.Count >= 2, "a quiet afternoon is not all of one colour (personality " + k + ")");
                if (state == 4) Check(!kinds.Contains(Mind.Family.Playful) && !kinds.Contains(Mind.Family.Affectionate), "nothing merry while she is cross (personality " + k + ")");
            }
        // No room beside her: no story with a walk.
        m = fresh(0);
        for (int i = 0; i < 80; i++) {
            int a = m.Plan(i * 200000L, false);
            if (a < 0) continue;
            foreach (Step step in Scenes.All[a].Steps) Check(step.Clip != Scenes.Walk, "no walk where there is no room");
            m.Begin(a, i * 200000L);
        }
        // A new day starts the count again; her own coffee does not rest her; a need is met once in a while only.
        m = fresh(0); m.Put(Mind.Energy, 95);
        int energy = m.Get(Mind.Energy);
        m.Record(Act.Coffee, 0, true); m.Record(Act.Sit, 1, true);
        Check(m.Get(Mind.Energy) == energy, "her own cup of coffee shows she is tired; it does not rest her");
        m.Record(Act.Coffee, 100000, false);
        Check(m.Get(Mind.Energy) > energy, "a break the user is reminded of does");
        m = fresh(0); m.Put(Mind.Boredom, 80);
        int index = Scenes.Find("rest_snack"); int bored = m.Get(Mind.Boredom);
        m.Begin(index, 0); m.Told(index, 0);
        int after = m.Get(Mind.Boredom);
        m.Told(index, 600000);
        Check(after < bored && m.Get(Mind.Boredom) == after, "a story eases the need behind it, but not one story after another");
        m.Told(index, 1900000);
        Check(m.Get(Mind.Boredom) < after, "half an hour later it does again");
        Say("stories ok: " + Scenes.All.Length);
    }

    /// <summary>The mood model keeps its promises for every personality.</summary>
    static void Moods() {
        var time = new[] { new DateTime(2026, 1, 5, 14, 0, 0) };
        Mind mind = NewMind(0, time);
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            mind.Select(k); mind.Settle();
            Check(mind.IdleAction(0, 0) == 0, "no boredom while the user is active");
            int sleep = 0, steps = 0;
            for (uint t = 0; t < 400000 && sleep == 0; t += 500) {
                int action = mind.IdleAction(t, t);
                if (action != 0) steps++;
                if (action == Act.Sleep) sleep = (int)t;
            }
            Check(sleep > 20000 && steps == 3, "bored, then sits, then sleeps (personality " + k + ")");
            foreach (Zone zone in new[] { Zone.Head, Zone.Body, Zone.Legs })
                for (int n = 1; n <= 8; n++) { int a = mind.Tap(n, zone, 900000 + n); Check(a >= 1 && a <= Act.Count && a != Act.Drag, "tap answer"); }
        }
        mind.Select(Mind.Moody); mind.Settle();
        Check(mind.TooMuch(3) && !mind.TooMuch(2), "the moody one protests at the third tap");
        int protest = mind.Tap(3, Zone.Body, 1);
        Check(protest == Act.Scold || protest == Act.Error, "too many taps annoy her");
        mind = NewMind(Mind.Dynamic, time);
        int joy = mind.Get(Mind.Joy), bond = mind.Get(Mind.Bond);
        Check(mind.TaskEvent(Agents.Finished, 1, 5) == Act.Celebrate && mind.Get(Mind.Joy) > joy, "a finished task is celebrated");
        Check(mind.TaskEvent(Agents.Finished, 5, 6) == Act.Dance, "every fifth finished task is a dance");
        Check(mind.TaskEvent(Agents.Started, 5, 7) == Act.Think, "a started task makes her think");
        for (int i = 0; i < 5; i++) mind.Stroke(i * 30000);
        Check(mind.Get(Mind.Bond) > bond, "stroking strengthens the bond");

        // Bounded and finite, whatever happens and however long it takes.
        var fuzz = new Random(7);
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            Mind m = NewMind(k, time);
            bool fine = true;
            for (int i = 0; i < 20000; i++) {
                if (fuzz.Next(3) == 0) m.Advance(fuzz.NextDouble() * fuzz.Next(1, 43200), fuzz.Next(Mind.Doing.Count)); else m.Feel(fuzz.Next(Mind.Ev.Count));
                for (int l = 0; l < Mind.Levels; l++) { int v = m.Get(l); if (v < 0 || v > 100) fine = false; }
                if (m.Feeling < 0 || m.Feeling > Mind.Band.Cross || m.Best(i % 2 == 0) < 0) fine = false;
            }
            Check(fine, "every level stays between 0 and 100 (personality " + k + ")");
        }
        // The same time passes the same way in one step or in many.
        Mind one = NewMind(0, time), many = NewMind(0, time);
        one.Feel(Mind.Ev.TaskDone); one.Feel(Mind.Ev.TooMany); many.Feel(Mind.Ev.TaskDone); many.Feel(Mind.Ev.TooMany);
        one.Advance(600, Mind.Doing.Present);
        for (int i = 0; i < 300; i++) many.Advance(2, Mind.Doing.Present);
        Check(Same(one, many), "ten minutes pass the same in one step as in two-second ticks");
        one.Advance(8 * 3600, Mind.Doing.Resting);
        for (int i = 0; i < 8; i++) many.Advance(3600, Mind.Doing.Resting);
        Check(Same(one, many), "and a night the same in one step as hour by hour");
        // A feeling lasts minutes, not seconds, and does not last for ever.
        Mind m1 = NewMind(0, time);
        int rest = m1.Get(Mind.Joy);
        m1.Feel(Mind.Ev.TaskDone);
        int peak = m1.Get(Mind.Joy);
        m1.Advance(60, Mind.Doing.Working);
        Check(peak >= rest + 8 && m1.Get(Mind.Joy) >= rest + (peak - rest) / 2, "a minute later most of the joy is still there");
        m1.Advance(25 * 60, Mind.Doing.Working);
        Check(m1.Get(Mind.Joy) <= rest + 2, "and half an hour later it has faded");
        // Failures add up, by personality.
        int dynamic = FirstScold(Mind.Dynamic, time), moody = FirstScold(Mind.Moody, time);
        Check(dynamic >= 3 && dynamic <= 5 && moody >= 1 && moody <= 3 && moody < dynamic, "repeated failures make her cross, the moody one sooner (" + moody + " and " + dynamic + ")");
        Check(FirstScold(Mind.Caring, time) == 0 && FirstScold(Mind.Timid, time) == 0, "the caring and the timid one are sorry, never cross about a failure");
        Mind m2 = NewMind(0, time);
        Check(m2.TaskEvent(Agents.Failed, 0, 0) == Act.Error, "one failure: she is sorry");
        Check(m2.TaskEvent(Agents.Finished, 1, 0) == Act.Glad && m2.TaskEvent(Agents.Finished, 2, 0) == Act.Celebrate, "the success after a failure is relief; the next one a celebration again");
        for (int i = 0; i < 3; i++) { m2.Feel(Mind.Ev.Shaken); m2.Feel(Mind.Ev.TooMany); }
        Check(m2.TaskEvent(Agents.Started, 0, 0) == Act.Think && m2.TaskEvent(Agents.Finished, 4, 0) == Act.Celebrate, "however cross, a start is thinking and a success is celebrated");
        Check(m2.TaskEvent(Agents.Finished, 6, 0) == Act.Victory && m2.TaskEvent(Agents.Finished, 15, 0) == Act.Dance, "every third finished task is her victory dance; every fifth stays the dance");
        // A day of work together lifts her; a day with nothing does not; and working beside the user is not loneliness.
        Mind busy = NewMind(0, time), idle = NewMind(0, time);
        bool lonely = false;
        for (int i = 0; i < 16; i++) {
            busy.TaskEvent(Agents.Finished, 1, 0); busy.Advance(1800, Mind.Doing.Working); idle.Advance(1800, Mind.Doing.Present);
            if (busy.Feeling == Mind.Band.Lonely) lonely = true;
        }
        Check(busy.Get(Mind.Joy) > idle.Get(Mind.Joy) && !lonely, "a productive day leaves her happier than an empty one, and never lonely");
        Mind empty = NewMind(0, time);
        for (int i = 0; i < 3; i++) empty.Advance(1800, Mind.Doing.Present);
        Check(empty.Feeling == Mind.Band.Bored && empty.Best(false) == Mind.Family.Restless, "an hour and a half with nothing to do: bored and restless");

        // ---- Energy follows the user's real session: an hour or two of work shows, a few minutes away do not undo it.
        {
            Mind w = NewMind(0, time);
            int start = w.Get(Mind.Energy);
            w.Advance(40 * 60, Mind.Doing.Working);
            int after40 = w.Get(Mind.Energy);
            Check(start - after40 >= 18 && start - after40 <= 26, "forty minutes of work cost about a fifth of her energy (" + start + " -> " + after40 + ")");
            w.Advance(5 * 60, Mind.Doing.Away);
            Check(w.Get(Mind.Energy) - after40 <= 2, "five minutes away give next to nothing back");
            w.Advance(15 * 60, Mind.Doing.Napping);
            int napped = w.Get(Mind.Energy);
            Check(napped - after40 >= 4 && napped - after40 <= 8, "a nap of a quarter of an hour gives a little back (" + after40 + " -> " + napped + ")");
            Mind d = NewMind(0, time), dil = NewMind(Mind.Diligent, time), sl = NewMind(Mind.Sleepy, time);
            d.Advance(110 * 60, Mind.Doing.Working); dil.Advance(110 * 60, Mind.Doing.Working); sl.Advance(75 * 60, Mind.Doing.Working);
            Check(d.Feeling == Mind.Band.Tired && d.WhyKey == "tired.load" && dil.Feeling != Mind.Band.Tired && sl.Feeling == Mind.Band.Tired,
                "under two hours of work without a break tire her; the diligent one lasts longer, the sleepy one less");
            d.Advance(3600, Mind.Doing.Resting);
            Check(d.Feeling != Mind.Band.Tired && d.Get(Mind.Energy) >= 55, "an hour of real rest: no longer tired");
            Mind g = NewMind(0, time);
            g.Advance(60 * 60, Mind.Doing.Playing);
            int played = g.Get(Mind.Energy);
            g.Feel(Mind.Ev.Lost);
            Check(played - g.Get(Mind.Energy) >= 4 && g.Feeling == Mind.Band.Sad && g.WhyKey == "sad.lost", "a lost match costs energy and saddens her");
            g.Stroke(0);
            Check(g.Feeling != Mind.Band.Sad, "and a stroke on the head ends the sadness");
            Mind win = NewMind(0, time);
            win.Advance(60 * 60, Mind.Doing.Playing);
            int beforeWin = win.Get(Mind.Energy);
            win.Feel(Mind.Ev.Won);
            Check(win.Get(Mind.Energy) > beforeWin && win.Feeling >= Mind.Band.Happy && win.Feeling <= Mind.Band.Excited, "a win lifts her");
        }
        // ---- Nobody is nagged for simply working, whatever her personality.
        for (int kind = 0; kind < Mind.Personalities.Length; kind++) {
            Mind w = NewMind(kind, time);
            bool nagged = false;
            for (int minute = 0; minute < 150; minute++) {
                w.Advance(60, Mind.Doing.Working);
                if (minute % 6 == 5) w.TaskEvent(minute == 41 || minute == 71 ? Agents.Failed : Agents.Finished, minute / 6 + 1, 0);
                int f = w.Feeling;
                if (f == Mind.Band.Cross || f == Mind.Band.Lonely || f == Mind.Band.Bored || f == Mind.Band.Sad) nagged = true;
            }
            Check(!nagged, Mind.Personalities[kind] + ": two and a half hours of work with two failures never make her cross, lonely, bored or sad");
        }
        // ---- A run of finished tasks does not lift the mood without end, and is not a hop each time.
        {
            Mind r = NewMind(0, time);
            int hops = 0;
            for (int i = 1; i <= 12; i++) { if (r.TaskEvent(Agents.Finished, i * 5 + 1, 0) == Act.Celebrate) hops++; r.Advance(50, Mind.Doing.Working); }
            for (int i = 0; i < 30; i++) r.Advance(60, Mind.Doing.Working);
            Check(hops <= 5 && r.Get(Mind.Joy) <= 55 + 14, "twelve tasks in ten minutes: a few hops, then gladness; half an hour later the mood is near her own again (" + hops + ", " + r.Get(Mind.Joy) + ")");
        }
        // ---- The word does not flicker, and does not stay for ever.
        {
            Mind h = NewMind(0, time);
            h.Put(Mind.Joy, 64); int first = h.Feeling;
            h.Put(Mind.Joy, 64);
            h.Advance(1, Mind.Doing.Present); int entered = h.Feeling;      // entered now; from here on nothing happens
            int held = 0;
            for (int i = 0; i < 170 && h.Feeling == Mind.Band.Happy; i++) { h.Advance(1, Mind.Doing.Present); held++; }
            Check(first == Mind.Band.Happy && entered == Mind.Band.Happy, "a lift makes her happy");
            Mind worn = NewMind(0, time);
            int minutes = 0, longest = 0, run = 0;
            for (; minutes < 180; minutes++) {
                worn.Advance(60, Mind.Doing.Working);
                if (minutes % 5 == 0) worn.Feel(Mind.Ev.Good);
                if (minutes % 7 == 0) worn.Feel(Mind.Ev.Music);
                if (worn.Feeling == Mind.Band.Happy || worn.Feeling == Mind.Band.Excited) { run++; longest = Math.Max(longest, run); } else run = 0;
            }
            Check(longest <= 75, "kept in high spirits by small good things, she still does not stay 'happy' for hours on end (longest " + longest + " min)");
            Mind quiet = NewMind(0, time);
            bool lonelyThere = false;
            for (int i = 0; i < 180; i++) { quiet.Advance(60, i % 3 == 0 ? Mind.Doing.Reading : Mind.Doing.Present); if (quiet.Feeling == Mind.Band.Lonely) lonelyThere = true; }
            Check(!lonelyThere, "three hours with the user there but never touching her: never 'lonely'");
        }
        // ---- Calm has shades, and each has its explanation.
        {
            Mind c = NewMind(0, time);
            Check(c.Feeling == Mind.Band.Calm && c.Mild == Mind.Shade.Plain && c.Tone == null && c.WhyKey == "calm.plain", "at rest: plainly calm");
            c.Put(Mind.Energy, 55);
            Check(c.Mild == Mind.Shade.Drowsy && c.Tone == "sleepy" && c.WhyKey == "calm.drowsy", "energy half gone: calm but drowsy, and her words are sleepy");
            c.Settle(); c.Put(Mind.Company, 56);
            Check(c.Mild == Mind.Shade.Missing && c.Tone == null, "not touched for long: she misses the user a little, without the sad voice");
            c.Settle(); c.Put(Mind.Boredom, 45);
            Check(c.Mild == Mind.Shade.Restless, "a quiet stretch: looking for something to do");
            c.Settle(); c.Put(Mind.Joy, 47);
            Check(c.Mild == Mind.Shade.Low && c.Tone == "low", "a little down");
            c.Settle(); c.Put(Mind.Joy, 60);
            Check(c.Mild == Mind.Shade.Content, "content");
            bool words = true;
            foreach (int level in new[] { Mind.Joy, Mind.Energy, Mind.Irk, Mind.Company, Mind.Boredom }) {
                foreach (double value in new[] { 5.0, 30, 47, 60, 70, 95 }) {
                    c.Settle(); c.Put(level, value);
                    foreach (string shown in new[] { c.Why(), c.Help(), c.EnergyNote(), MoodPanel.Word(c, false, false), MoodPanel.Word(c, true, false) }) {
                        if (string.IsNullOrEmpty(shown) || shown.Length > 46) words = false;
                        foreach (char ch in shown) if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z')) words = false;
                    }
                }
            }
            Check(words, "the panel has a reason and an advice in Arabic for every state, each short enough for its line");
            c.Settle(); c.Put(Mind.Joy, 70);
            Check(MoodPanel.Word(c, true, false).StartsWith("مركّزة · ", StringComparison.Ordinal) && MoodPanel.Word(c, true, false).Contains(Mind.Band.Names[Mind.Band.Happy]), "working, the panel still says how she feels");
        }
        // ---- Yesterday leaves a small trace; the format before this one is still read.
        {
            Mind y = NewMind(0, time);
            for (int i = 0; i < 6; i++) y.TaskEvent(Agents.Finished, i * 5 + 1, 0);
            y.Feel(Mind.Ev.Won); y.Stroke(0);
            string evening = y.Serialize();
            time[0] = time[0].AddHours(10);
            Mind next = NewMind(0, time);
            next.Restore(evening); next.NewDay(1);
            time[0] = time[0].AddHours(-10);
            Mind bad = NewMind(0, time);
            for (int i = 0; i < 4; i++) bad.Feel(Mind.Ev.TaskFail);
            bad.Feel(Mind.Ev.Lost);
            string badNight = bad.Serialize();
            time[0] = time[0].AddHours(10);
            Mind after = NewMind(0, time);
            after.Restore(badNight); after.NewDay(1);
            Mind running = NewMind(0, time);
            for (int i = 0; i < 6; i++) running.TaskEvent(Agents.Finished, i * 5 + 1, 0);
            running.NewDay(1);
            time[0] = time[0].AddHours(-10);
            Check(next.Echo >= 3 && next.Echo <= 6 && after.Echo <= -3 && after.Echo >= -6 && running.Echo == 0,
                "a good day lifts the next morning a little, a bad one lowers it, and midnight in a running evening changes nothing (" + next.Echo.ToString("0.#") + ", " + after.Echo.ToString("0.#") + ")");
            // Left on over midnight: the new day begins with no rest behind it, and yesterday's trace is laid down by the night's rest, once.
            Mind on = NewMind(0, time);
            for (int i = 0; i < 6; i++) on.TaskEvent(Agents.Finished, i * 5 + 1, 0);
            on.Feel(Mind.Ev.Won);
            on.NewDay(1);
            double atMidnight = on.Echo;
            on.Advance(5 * 3600, Mind.Doing.Resting);
            double atDawn = on.Echo;
            on.Advance(3600, Mind.Doing.Working); on.NewDay(1);
            Mind nap = NewMind(0, time);
            for (int i = 0; i < 6; i++) nap.TaskEvent(Agents.Finished, i * 5 + 1, 0);
            nap.Advance(5 * 3600, Mind.Doing.Resting); nap.Advance(3 * 3600, Mind.Doing.Working); nap.NewDay(1);
            Check(atMidnight == 0 && atDawn >= 3 && on.Echo > 0 && on.Echo <= atDawn && nap.Echo == 0,
                "left running, yesterday's trace comes with the night's rest and not at midnight; an afternoon away is not the night (" + atDawn.ToString("0.#") + ")");
            Check(Mind.Together(1) == "أول يوم معاً" && Mind.Together(2) == "يومان معاً" && Mind.Together(5) == "5 أيام معاً" && Mind.Together(11) == "11 يوماً معاً" && Mind.Together(103) == "103 أيام معاً", "the days together are counted in good Arabic");
            Mind fresh = NewMind(0, time);
            bool arrows = false;
            for (int i = 0; i < Mind.Levels; i++) if (fresh.Trend(i) != 0) arrows = true;
            Mind fell = NewMind(0, time);
            fell.Advance(25 * 60, Mind.Doing.Working);
            Check(!arrows && fell.Trend(Mind.Energy) < 0, "no arrows on a fresh start; after twenty-five minutes of work the energy's arrow points down");
            Mind okay = NewMind(0, time);
            okay.TaskEvent(Agents.Finished, 1, 0); bool plain = !okay.Relieved;
            okay.TaskEvent(Agents.Failed, 0, 0); okay.TaskEvent(Agents.Finished, 2, 0);
            Check(plain && okay.Relieved, "relief is told only for the first success after a failure");
            Check(evening.Split(' ').Length == 13 && evening.StartsWith("3 ", StringComparison.Ordinal) && Math.Abs(next.ClosedSeconds - 36000) < 5, "saved in the new format, and the time closed is known");
            Mind old = NewMind(0, time);
            long unix = (long)(time[0].ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
            old.Restore("2 7.51 0 81 5.24 31.65 0 23 3 20260105 " + unix);
            Check(old.Get(Mind.Bond) == 23 && old.Get(Mind.Joy) <= 73 && old.Feeling != Mind.Band.Excited, "the format before this one still loads, with its crept-up mood half taken back (" + old.Get(Mind.Joy) + ")");
            Mind lonely2 = NewMind(0, time);
            lonely2.Put(Mind.Bond, 30); lonely2.Put(Mind.Company, 80);
            bool longed = lonely2.Feeling == Mind.Band.Lonely;
            lonely2.Feel(Mind.Ev.Back);
            Check(longed && lonely2.Feeling != Mind.Band.Lonely, "her return ends the longing at once, even with the clock standing still");
        }
        // Rest.
        Mind m3 = NewMind(0, time);
        m3.Put(Mind.Energy, 95);
        Check(m3.Feeling == Mind.Band.Tired && m3.Best(false) == Mind.Family.Tired, "worn out: tired");
        int tired = m3.Get(Mind.Energy);
        double soon = m3.StageAfterMs(2);
        m3.Advance(8 * 3600, Mind.Doing.Resting);
        Check(m3.Get(Mind.Energy) > tired + 40 && m3.StageAfterMs(2) > soon, "a night's rest restores her, and she no longer drops off so soon");
        time[0] = new DateTime(2026, 1, 5, 3, 30, 0);
        int night = NewMind(0, time).Get(Mind.Energy);
        time[0] = new DateTime(2026, 1, 5, 14, 0, 0);
        Check(night < NewMind(0, time).Get(Mind.Energy) - 20, "the small hours weigh on her");
        // The trial's waits (35, 80 and 150 seconds alone) rest on these.
        Mind m4 = NewMind(0, time);
        Check(m4.StageAfterMs(0) < 34000 && m4.StageAfterMs(1) < 79000 && m4.StageAfterMs(2) > 81000 && m4.StageAfterMs(2) < 148000, "at rest in the afternoon: bored after half a minute, asleep after two");
        // Company.
        Mind m5 = NewMind(Mind.Caring, time);
        m5.Put(Mind.Bond, 40);
        Check(m5.Welcome() == Act.Greet, "back after a moment: a wave");
        m5.Advance(4 * 3600, Mind.Doing.Away);
        Check(m5.Feeling == Mind.Band.Lonely && m5.Welcome() == Act.Glad && m5.Tone == "lonely", "after hours alone she misses the user and welcomes them with open arms");
        int before = m5.Get(Mind.Joy);
        m5.Feel(Mind.Ev.Back);
        Check(m5.Get(Mind.Joy) > before + 4 && m5.Feeling != Mind.Band.Lonely && m5.CauseAt(0).Ev == Mind.Ev.Back, "the return makes her happy, and is remembered as the reason");
        // Personalities differ on the same afternoon.
        Mind a1 = NewMind(Mind.Dynamic, time), a2 = NewMind(Mind.Moody, time), a3 = NewMind(Mind.Cheerful, time);
        foreach (Mind m in new[] { a1, a2, a3 }) for (int i = 0; i < 3; i++) m.Feel(Mind.Ev.TooMany);
        Check(a1.Feeling == Mind.Band.Cross && a2.Feeling == Mind.Band.Cross && a3.Feeling != Mind.Band.Cross, "pestered three times: cross, except the cheerful one");
        foreach (Mind m in new[] { a1, a2, a3 }) m.Advance(600, Mind.Doing.Present);
        Check(a1.Feeling != Mind.Band.Cross && a2.Feeling == Mind.Band.Cross, "ten minutes later only the moody one still holds it against you");
        Check(a2.Tap(1, Zone.Body, 0) == Act.Scold && a1.Tap(1, Zone.Body, 0) != Act.Scold, "and answers a tap crossly");
        Mind shy = NewMind(Mind.Timid, time);
        shy.Put(Mind.Irk, 80);
        Check(shy.Tap(1, Zone.Body, 0) == Act.Shy && shy.Tap(9, Zone.Body, 0) == Act.Error, "the timid one never scolds: she shrinks back");
        Mind stroked = NewMind(Mind.Moody, time);
        stroked.Put(Mind.Irk, 60);
        stroked.Stroke(0);
        Check(stroked.Get(Mind.Irk) < 40, "stroking soothes");
        // What fits her now.
        Mind m6 = NewMind(0, time);
        Check(m6.Feeling == Mind.Band.Calm && m6.Best(false) == Mind.Family.Calm && m6.Best(true) == Mind.Family.Focused, "at rest: calm; with work going on: focused");
        m6.Feel(Mind.Ev.TaskDone);
        Check(m6.Feeling == Mind.Band.Happy && m6.Tone == "up", "after a success: happy");
        m6.Feel(Mind.Ev.TaskDone);
        Check(m6.Feeling == Mind.Band.Excited && m6.Best(false) == Mind.Family.Playful && m6.Tone == "up", "after three in a row: excited and playful");
        m6.Settle(); m6.Put(Mind.Irk, 70);
        Check(m6.Best(false) == Mind.Family.Sulky && m6.Tone == "cross", "cross: she sulks");
        Check(NewMind(Mind.Cheerful, time).Best(false) == Mind.Family.Playful && NewMind(Mind.Diligent, time).Best(false) == Mind.Family.Focused, "temperament shows at rest: the cheerful one plays, the diligent one works");
        // The bond.
        Mind m7 = NewMind(0, time);
        int was = m7.Get(Mind.Bond);
        for (int i = 0; i < 500; i++) m7.Stroke(i * 30000);
        Check(m7.Get(Mind.Bond) <= was + 3 && m7.Get(Mind.Bond) > was, "closeness grows by a few points a day at most");
        int kept = m7.Get(Mind.Bond);
        m7.Settle();
        int mood = m7.Get(Mind.Joy);
        for (int a = 1; a <= Act.Count; a++) m7.Record(a, a * 100000L);
        Check(m7.Get(Mind.Bond) == kept && m7.Get(Mind.Joy) == mood, "what she does by herself changes neither the bond nor her mood");
        time[0] = time[0].AddDays(1);
        m7.NewDay(1);
        Check(m7.Get(Mind.Bond) == kept + 1, "a new day together adds to it");
        m7.NewDay(5);
        Check(m7.Get(Mind.Bond) == kept + 1 - 10, "days apart take some away");
        time[0] = new DateTime(2026, 1, 5, 14, 0, 0);
        // Kept between runs.
        Mind saved = NewMind(Mind.Moody, time);
        saved.Feel(Mind.Ev.TooMany); saved.Feel(Mind.Ev.TaskDone); saved.Advance(700, Mind.Doing.Present);
        string text = saved.Serialize();
        Mind other = NewMind(Mind.Moody, time);
        other.Restore(text);
        Check(Same(saved, other), "how she feels survives a restart");
        time[0] = time[0].AddHours(9);
        Mind later = NewMind(Mind.Moody, time);
        later.Restore(text);
        saved.Advance(9 * 3600, Mind.Doing.Resting);
        Check(Same(saved, later) && later.Get(Mind.Irk) == 0, "the hours the program was closed count as a night's rest");
        time[0] = new DateTime(2026, 1, 5, 14, 0, 0);
        string good = other.Serialize();
        foreach (string bad in new[] { "1 2 x", "2 1 1 1 1 1 1 1 1 1", "2 NaN 0 50 20 30 20 20 0 20260105 1767621600", "2 0 0 500 20 30 20 20 0 20260105 1767621600", "2 0 0 50 20 30 20 20 0 x 1767621600", "3 0 0 50 20 30 20 20 0 20260105 1767621600", "2 0 Infinity 50 20 30 20 20 0 20260105 1767621600" })
            other.Restore(bad);
        Check(other.Serialize() == good, "a damaged entry is ignored whole");
        other.Restore("10 20 30 40 77");
        Check(other.Get(Mind.Bond) == 77, "the earlier format carries over its bond");
        // Words.
        foreach (string key in Lines.Keys) {
            int dot = key.IndexOf('.');
            foreach (string line in Lines.All(key)) foreach (char c in line) Check(c < 0x0590 || c > 0x06FF, "lines are in English: " + key);
            if (dot < 0) continue;
            bool found = false;
            foreach (string k in Lines.Keys) if (k == key.Substring(0, dot)) found = true;
            Check(found && Array.IndexOf(new[] { "up", "low", "lonely", "sleepy", "cross" }, key.Substring(dot + 1)) >= 0, "a line in a tone has its plain line: " + key);
        }
        bool toned;
        Check(Lines.Pick("back", "lonely", new Random(1), out toned) != null && toned && Lines.Pick("stroke", "lonely", new Random(1), out toned) != null && toned, "a lonely line, or failing that a low one");
        Check(Lines.Pick("drive", "cross", new Random(1), out toned) != null && !toned && Lines.Pick("drive", null, new Random(1), out toned) != null, "no line in that tone: the plain one");
        Check(Mind.Ev.Names.Length == Mind.Ev.Count && Mind.Band.Names.Length == 8 && Mind.Family.Names.Length == Mind.Family.Count, "every event, feeling and leaning has its name");
        Say("mood ok");
    }

    /// <summary>AzusaTest.exe mood [0-6|all] [productive|ignored|poked|gaming|failing|restart] : her levels over a scripted day, every half hour.</summary>
    static void MoodDay(string who, string scenario) {
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            int only;
            if (who != "all" && (!int.TryParse(who, out only) || only != k)) continue;
            var time = new[] { new DateTime(2026, 1, 5, 8, 0, 0) };
            Mind mind = NewMind(k, time);
            var bands = new int[8];
            Say("personality " + k + ", " + scenario);
            Say("time   feeling  leaning       mood energy irk company boredom bond");
            for (int minute = 0; minute <= 16 * 60; minute++) {
                int hour = 8 + minute / 60, of = minute % 60, doing = Mind.Doing.Present;
                bool work = (hour >= 9 && hour < 13) || (hour >= 14 && hour < 18);
                if (hour == 13) doing = Mind.Doing.Away;        // lunch
                switch (scenario) {
                    case "productive": case "restart":
                        if (work) { doing = Mind.Doing.Working; if (of % 20 == 0) mind.TaskEvent(Agents.Started, 0, 0); if (of % 20 == 12) mind.TaskEvent(Agents.Finished, 1, 0); }
                        if (minute == 150) mind.Tap(1, Zone.Head, 0);
                        if (minute == 420) mind.Stroke(0);
                        if (hour >= 20 && hour < 22) doing = Mind.Doing.Watching;
                        break;
                    case "poked":
                        if (hour >= 9 && hour < 18 && hour != 13 && of % 30 == 0) { mind.Tap(1, Zone.Body, 0); mind.Tap(9, Zone.Body, 0); }
                        break;
                    case "gaming":
                        if (hour >= 19 && hour < 23) {
                            doing = Mind.Doing.Playing;
                            int m = minute - 11 * 60;
                            if (m % 70 == 0) mind.Feel(Mind.Ev.GameStart);
                            if (m % 7 == 3) mind.Feel(Mind.Ev.Kill);
                            if (m % 9 == 5) mind.Feel(m % 27 == 23 ? Mind.Ev.DiedFunny : Mind.Ev.Died);
                            if (m % 70 == 65) mind.Feel(m / 70 == 1 ? Mind.Ev.Lost : Mind.Ev.Won);
                        }
                        break;
                    case "failing":
                        if (hour >= 14 && hour < 17) { doing = Mind.Doing.Working; if (of % 10 == 0) mind.TaskEvent(Agents.Started, 0, 0); if (of % 10 == 6) mind.TaskEvent(hour == 16 && of == 36 ? Agents.Finished : Agents.Failed, 1, 0); }
                        break;
                }
                bands[mind.Feeling]++;
                if (of % 30 == 0)
                    Say(string.Format("{0:00}:{1:00}  {2,-8} {3,-13} {4,4} {5,6} {6,3} {7,7} {8,7} {9,4}", hour % 24, of, Mind.Band.English[mind.Feeling], Mind.Family.English[mind.Best(doing == Mind.Doing.Working)],
                        mind.Get(Mind.Joy), mind.Get(Mind.Energy), mind.Get(Mind.Irk), mind.Get(Mind.Company), mind.Get(Mind.Boredom), mind.Get(Mind.Bond)));
                time[0] = time[0].AddMinutes(1);
                mind.Advance(60, doing);
            }
            string spent = "minutes:";
            for (int b = 0; b < bands.Length; b++) if (bands[b] > 0) spent += " " + Mind.Band.English[b] + " " + bands[b];
            Say(spent);
            if (scenario == "restart") {
                string text = mind.Serialize();
                time[0] = time[0].AddHours(8);
                Mind next = NewMind(k, time);
                next.Restore(text);
                Say(string.Format("closed for the night, started at 08:00: {0}, mood {1}, energy {2}, company {3}, hello: {4}", Mind.Band.English[next.Feeling], next.Get(Mind.Joy), next.Get(Mind.Energy), next.Get(Mind.Company), Act.Names[next.Welcome()]));
            }
            Say("");
        }
    }

    /// <summary>A pull along the ground makes her walk; anything steeper lifts her.</summary>
    static void Pulls() {
        Check(Azusa.Level(40, 0) && Azusa.Level(-40, 0) && Azusa.Level(40, 12) && Azusa.Level(-60, -20), "a level pull, either way, is walking");
        Check(!Azusa.Level(0, 40) && !Azusa.Level(0, -40) && !Azusa.Level(30, 30) && !Azusa.Level(-30, 25) && !Azusa.Level(40, -22), "up, down and diagonal pulls lift her");
        foreach (string key in new[] { "morning", "noon", "evening", "night", "late", "back", "start", "done", "done5", "fail", "fail_cross", "waiting", "stroke", "heart", "annoyed", "shaken", "carry",
            "sleep", "wake", "bored", "break", "music", "battery", "plugged", "unplugged", "charged", "typing", "curious", "sit", "held", "game", "watch", "copy", "cut", "paste", "moved", "copy_line", "cut_line", "paste_pair", "paste_line", "burst", "read", "shot", "caught", "died", "died_funny", "ally_kill", "ally_died", "their_objective", "turret", "turret_lost", "aced", "kill", "streak", "ace", "assist", "objective", "objective_big", "gg", "won", "lost", "milestone",
            "offline", "online", "drive", "download", "headphones", "speakers", "birthday", "newyear", "eid", "ramadan", "missed", "relief", "sulk", "team_on", "team_one", "team_done" }) {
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
                {   // a thread Codex runs by itself beside the user's: its little tasks are nobody's news
                    string side = Path.Combine(codex, "rollout-side.jsonl");
                    File.WriteAllText(side, "{\"timestamp\":\"2026-01-01T00:00:00Z\",\"type\":\"session_meta\",\"payload\":{\"session_id\":\"s\",\"parent_thread_id\":\"s\",\"originator\":\"Codex Desktop\",\"thread_source\":\"guardian_review\",\"model_provider\":\"x\"}}\n");
                    bool quiet = true;
                    foreach (string kind in new[] { "task_started", "task_complete", "task_started", "error" }) {
                        File.AppendAllText(side, "{\"timestamp\":\"2026-01-01T00:00:00Z\",\"type\":\"event_msg\",\"payload\":{\"type\":\"" + kind + "\"}}\n");
                        for (int i = 0; i < 12; i++) { Thread.Sleep(50); if (agents.Poll(now += 50) != 0 || agents.Busy) quiet = false; }
                    }
                    Check(quiet, "a Codex review thread beside the user's starts and ends nothing");
                    string own = Path.Combine(codex, "rollout-own.jsonl");
                    File.WriteAllText(own, "{\"timestamp\":\"2026-01-01T00:00:00Z\",\"type\":\"session_meta\",\"payload\":{\"session_id\":\"s\",\"originator\":\"Codex Desktop\",\"source\":\"vscode\",\"thread_source\":\"user\"}}\n");
                    wait();
                    File.AppendAllText(own, "{\"timestamp\":\"2026-01-01T00:00:00Z\",\"type\":\"event_msg\",\"payload\":{\"type\":\"task_started\"}}\n");
                    Check(wait() == Agents.Started, "the user's own Codex thread still does");
                    File.AppendAllText(own, "{\"timestamp\":\"2026-01-01T00:00:00Z\",\"type\":\"event_msg\",\"payload\":{\"type\":\"task_complete\"}}\n");
                    Check(wait() == Agents.Finished && !agents.Busy, "and its end is the end");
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
                Check(agents.Asking, "and the question stays open until the session writes again");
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

                // ---- helpers left working in the background
                string team = Path.Combine(claude, "team.jsonl"), sub = Path.Combine(claude, "team", "subagents"), closing = Path.Combine(claude, "team", "workflows");
                Directory.CreateDirectory(Path.Combine(sub, "workflows")); Directory.CreateDirectory(closing);
                string agentTool = head + "\"message\":{\"content\":[{\"type\":\"tool_use\",\"name\":\"Agent\"}],\"stop_reason\":\"tool_use\"},\"type\":\"assistant\"}\n";
                string result = head + "\"type\":\"user\",\"message\":{\"content\":[{\"type\":\"tool_result\"}]}}\n", prompt = head + "\"type\":\"user\",\"message\":{}}\n";
                string end = head + "\"message\":{\"stop_reason\":\"end_turn\"},\"type\":\"assistant\"}\n";
                string wake = head + "\"message\":{\"role\":\"user\",\"content\":\"" + new string('n', 900) + "\"},\"origin\":{\"kind\":\"task-notification\"},\"type\":\"user\"}\n";
                Func<int, int> until = want => { int got = 0; for (int i = 0; i < 80 && got != want; i++) { Thread.Sleep(50); int g = agents.Poll(now += 400); if (g != 0) got = g; } return got; };
                agents.Alive = () => true;
                File.AppendAllText(team, prompt);
                Check(wait() == Agents.Started, "a task that will use helpers starts");
                File.AppendAllText(team, agentTool);
                File.WriteAllText(Path.Combine(sub, "agent-a1.meta.json"), "{\"agentType\":\"general-purpose\",\"description\":\"x\"}");
                File.WriteAllText(Path.Combine(sub, "agent-a1.jsonl"), "{\"isSidechain\":true,\"type\":\"user\"}\n");
                File.WriteAllText(Path.Combine(sub, "agent-a2.meta.json"), "{\"agentType\":\"general-purpose\",\"description\":\"y\"}");
                File.WriteAllText(Path.Combine(sub, "agent-a2.jsonl"), "{\"isSidechain\":true,\"type\":\"user\"}\n");
                Directory.CreateDirectory(Path.Combine(sub, "workflows", "wf_t"));
                File.WriteAllText(Path.Combine(sub, "workflows", "wf_t", "journal.jsonl"), "{\"type\":\"started\"}\n");
                File.AppendAllText(team, result);
                File.AppendAllText(team, end);
                Check(until(Agents.Handed) == Agents.Handed && agents.Busy && agents.Helpers == 3, "its turn ends while three helpers work on: handed over, not finished (" + agents.Helpers + ")");
                // A helper's own transcript, however much is written to it, is never read and ends nothing.
                File.AppendAllText(Path.Combine(sub, "agent-a1.jsonl"), "{\"isSidechain\":false,\"message\":{\"stop_reason\":\"end_turn\"},\"type\":\"assistant\"}\n" + head + "\"isApiErrorMessage\":true}\n");
                Thread.Sleep(300);
                Check(agents.Poll(now += 4000) == 0 && agents.Busy, "what a helper writes in its own file neither ends nor fails the task");
                File.WriteAllText(Path.Combine(sub, "agent-a1.meta.json"), "{\"agentType\":\"general-purpose\",\"description\":\"x\",\"finished\":true}");
                Check(until(Agents.Progress) == Agents.Progress && agents.Busy && agents.Helpers == 2, "one helper finishes: progress, two left");
                // The session wakes to hear it, and ends that turn: still at work, no start, no finish.
                File.AppendAllText(team, wake); File.AppendAllText(team, end);
                int heard = 0; for (int i = 0; i < 30; i++) { Thread.Sleep(50); int g = agents.Poll(now += 400); if (g != 0) heard = g; }
                Check(heard == 0 && agents.Busy, "the session hears from a helper and ends its turn: nothing new, still at work (" + heard + ")");
                File.AppendAllText(team, prompt);
                Thread.Sleep(300);
                Check(agents.Poll(now += 400) == 0 && agents.Busy, "a new prompt while helpers work starts nothing new");
                File.AppendAllText(team, head + "\"type\":\"user\",\"message\":{\"role\":\"user\",\"content\":[{\"type\":\"text\",\"text\":\"[Request interrupted by user]\"}]}}\n");
                Check(until(Agents.Stopped) == Agents.Stopped && agents.Busy, "Esc stops the session's own turn; the helpers work on");
                File.WriteAllText(Path.Combine(sub, "agent-a2.meta.json"), "{\"agentType\":\"general-purpose\",\"description\":\"y\",\"finished\":true}");
                Check(until(Agents.Progress) == Agents.Progress && agents.Helpers == 1, "the second helper finishes: the workflow is left");
                File.WriteAllText(Path.Combine(closing, "wf_t.json"), "{\"status\":\"completed\"}");
                Thread.Sleep(100);
                Check(agents.Poll(now += 4000) == 0 && agents.Busy && agents.Helpers == 0, "the workflow closes: all done, waiting for the session's closing words");
                File.AppendAllText(team, wake); File.AppendAllText(team, end);
                Check(until(Agents.Finished) == Agents.Finished && agents.WithHelpers && !agents.Busy, "the closing turn ends: finished, once, with the helpers");
                heard = 0; for (int i = 0; i < 20; i++) { Thread.Sleep(50); int g = agents.Poll(now += 400); if (g != 0) heard = g; }
                Check(heard == 0, "and nothing after it");
                // No closing words (the session was busy elsewhere or said nothing): finished after a wait, and a late word stays silent.
                File.AppendAllText(team, prompt);
                Check(wait() == Agents.Started, "another task with a helper");
                File.AppendAllText(team, agentTool);
                File.WriteAllText(Path.Combine(sub, "agent-b1.meta.json"), "{\"agentType\":\"general-purpose\"}");
                File.WriteAllText(Path.Combine(sub, "agent-b1.jsonl"), "{}\n");
                File.AppendAllText(team, result); File.AppendAllText(team, end);
                Check(until(Agents.Handed) == Agents.Handed && agents.Helpers == 1, "handed over again");
                File.WriteAllText(Path.Combine(sub, "agent-b1.meta.json"), "{\"agentType\":\"general-purpose\",\"finished\":true}");
                Thread.Sleep(100);
                Check(agents.Poll(now += 4000) == 0 && agents.Busy, "the last helper is done: she waits a little for the closing words");
                agents.Poll(now += 30000);
                Check(agents.Poll(now += 30000) == Agents.Finished && agents.WithHelpers && !agents.Busy, "none come: finished all the same");
                File.AppendAllText(team, wake); File.AppendAllText(team, end);
                heard = 0; for (int i = 0; i < 30; i++) { Thread.Sleep(50); int g = agents.Poll(now += 400); if (g != 0) heard = g; }
                Check(heard == 0 && !agents.Busy, "closing words that come late are not celebrated a second time (" + heard + ")");
                // A helper that goes silent (killed, or Claude Code closed) is given up without a celebration.
                agents.Poll(now += 11 * 60000);
                File.AppendAllText(team, prompt);
                Check(wait() == Agents.Started, "a task whose helper will die");
                File.AppendAllText(team, agentTool);
                File.WriteAllText(Path.Combine(sub, "agent-c1.meta.json"), "{\"agentType\":\"general-purpose\"}");
                File.WriteAllText(Path.Combine(sub, "agent-c1.jsonl"), "{}\n");
                File.AppendAllText(team, result); File.AppendAllText(team, end);
                Check(until(Agents.Handed) == Agents.Handed, "handed over a third time");
                File.AppendAllText(Path.Combine(sub, "agent-c1.jsonl"), "{}\n");
                agents.Poll(now += 4000);
                agents.Poll(now += 7 * 60000);
                Check(agents.Busy, "seven quiet minutes: she still waits for it");
                heard = agents.Poll(now += 4 * 60000);
                Check(heard == 0 && !agents.Busy, "over ten minutes of silence: given up, and not celebrated (" + heard + ")");
                // A plain task that used a helper in the foreground ends as before, a moment later.
                File.AppendAllText(team, prompt);
                Check(wait() == Agents.Started, "a task with a helper in the foreground");
                File.AppendAllText(team, agentTool);
                File.WriteAllText(Path.Combine(sub, "agent-d1.meta.json"), "{\"agentType\":\"general-purpose\",\"finished\":true}");
                File.WriteAllText(Path.Combine(sub, "agent-d1.jsonl"), "{}\n");
                File.AppendAllText(team, result); File.AppendAllText(team, end);
                Check(until(Agents.Finished) == Agents.Finished && !agents.WithHelpers && !agents.Busy, "its helper is done when the turn ends: an ordinary finish");
            }
            // Helpers already at work when she is started: she joins them silently. Deep files are never opened.
            string late = Path.Combine(claude, "late.jsonl"), lateSub = Path.Combine(claude, "late", "subagents");
            Directory.CreateDirectory(lateSub);
            File.WriteAllText(late, "{\"parentUuid\":null,\"isSidechain\":false,\"type\":\"user\",\"message\":{}}\n");
            File.WriteAllText(Path.Combine(lateSub, "agent-e1.meta.json"), "{\"agentType\":\"general-purpose\"}");
            File.WriteAllText(Path.Combine(lateSub, "agent-e1.jsonl"), "{\"parentUuid\":\"x\",\"isSidechain\":false,\"type\":\"user\",\"message\":{}}\n");
            using (var agents = new Agents()) {
                Check(agents.Busy && agents.Poll(1000) == 0 && agents.Busy, "helpers already at work when she starts: she joins them without a word");
                File.AppendAllText(Path.Combine(lateSub, "agent-e1.jsonl"), "{\"parentUuid\":\"x\",\"isSidechain\":false,\"type\":\"user\",\"message\":{}}\n");
                Thread.Sleep(300);
                Check(agents.Poll(30000) == 0, "a helper's own file starts nothing, however it looks");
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
