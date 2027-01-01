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
///   AzusaTest.exe fade clip clip height out.png      the end of one clip fading into the beginning of another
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

        // The same thing twice: only what was really pasted before, whatever came in between.
        now += 5000; press(C, ClipWatch.Ctrl); now += 50; seq++; watch.Look(now); watch.Take(now);
        now += 2000; press(V, ClipWatch.Ctrl); Check(!watch.Take(now).Again, "the first paste is not a repeat");
        now += 2000; press(V, ClipWatch.Ctrl); Check(watch.Take(now).Again, "the second one is");
        now += 2000; press(C, ClipWatch.Ctrl); now += 50; seq++; watch.Look(now); now += 60000; watch.Take(now);
        press(V, ClipWatch.Ctrl); Check(!watch.Take(now).Again, "a new copy that was never told of is new all the same");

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

    /// <summary>How the player is, and the two keys: against a match and a keyboard made up here.</summary>
    static void LeagueState() {
        var got = new System.Collections.Generic.List<int>();
        var pressed = new System.Collections.Generic.HashSet<int>();
        long t = 100000; bool front = true;
        FakeLeague game = null; Rift rift = null; GameKeys keys = null;
        Action begin = () => {
            game = new FakeLeague { Time = 700, Stated = true };
            keys = new GameKeys(pressed.Contains, () => front, () => t, false);
            rift = new Rift(got.Add, game.Fetch, () => game.Running, false, keys);
            for (int i = 0; i < 3; i++) { t += 1000; rift.Poll(); }
            got.Clear();
        };
        Action look = () => { t += 1000; keys.Look(); rift.Poll(); };
        Action<int> tap = key => { pressed.Add(key); keys.Look(); pressed.Remove(key); keys.Look(); };

        begin();
        Check(rift.InGame && rift.FlashKey == GameKeys.D && got.Count == 0, "Flash is on the first key, and joining a match tells nothing");
        tap(GameKeys.D); t += 3000; game.Kill("Foe", "Azu", null); game.Dead = true; look();
        Check(got.Count == 1 && got[0] == Happenings.DiedFlashed && rift.Dead, "dead four seconds after Flash: that is the joke");
        got.Clear(); game.Dead = false; look();
        Check(got.Count == 1 && got[0] == Happenings.Revived && !rift.Dead, "alive again is news");
        got.Clear(); tap(GameKeys.D); t += 2000; game.Kill("Foe", "Azu", null); look();
        Check(got.Count == 1 && got[0] == Happenings.Died, "the key pressed again within four minutes was not Flash: it could not be ready");
        got.Clear(); t += 5 * 60000; tap(GameKeys.D); t += 7000; game.Kill("Foe", "Azu", null); look();
        Check(got.Count == 1 && got[0] == Happenings.DiedFunny, "seven seconds after Flash is an ordinary death: the third one");
        got.Clear(); t += 5 * 60000; game.Kill("Foe", "Azu", null); look(); game.Kill("Foe", "Azu", null); look(); got.Clear();
        tap(GameKeys.D); t += 1000; game.Kill("Foe", "Azu", null); look();
        Check(got.Count == 1 && got[0] == Happenings.DiedFlashed, "the sixth death right after Flash: Flash wins");
        got.Clear(); t += 5 * 60000; front = false; tap(GameKeys.D); front = true; t += 1000; game.Kill("Foe", "Azu", null); look();
        Check(got.Count == 1 && got[0] == Happenings.Died, "the key typed into another program is not Flash");
        got.Clear(); t += 5 * 60000; pressed.Add(0x11); tap(GameKeys.D); pressed.Remove(0x11); t += 1000; game.Kill("Foe", "Azu", null); look();
        Check(got.Count == 1 && got[0] == Happenings.Died, "with Ctrl it is another command");
        // The key hammered once more after dying is no Flash: the game's clock says when the death was. (Counted as the joke before.)
        got.Clear(); t += 5 * 60000; game.Kill("Foe", "Azu", null); game.Clock = game.Time + 1; t += 700; tap(GameKeys.D); t += 300; rift.Poll();
        Check(got.Count == 1 && (got[0] == Happenings.Died || got[0] == Happenings.DiedFunny), "the Flash key pressed after the death is not the joke");
        got.Clear(); game.Clock = -1; t += 1000; tap(GameKeys.D); t += 2000; game.Kill("Foe", "Azu", null); look();
        Check(got.Count == 1 && got[0] == Happenings.DiedFlashed, "and that press does not shut out the real Flash a moment later");
        begin(); game.Raw = true; look(); got.Clear();
        Check(rift.FlashKey == GameKeys.D, "Flash is known in every language of the game");

        begin(); game.SpellOne = "Ghost"; look(); got.Clear();
        Check(rift.FlashKey == 0, "a player without Flash has no Flash key");
        tap(GameKeys.D); tap(GameKeys.F); t += 1000; game.Kill("Foe", "Azu", null); look();
        Check(got.Count == 1 && got[0] == Happenings.Died, "and dies an ordinary death");
        begin(); game.SpellOne = "Ignite"; game.SpellTwo = "Flash"; look(); got.Clear();
        tap(GameKeys.D); t += 1000; Check(rift.FlashKey == GameKeys.F, "Flash as the second spell is on F");
        tap(GameKeys.F); t += 2000; game.Kill("Foe", "Azu", null); look();
        Check(got.Count == 1 && got[0] == Happenings.DiedFlashed, "and counts from there");
        begin(); rift.FlashChoice = GameKeys.F; look(); got.Clear();
        tap(GameKeys.F); t += 2000; game.Kill("Foe", "Azu", null); look();
        Check(got.Count == 1 && got[0] == Happenings.DiedFlashed, "the user's own choice of the key is the one that counts");

        // The key for home.
        begin();
        tap(GameKeys.B); look();
        Check(got.Count == 1 && got[0] == Happenings.Recall, "the key for home, alive: she hears of it");
        got.Clear(); t += 5000; tap(GameKeys.B); look();
        Check(got.Count == 0, "pressed again within half a minute it is the same way home");
        t += 40000; game.Dead = true; look(); got.Clear(); tap(GameKeys.B); look();
        Check(got.Count == 0, "a dead player goes nowhere");
        game.Dead = false; look(); got.Clear(); t += 40000; front = false; tap(GameKeys.B); front = true; look();
        Check(got.Count == 0, "the letter typed elsewhere is no way home");
        pressed.Add(GameKeys.B); for (int i = 0; i < 40; i++) keys.Look(); look(); pressed.Remove(GameKeys.B); keys.Look();
        Check(got.Count == 1 && got[0] == Happenings.Recall, "a key held down is one press");

        // Health: filled up at the base, a heal, slow healing; and a close call.
        begin(); game.Health = .3; look(); got.Clear();
        foreach (double h in new[] { .45, .6, .75, .92 }) { game.Health = h; look(); }
        Check(got.Count == 1 && got[0] == Happenings.Healed, "health that climbs evenly from low to full: the base");
        got.Clear(); t += 5 * 60000; game.Health = .3; look(); game.Health = .95; look(); look(); look();
        Check(got.Count == 0, "one jump to full is a heal, not the base");
        t += 5 * 60000; game.Health = .3; look();
        for (double h = .3; h < 1; h += .03) { game.Health = h; look(); }
        Check(got.Count == 0, "slow healing is not the base either");
        t += 5 * 60000; game.Health = .3; look(); tap(GameKeys.B); look(); got.Clear();
        foreach (double h in new[] { .38, .46, .54, .62, .70, .78, .86, .94 }) { game.Health = h; look(); }
        Check(got.Count == 1 && got[0] == Happenings.Healed, "after the key for home a slower climb is enough");
        // Every way home that fills health up has its potion, however the health climbs: this failed when only an even climb from under 60 counted.
        got.Clear(); t += 60000; game.Health = .7; look(); tap(GameKeys.B); look(); got.Clear();
        foreach (double h in new[] { .7, .7, .74, .76, .95 }) { game.Health = h; look(); }
        Check(got.Count == 1 && got[0] == Happenings.Healed, "home with seven tenths, and a climb in fits and starts: the potion all the same");
        got.Clear(); foreach (double h in new[] { .5, .97 }) { game.Health = h; look(); }
        Check(got.Count == 0, "one way home has one potion");
        t += 60000; game.Health = .95; look(); tap(GameKeys.B); look(); got.Clear(); game.Health = 1; look(); look();
        Check(got.Count == 0, "home with full health: nothing to drink to");
        t += 5 * 60000; game.Health = .8; look(); tap(GameKeys.B); look(); got.Clear(); game.Health = .95; look(); look();
        Check(got.Count == 0, "a heal two seconds after the key is not the base: nobody is home that fast");
        got.Clear(); t += 5 * 60000; game.Health = .5; game.Dead = true; look(); game.Dead = false; game.Health = .2; look(); got.Clear();
        foreach (double h in new[] { .4, .6, .8, 1 }) { game.Health = h; look(); }
        Check(got.Count == 0, "full health right after coming back to life is not news");
        t += 5 * 60000; game.Health = .5; look(); got.Clear(); game.Health = .1;
        for (int i = 0; i < 12; i++) look();
        Check(got.Count == 1 && got[0] == Happenings.Survived, "almost dead and still alive eight seconds later: told once");
        got.Clear(); game.Health = .6; look(); game.Health = .12; look(); game.Health = .3;
        for (int i = 0; i < 12; i++) look();
        Check(got.Count == 1 && got[0] == Happenings.Survived, "... also when health was a little better by then (never told before)");
        got.Clear(); game.Health = .6; look(); game.Health = .12; look(); game.Health = .3; look(); look(); game.Dead = true; look(); game.Dead = false; game.Health = 1;
        for (int i = 0; i < 12; i++) look();
        Check(!got.Contains(Happenings.Survived), "and never for somebody who died in those seconds");
        // Dying as the last of the team: the death is told, not only the wipe. (She did not fall at all.)
        got.Clear(); t += 5 * 60000; game.Kill("Foe", "Azu", null); game.Add("Ace", "\"Acer\":\"Foe\",\"AcingTeam\":\"CHAOS\""); look();
        Check(got.Count == 1 && (got[0] == Happenings.Died || got[0] == Happenings.DiedFunny), "the player's death that completes the wipe is the player's death");

        // Items, levels, minions; and pages that are not served.
        begin(); game.Items.Add(new[] { 1001, 300 }); look();
        Check(got.Count == 0, "a small thing bought is not a finished item");
        game.Items.Add(new[] { 3031, 3400 }); look();
        Check(got.Count == 1 && got[0] == Happenings.Item, "a finished item is");
        got.Clear(); look(); Check(got.Count == 0, "and is told once");
        game.Level = 5; look(); game.Level = 6; look();
        Check(got.Count == 1 && got[0] == Happenings.Level && rift.ReachedLevel == 6, "level six");
        got.Clear(); game.Level = 7; look(); game.Creeps = 49; look(); game.Creeps = 52; look();
        Check(got.Count == 1 && got[0] == Happenings.Farm, "fifty minions");
        got.Clear();
        game = new FakeLeague { Time = 700 }; game.Items.Add(new[] { 3031, 3400 });
        var late = new FakeLeague { Time = 700, Stated = true, Deaths = 2, Level = 9, Creeps = 120 }; late.Items.Add(new[] { 3031, 3400 });
        rift = new Rift(got.Add, late.Fetch, () => late.Running, false);
        for (int i = 0; i < 3; i++) rift.Poll();
        Check(got.Count == 0, "what the player already has when she joins is not news");
        late.Kill("Foe", "Azu", null); rift.Poll();
        Check(got.Count == 1 && got[0] == Happenings.DiedFunny, "the third death of the match is the third, though she saw only this one");
        got.Clear();
        rift = new Rift(got.Add, game.Fetch, () => game.Running, false);
        for (int i = 0; i < 3; i++) rift.Poll();
        game.Kill("Foe", "Azu", null); rift.Poll(); game.Kill("Azu", "Foe", null); rift.Poll();
        Check(got.Count == 2 && got[0] == Happenings.Died && got[1] == Happenings.Killed && !rift.Dead && rift.Health == -1, "a game that says nothing about the player still tells of deaths and kills");
        got.Clear();
        game.Add("Multikill", "\"KillerName\":\"Azu\",\"KillStreak\":3"); rift.Poll();
        Check(got.Count == 1 && got[0] == Happenings.Streak, "three in a row is the big one");

        // Nothing but these two files asks about keys, and this one about no key but the two and the three that change their meaning.
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        foreach (string file in Directory.GetFiles(Path.Combine(dir, "src"), "*.cs")) {
            string name = Path.GetFileName(file), text = File.ReadAllText(file);
            if (name == "Tests.cs") continue;
            bool asks = text.IndexOf("GetAsyncKeyState", StringComparison.Ordinal) >= 0 || text.IndexOf("SetWindowsHookEx", StringComparison.Ordinal) >= 0;
            // Ambient and Native ask the same function about the mouse buttons (1, 2 and 4), never about a key.
            Check(!asks || name == "GameKeys.cs" || name == "ClipWatch.cs" || name == "Ambient.cs" || name == "Native.cs", name + " must not look at the keyboard");
            if (name != "GameKeys.cs") continue;
            Check(text.IndexOf("SetWindowsHookEx", StringComparison.Ordinal) < 0, "the two keys are asked about, not listened for");
            int at = 0, asked = 0;
            while ((at = text.IndexOf("down(", at, StringComparison.Ordinal)) >= 0) {
                string what = text.Substring(at + 5, text.IndexOf(')', at) - at - 5); at++; asked++;
                Check(what == "flash" || what == "B" || what == "0x11" || what == "0x12" || what == "0x10", "GameKeys asks about a key it should not: " + what);
            }
            Check(asked == 5, "GameKeys asks about five keys (" + asked + ")");
        }
        Say("the player's state and the two keys ok");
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
        Check(got.Count == 1 && got[0] == Happenings.Double, "a kill and its double kill in one second are one thing, the bigger one");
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
        LeagueState();
        // The answer itself: from this computer, of a sensible size, and never from where it points to.
        int asked = 0;
        Func<string, string> served = answer => {
            var server = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0); server.Start();
            int port = ((System.Net.IPEndPoint)server.LocalEndpoint).Port;
            var talk = new Thread(() => {
                try {
                    while (true) using (var one = server.AcceptTcpClient()) using (var line = one.GetStream()) {
                        asked++; line.Read(new byte[4096], 0, 4096);
                        byte[] head = System.Text.Encoding.UTF8.GetBytes(answer.Replace("{port}", port.ToString())); line.Write(head, 0, head.Length);
                        if (answer.IndexOf("99999999", StringComparison.Ordinal) >= 0) { var much = new byte[65536]; for (int i = 0; i < 1500; i++) line.Write(much, 0, much.Length); }
                    }
                } catch (IOException) { } catch (System.Net.Sockets.SocketException) { } catch (InvalidOperationException) { }
            }) { IsBackground = true };
            talk.Start();
            try {
                Check(Rift.Listeners(port).Contains(Process.GetCurrentProcess().Id), "whose port it is is known");
                return Rift.Fetch("http://127.0.0.1:" + port + "/list");
            } catch (IOException) { return null; } catch (System.Net.WebException) { return null; } finally { server.Stop(); }
        };
        Check(served("HTTP/1.1 200 OK\r\nContent-Length: 8\r\nConnection: close\r\n\r\n{\"a\":1}\n") == "{\"a\":1}\n", "an ordinary answer is read");
        asked = 0;
        Check(served("HTTP/1.1 302 Found\r\nLocation: http://127.0.0.1:{port}/elsewhere\r\nContent-Length: 0\r\nConnection: close\r\n\r\n") == null && asked == 1, "an answer that points elsewhere is not followed");
        Check(served("HTTP/1.1 200 OK\r\nContent-Length: 99999999\r\nConnection: close\r\n\r\n") == null, "an answer without end is cut off");
        Say("league ok");
    }

    static bool listing;        // "moods": every failed check is listed, instead of stopping at the first
    static void Check(bool pass, string what) { if (pass) return; if (listing) { Say("FAILED: " + what); Environment.ExitCode = 1; } else throw new Exception("FAILED: " + what); }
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

    static Clip Open(int k) { return new Clip(Path.Combine(dir, "assets", Act.Source(k).ToString("00") + ".az"), Path.Combine(dir, "layout.txt")); }       // a short movement opens the file it is a piece of

    public static bool Run(string[] args) {
        try {
            switch (args[0]) {
                case "test": Clips(); Margins(); Pieces(); Blending(); Moods(); Answers(); Stories(); Words(); Pulls(); Helpers(); Things(); Copying(); League(); SettingsFile(); HeldNews(); Tongues(); Decoder(); Say("ALL OK"); break;
                case "part":        // AzusaTest.exe part 1..4 : the same checks in four independent parts, to be run side by side
                    if (args[1] == "1") { Clips(); Margins(); Pieces(); Blending(); }
                    else if (args[1] == "2") Moods();
                    else if (args[1] == "3") { Answers(); Stories(); Words(); }
                    else { Pulls(); Helpers(); Things(); Copying(); League(); SettingsFile(); HeldNews(); Tongues(); Decoder(); }
                    Say("PART " + args[1] + " OK"); break;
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
                case "moods": listing = true; Moods(); Answers(); Stories(); Words(); break;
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
                    int k = int.Parse(args[1]);
                    using (Clip c = Open(k)) {
                        var frames = new int[12];
                        for (int i = 0; i < 12; i++) frames[i] = i * (c.Count - 1) / 11;
                        if (k > Act.Files) { var played = Act.Played(k, c.Count, 1); for (int i = 0; i < 12; i++) frames[i] = played[i * (played.Count - 1) / 11]; }      // a short movement: once through, as it is played
                        Render(c.Id, frames, int.Parse(args[2]), args[3]);
                    }
                    break;
                }
                case "fade": Fade(int.Parse(args[1]), int.Parse(args[2]), int.Parse(args[3]), args[4]); break;      // AzusaTest.exe fade clip clip height out.png : how the end of one clip passes into the beginning of the other, on white and on dark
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
            for (int k = 1; k <= Act.Files; k++)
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
            for (int k = 1; k <= Act.Files; k++)
                using (Clip clip = Open(k))
                    foreach (int width in new[] { 133, 150, 188, 190 })
                        for (int f = 0; f < clip.Count; f += Math.Max(1, clip.Count / 12)) {
                            Frame frame = clip.Read(f, width, width * 3 / 2, small);
                            Check(frame.W > 10 && frame.H > 30 && frame.X >= 0 && frame.X + frame.W <= width, "clip " + k + " frame " + f + " at width " + width);
                        }
        int total = 0; double ms = 0; int decoded = 0;
        using (var scratch = new Scratch())
            for (int k = 1; k <= Act.Files; k++)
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
        Say(Act.Files + " clips, " + total + " frames indexed, " + decoded + " decoded at 376x564, " + (ms / decoded).ToString("0.0") + " ms per frame");
    }

    /// <summary>The short movements are what the table says: inside their files, without the frames that are left out, held for as long as asked.</summary>
    /// <summary>How far her window may hang over the edge of the screen is a promise about the pictures: measured here in the pictures themselves.</summary>
    static void Margins() {
        const int every = 5;
        var sides = new double[Act.Files + 1][]; var tops = new double[Act.Files + 1]; var counts = new int[Act.Files + 1];
        using (var small = new Scratch())
            for (int k = 1; k <= Act.Files; k++)
                using (Clip clip = Open(k)) {
                    counts[k] = clip.Count; sides[k] = new double[clip.Count / every + 1]; tops[k] = 1;
                    for (int f = 0; f < clip.Count; f += every) {
                        Frame frame = clip.Read(f, 188, 282, small);
                        int left = frame.W, right = -1, first = frame.H;
                        for (int y = 0; y < frame.H; y++) for (int x = 0; x < frame.W; x++) if (frame.Pixels[(y * frame.W + x) * 4 + 3] > 60) { if (x < left) left = x; if (x > right) right = x; if (y < first) first = y; }
                        sides[k][f / every] = Math.Min(frame.X + left, 188 - 1 - frame.X - right) / 188.0; tops[k] = Math.Min(tops[k], (frame.Y + first) / 282.0);
                    }
                }
        for (int k = 1; k <= Act.Count; k++) {
            int file = Act.Source(k), first, end, over = 0; Act.Range(k, counts[file], out first, out end);
            double loose = Act.IsWalk(k) || k == Act.Drag ? .06 : .015, least = 1;       // led or carried she swings her arms, and is on her way
            for (int i = (first + every - 1) / every; i * every < end; i++) { least = Math.Min(least, sides[file][i]); if (sides[file][i] < Azusa.Room(k) - loose) over++; }
            Check(over <= 2, Act.Names[k] + " (" + k + "): at the edge of the screen a part of her would be cut off: room " + Azusa.Room(k) + ", in the picture " + least.ToString("0.000") + ", " + over + " looks");
            Check(tops[file] >= Azusa.TopRoom - .005, Act.Names[k] + " (" + k + "): her head would be cut off at the top: " + tops[file].ToString("0.000"));
        }
        // ... and not less than it could be, or she stops short of the edge again.
        var flying = (double[])sides[Act.Drag].Clone(); Array.Sort(flying);
        double usual = flying[flying.Length / 2];
        Check(usual - Azusa.SideRoom < .05 && usual - Azusa.SideRoom > -.05, "flying, she herself meets the edge of the screen: beside her is " + usual.ToString("0.000") + " of the window");
    }

    static void Pieces() {
        Check(Act.Names.Length == Act.Count + 1 && Act.Demure == Act.Count, "every clip and every short movement has a name, and Act.Count counts them all");
        var names = new System.Collections.Generic.HashSet<string>();
        for (int k = 1; k <= Act.Count; k++) Check(names.Add(Act.Names[k]) && Act.Names[k].Length > 0, "a name of its own: " + k);
        int[][] lifted = { new[] { Act.Idle, 236, 284 }, new[] { Act.Fight, 36, 60 }, new[] { Act.Fight, 88, 126 }, new[] { Act.Fight, 184, 206 },       // the skirt lifts here
            new[] { Act.Sit, 19, 199 }, new[] { Act.Bored, 64, 87 } };       // ... and here the hem slides up with a raised leg
        double shortest = double.MaxValue, longest = 0;
        for (int k = 1; k <= Act.Count; k++) {
            int source = Act.Source(k), first, end, from, to, count;
            using (Clip c = Open(k)) { count = c.Count; Check(c.Id == source, "it is played from its file: " + k); }
            string n = Act.Names[k] + " (" + k + "): ";
            if (k <= Act.Files) { Check(source == k && (Act.Linger(k) == 0 || k == Act.Scold), n + "a file is played from itself"); continue; }
            Act.Range(k, count, out first, out end);
            Check(source >= 1 && source <= Act.Files && first >= 0 && first < end && end <= count, n + "lies inside its file");
            bool swings = Act.Swing(k, count, out from, out to);
            Check(swings == Act.CanHold(k) && (!swings || (from >= first && to < end && to - from >= 5)), n + "swings inside itself");
            Check(swings || Act.Linger(k) == 0, n + "only what can be held lingers");
            Check(!Act.IsWalk(k) && !Act.Loop(k, count, out from, out to) && Act.Unheld(k) == 0, n + "neither walks nor repeats from the start");
            var once = Act.Played(k, count, 1);
            Check(once[0] == first && once[once.Count - 1] == end - 1, n + "is shown from its first frame to its last");
            for (int i = 1; i < once.Count; i++) Check(once[i] > once[i - 1] && (once[i] == once[i - 1] + 1 || !swings), n + "forward, and cut only where it is not held");
            foreach (int f in once) foreach (int[] part in lifted) Check(source != part[0] || f < part[1] || f > part[2], n + "none of the frames that are left out (" + f + ")");
            // Held: as long as asked and no longer than it takes to play on to the end, one frame at a time.
            int alone = Act.Shown(k, count) * 1000 / Clip.Fps;
            Check(alone >= Act.Linger(k) && alone >= 700, n + "lasts " + alone + " ms by itself");
            shortest = Math.Min(shortest, alone); longest = Math.Max(longest, alone);
            foreach (int ms in new[] { 3000, 20000, 60000 }) {
                var held = Act.Played(k, count, ms);
                if (!swings) { Check(held.Count == once.Count, n + "cannot be held: once through"); continue; }
                int least = Math.Max(ms, once.Count * 1000 / Clip.Fps);
                Check(held.Count * 1000 / Clip.Fps >= least - 42 && held.Count * 1000 / Clip.Fps <= least + once.Count * 1000 / Clip.Fps, n + "held for " + ms + " ms it lasts that long and then ends");
                for (int i = 1; i < held.Count; i++) Check(Math.Abs(held[i] - held[i - 1]) == 1, n + "held without a jump");
                Check(held[held.Count - 1] == end - 1, n + "after the hold it plays on to its end");
            }
            Check(Player.Key(k, first) == Player.Key(source, first) && Player.Key(k, first) != Player.Key(source, first + 1), n + "shares its frames with its file: none is decoded or kept twice");
        }
        // The clips that are files can be held as well, for as long as a story wants.
        foreach (int k in new[] { Act.Sit, Act.Read, Act.Work, Act.Watch, Act.Dance, Act.Quiet, Act.Folded, Act.Sorrow, Act.Thrilled }) {
            int count; using (Clip c = Open(k)) count = c.Count;
            int ms = Act.Shown(k, count, 60000) * 1000 / Clip.Fps;
            Check(Act.CanHold(k) && ms >= 59900 && ms <= 72000, Act.Names[k] + " held for a minute lasts a minute and its own end (" + ms + " ms)");
        }
        Check(!Act.CanHold(Act.Curious) && !Act.CanHold(Act.Glad) && !Act.CanHold(Act.Hair), "a clip without a part that repeats is not held");
        // She does not smile before bad news or anger.
        {
            int first, end; Act.Range(Act.Error, 240, out first, out end); int second; Act.Range(Act.Scold, 240, out second, out end);
            Check(first == 48 && second == 104 && end == 147, "sorry or cross, she does not begin with a smile, nor end with one");
            int ms = Act.Shown(Act.Scold, 240) * 1000 / Clip.Fps; Check(ms >= 3000 && ms <= 5000, "she protests for a few seconds (" + ms + " ms)");
        }
        // Standing begins in the same pose wherever it begins.
        using (Clip c = Open(Act.Idle)) using (var scratch = new Scratch()) {
            Frame still = c.Read(0, 376, 564, scratch);
            Check(Act.StandFrom.Length >= 3 && Act.StandFrom[0] == 0, "standing has several beginnings");
            foreach (int f in Act.StandFrom) {
                Frame other = c.Read(f, 376, 564, scratch);
                Check(f < c.Count && Math.Abs(other.Top - still.Top) <= 4 && Math.Abs(other.HeadX - still.HeadX) <= 5 && Math.Abs(other.X - still.X) <= 9 && Math.Abs(other.X + other.W - still.X - still.W) <= 9,
                    "standing from frame " + f + " begins where standing from 0 does (" + (other.Top - still.Top) + ", " + (other.HeadX - still.HeadX) + ", " + (other.X - still.X) + ", " + (other.X + other.W - still.X - still.W) + ")");
            }
        }
        Say("short movements ok: " + (Act.Count - Act.Files) + ", " + shortest.ToString("0") + " to " + longest.ToString("0") + " ms");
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
        var mind = new Mind(new Random(42)) { OwnLife = false };      // single events are checked without her own life in between: see OwnLives for that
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
        string[] banned = { "love you", "in love", "kiss", "sexy", "hot", "body", "date", "darling", "babe", "touch", "naughty", "cuddle", "bed with", "mmph", "fit inside", "bouncy" };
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
                string shown = string.Format(line.Replace("{name}", new string('N', Tongue.LongestName)), 12);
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
        // Not twice running, and with eight lines not within five. A small set keeps two lines to choose from, so it has no fixed round.
        var dice = new Random(7);
        foreach (string key in Lines.Keys) {
            string[] set = Lines.All(key);
            if (set.Length < 2 || key.IndexOf('.') >= 0) continue;
            Lines.Forget();
            var said = new System.Collections.Generic.List<string>();
            int bar = set.Length == 2 || set.Length == 3 ? 1 : set.Length * 2 / 3;
            for (int i = 0; i < 300; i++) {
                string line = Lines.Pick(key, dice);
                for (int back = 1; back <= bar && back <= said.Count; back++) Check(said[said.Count - back] != line, "not said again so soon: " + key);
                said.Add(line);
            }
            var all = new System.Collections.Generic.HashSet<string>(said);
            Check(all.Count == set.Length, "every line of " + key + " gets its turn");
            if (set.Length == 3) {
                bool round = true;
                for (int i = 3; i < said.Count; i++) round &= said[i] == said[i - 3];
                Check(!round, "three lines do not run in a fixed round: " + key);
            }
        }
        Lines.Forget();
        bool toned;
        string first, second;
        bool usual = Lines.AlwaysToned; Lines.AlwaysToned = true;          // otherwise a plain hello may come in between
        try { first = Lines.Pick("back", "lonely", dice, out toned); second = Lines.Pick("back", "lonely", dice, out toned); } finally { Lines.AlwaysToned = usual; }
        Check(toned && first != second, "the lines in a tone do not repeat either");
        Lines.Forget();
        // Every answer to a tap has its words.
        foreach (int answer in new[] { Act.Heart, Act.Dance, Act.Pat, Act.Shy, Act.Joke, Act.Laugh, Act.Butterfly, Act.Curious, Act.Greet, Act.Scold,
            Act.Warm, Act.Pleased, Act.Bashful, Act.Pout, Act.Huff, Act.Chuckle, Act.Giggle, Act.Contented, Act.Wink, Act.Glance, Act.Aside, Act.PatBrief, Act.DanceBrief, Act.GreetBrief })
            for (int n = 1; n <= 3; n++) Check(Lines.Pick(Azusa.TapLine(n, answer, false), dice) != null, "a tap answered with " + Act.Names[answer] + " has words");
        Check(Azusa.TapLine(9, Act.Error, true) == "annoyed" && Azusa.TapLine(2, Act.Dance, false) == "heart_dance" && Azusa.TapLine(1, Act.Idle, false) == null, "protest, the dance after a heart, and nothing for nothing");
        Lines.Forget();
        // A feeling keeps its own voice. Cross, nothing friendly is mixed in; and no set in a tone is a single sentence said over and over.
        foreach (string key in Lines.Keys) {
            if (key.IndexOf('.') >= 0) { Check(Lines.All(key).Length >= 2, "more than one line in every tone: " + key); continue; }
            if (Array.IndexOf(new System.Collections.Generic.List<string>(Lines.Keys).ToArray(), key + ".cross") < 0) continue;
            string[] own = Lines.All(key + ".cross");
            for (int i = 0; i < 60; i++) {
                string line = Lines.Pick(key, "cross", dice, out toned);
                Check(toned && Array.IndexOf(own, line) >= 0 && line.IndexOf('\u266A') < 0 && line.IndexOf("Yay", StringComparison.Ordinal) < 0 && line.IndexOf("Great", StringComparison.Ordinal) < 0, "cross, she says only what a cross one would: " + key + " \"" + line + "\"");
            }
        }
        for (int i = 0; i < 60; i++) Check(Array.IndexOf(Lines.All("music.bored"), Lines.Pick("music", "bored", dice, out toned)) >= 0, "bored, she does not ask for a dance");
        for (int i = 0; i < 60; i++) Check(Array.IndexOf(Lines.All("shot.bored"), Lines.Pick("shot", "bored", dice, out toned)) >= 0, "bored, she only glances at a screenshot: nothing about her hair");
        foreach (string key in new[] { "slipped", "boing", "landed", "zigzag", "liftoff", "arrived" }) {
            Check(Lines.Has(key + ".gentle"), "the gentle ones have their own words for the hand: " + key);
            foreach (string line in Lines.All(key + ".gentle")) Check(line.IndexOf("Hmph", StringComparison.OrdinalIgnoreCase) < 0, "and do not scold: " + line);
        }
        Lines.Forget();
        // The word while she is cross follows the reason the panel gives.
        Check(Azusa.SulkLine("cross.own") == "sulk_own" && Azusa.SulkLine("cross.taps") == "sulk", "cross by herself she says it is nobody's doing; pestered, she does not");
        {
            var noon = new[] { new DateTime(2026, 1, 5, 14, 0, 0) };
            foreach (string moment in new[] { "dull_book", "daydream" }) {
                Mind pestered = NewMind(Mind.Dynamic, noon);
                pestered.Come(moment);
                for (int i = 0; i < 6; i++) pestered.Advance(60, Mind.Doing.Present);
                for (int i = 0; i < 4; i++) pestered.Feel(Mind.Ev.TooMany);
                Check(pestered.Feeling == Mind.Band.Cross && Azusa.SulkLine(pestered.WhyKey) == "sulk", "pestered during a moment of another kind, she does not call it nobody's doing (" + moment + ": " + pestered.WhyKey + ")");
            }
        }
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
        // Music begins once, not after every breath in it.
        int begun = 0; long tick = 1000;
        Check(ear.SongBegins(true, tick), "music begins");
        for (int song = 0; song < 20; song++) { for (int i = 0; i < 60; i++) if (ear.SongBegins(true, tick += 450)) begun++; for (int i = 0; i < 8; i++) if (ear.SongBegins(false, tick += 450)) begun++; }
        Check(begun == 0, "a few seconds between two songs are no new beginning");
        Check(!ear.SongBegins(true, tick += 3600000), "an hour in which she did not listen (paused) is no silence: the music went on");
        for (int i = 0; i < 80; i++) if (ear.SongBegins(false, tick += 450)) begun++;
        Check(begun == 0 && !ear.SongBegins(true, tick += 3600000), "nor does it add to a short silence before it");
        for (int i = 0; i < 140; i++) if (ear.SongBegins(false, tick += 450)) begun++;
        Check(begun == 0 && ear.SongBegins(true, tick += 450), "after a minute of silence it begins anew");
        for (int i = 0; i < 140; i++) ear.SongBegins(false, tick += 450);
        Check(ear.SongBegins(true, tick += 3600000), "and music that began while she did not listen, after such a silence, is new");
        // How long the user has worked: a stretch she did not look at counts as a pause.
        var worked = new Ambient(); worked.PretendVideo(false, false);
        long hour = 1000; for (int i = 0; i < 1200; i++) worked.Sample(hour += 500, 100, false);
        Check(worked.WorkMinutes(hour) == 9 || worked.WorkMinutes(hour) == 10, "ten minutes of work");
        worked.Sample(hour += 8 * 3600000L, 100, false);
        Check(worked.WorkMinutes(hour) == 0, "after a night asleep nobody has worked for eight hours");
        for (int i = 0; i < 240; i++) worked.Sample(hour += 500, (uint)(i * 500), false);
        worked.Sample(hour += 500, 0, false);
        Check(worked.WorkMinutes(hour) == 2, "two minutes of reading are no pause");
        Say("words ok: " + keys + " keys, " + lines + " lines");
    }

    /// <summary>The two languages of the windows, and the name the user gives her.</summary>
    static void Tongues() {
        using (var paper = new Bitmap(8, 8)) using (Graphics ruler = Graphics.FromImage(paper)) Tongues(ruler);
    }
    static void Tongues(Graphics ruler) {
        Func<string, bool> arabic = text => { foreach (char c in text) if (c >= '\u0600' && c <= '\u06FF') return true; return false; };
        // Every label the program can show has its English.
        var shown = new System.Collections.Generic.List<string>();
        shown.AddRange(Mind.LevelNames); shown.AddRange(Mind.Personalities); shown.AddRange(Mind.Doing.Names); shown.AddRange(Mind.Band.Names); shown.AddRange(Mind.Family.Names); shown.AddRange(Mind.Ev.Names);
        foreach (string name in Mind.Shade.Names) if (name != null) shown.Add(name);
        foreach (Mind.Moment m in Mind.Moments) shown.Add(m.Name);
        for (int k = 1; k <= Act.Count; k++) shown.Add(Act.Names[k]);
        foreach (Scene s in Scenes.All) shown.Add(s.Arabic);
        using (var tiny = new Font("Segoe UI", 11.5f, FontStyle.Regular, GraphicsUnit.Pixel)) {
            Tongue.English = true;
            try { foreach (Mind.Moment m in Mind.Moments) Check(ruler.MeasureString(Tongue.Cap(m.Name) + " \u00B7 annoyance +12 \u00B7 59 min ago", tiny).Width <= 392, "a moment fits the panel in English: " + m.Name); }
            finally { Tongue.English = false; }
        }
        foreach (string text in shown) Check(Tongue.Knows(text), "there is English for \"" + text + "\"");
        foreach (var pair in Tongue.Words) Check(pair.Value.Length > 0 && (pair.Key == pair.Value || !arabic(pair.Value)) && pair.Key.Trim() == pair.Key && pair.Value.Trim() == pair.Value, "a clean entry: " + pair.Key);
        // And so has every Arabic text in the source, where the source is at hand.
        string source = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "src"); int found = 0;
        if (Directory.Exists(source))
            foreach (string file in Directory.GetFiles(source, "*.cs")) {
                string only = Path.GetFileName(file);
                if (only == "Tongue.cs" || only == "Tests.cs" || only == "Trial.cs") continue;
                foreach (string line in File.ReadAllLines(file)) {
                    if (line.TrimStart().StartsWith("//", StringComparison.Ordinal) || line.IndexOf("Tongue.English ?", StringComparison.Ordinal) >= 0 || line.IndexOf("Named(\"|", StringComparison.Ordinal) >= 0) continue;      // both languages stand there, or a list checked above
                    foreach (System.Text.RegularExpressions.Match hit in System.Text.RegularExpressions.Regex.Matches(line, "\"((?:[^\"\\\\]|\\\\.)*)\"")) {
                        string text = hit.Groups[1].Value;
                        if (!arabic(text) || text.IndexOf('|') >= 0) continue;
                        found++; Check(Tongue.Knows(text), "there is English for this text in " + only + ": " + text);
                    }
                }
            }
        // The panel's sentences in English: no Arabic is left in them, they fit, and Arabic comes back unchanged.
        var rnd = new Random(5); var time = new[] { new DateTime(2026, 3, 2, 9, 0, 0) };
        string before = null;
        try {
            for (int k = 0; k < Mind.Personalities.Length; k++) {
                Mind m = NewMind(k, time);
                for (int i = 0; i < 3000; i++) {
                    if (rnd.Next(4) == 0) m.Feel(rnd.Next(Mind.Ev.Names.Length)); else m.Advance(rnd.Next(1, 900), rnd.Next(Mind.Doing.Names.Length));
                    time[0] = time[0].AddSeconds(rnd.Next(1, 900));
                    Tongue.English = false; before = m.Why() + m.Help() + m.EnergyNote() + MoodPanel.Word(m, false, false);
                    Tongue.English = true;
                    foreach (string text in new[] { m.Why(), m.Help(), m.EnergyNote(), MoodPanel.Word(m, true, false), MoodPanel.Word(m, false, true), m.CauseCount > 0 ? m.CauseText(0) : "-", Mind.Together(i) })
                        Check(!string.IsNullOrEmpty(text) && !arabic(text) && text.Length <= 64, "English, and short enough: " + text);
                    // ... and it fits the panel as it is drawn (Ui.cs: 392 wide, the energy note 286).
                    Action<string, float, bool, float> fits = (text, size, bold, room) => {
                        using (var font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
                            Check(ruler.MeasureString(text, font).Width <= room, "fits the panel: " + text + " (" + ruler.MeasureString(text, font).Width + ")");
                    };
                    fits(Tongue.T("\u0644\u0645\u0627\u0630\u0627:") + " " + m.Why(), 12.5f, false, 392);
                    fits(Tongue.T("\u0645\u0627 \u064A\u0633\u0627\u0639\u062F\u0647\u0627:") + " " + m.Help(), 12.5f, false, 392);
                    fits("She feels: " + MoodPanel.Word(m, false, false), 15, true, 392);
                    fits(MoodPanel.Word(m, true, false), 25, true, 380);
                    fits(m.EnergyNote(), 11.5f, false, 286);
                    if (m.CauseCount > 0) fits(m.CauseText(0), 11.5f, false, 392);
                    Tongue.English = false; Check(before == m.Why() + m.Help() + m.EnergyNote() + MoodPanel.Word(m, false, false), "the Arabic is as it was");
                }
            }
            // The name.
            Check(Tongue.Name == Tongue.Arabic && !Tongue.Renamed, "she comes with a name");
            Tongue.Call("  Mimi\r\n\u202E "); Check(Tongue.Name == "Mimi" && Tongue.Renamed, "a name is one clean line");
            string hello = "\u0623\u0647\u0644\u0627\u064B\u060C \u0623\u0646\u0627 \u0623\u0632\u0648\u0633\u0627";
            Check(Tongue.T(hello).EndsWith(" Mimi", StringComparison.Ordinal), "her name in Arabic texts"); Tongue.English = true;
            Check(Tongue.T(hello) == "Hi, I'm Mimi", "her name in English texts");
            foreach (var pair in Tongue.Words) if (pair.Value.IndexOf("Azusa.exe", StringComparison.Ordinal) >= 0) Check(Tongue.T(pair.Key).IndexOf("Azusa.exe", StringComparison.Ordinal) >= 0 && Tongue.T(pair.Key).StartsWith("Mimi ", StringComparison.Ordinal), "a file keeps its name");
            Tongue.Call(new string('x', 80)); Check(Tongue.Name.Length == Tongue.LongestName, "a long name is cut");
            Tongue.Call(new string('x', 19) + "\U0001F338\U0001F338"); Check(Tongue.Name.Length == 19, "never inside a letter");
            Tongue.Call(" \t "); Check(!Tongue.Renamed && Tongue.Name == "Azusa", "nothing is no name"); Tongue.Call("Azusa"); Check(!Tongue.Renamed, "her own name is not a new one");
            foreach (string key in new[] { "meet", "renamed" }) foreach (string line in Lines.All(key)) Check(line.IndexOf("{name}", StringComparison.Ordinal) >= 0, "she says her name: " + line);
            // What the installer asked for is taken over once; a choice made before stays; an older user keeps the Arabic windows.
            string root = Path.Combine(Path.GetTempPath(), "azusa-tongue-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
            try {
                string file = Path.Combine(root, "settings.txt"), left = Path.Combine(root, "setup.txt");
                File.WriteAllText(file, "days=3\r\n"); Tongue.English = true; Tongue.Load(new Settings(file), root);
                Check(!Tongue.English && !Tongue.Renamed, "somebody who had her before: Arabic, as it was");
                File.WriteAllText(left, "language=en\r\nclaude=1\r\nname=\u0645\u0631\u064A\u0645\r\n", new System.Text.UTF8Encoding(true)); Tongue.Load(new Settings(file) { Frozen = true }, root);
                Check(Tongue.English && Tongue.Name == "\u0645\u0631\u064A\u0645" && File.Exists(left), "a look that writes nothing leaves the installer's note");
                Tongue.Load(new Settings(file), root);
                Check(Tongue.English && !File.Exists(left) && File.ReadAllText(file).IndexOf("days=3", StringComparison.Ordinal) >= 0, "taken over, and the note is gone");
                Check(new Settings(file).Text("claude", "") == "1", "with it the box for the notice from Claude Code");
                Tongue.English = false; Tongue.Call(null); Tongue.Load(new Settings(file), root);
                Check(Tongue.English && Tongue.Name == "\u0645\u0631\u064A\u0645", "and kept");
            } finally { try { Directory.Delete(root, true); } catch (IOException) { } }
        } finally { Tongue.English = false; Tongue.Call(null); }
        Say("languages ok: " + shown.Count + " labels and " + found + " texts in the source");
    }

    /// <summary>The low looks she has on her feet.</summary>
    static bool LowUpright(int clip) { return (clip >= Act.Breath && clip <= Act.Downcast) || clip == Act.Folded || clip == Act.Sorrow; }

    static int Frames(int clip) {
        using (Clip c = Open(clip == Scenes.Walk ? Act.WalkRight : clip)) { return Act.Shown(clip == Scenes.Walk ? Act.WalkRight : clip, c.Count); }
    }

    /// <summary>The table of answers: every cell, by feeling and temperament, and that clip and words go by the feeling she had before the event.</summary>
    static void Answers() {
        var time = new[] { new DateTime(2026, 1, 5, 14, 0, 0) };
        int[] party = { Act.Thrilled, Act.Celebrate, Act.Dance, Act.Victory, Act.Laugh, Act.Joke, Act.Butterfly, Act.Heart };
        int cells = 0;
        string[] state = { "happy", "calm", "sad", "tired", "cross", "lonely", "bored", "excited" };
        int[] side = { Mind.Side.Good, Mind.Side.Calm, Mind.Side.Low, Mind.Side.Worn, Mind.Side.Cross, Mind.Side.Low, Mind.Side.Worn, Mind.Side.Good };
        int[] band = { Mind.Band.Happy, Mind.Band.Calm, Mind.Band.Sad, Mind.Band.Tired, Mind.Band.Cross, Mind.Band.Lonely, Mind.Band.Bored, Mind.Band.Excited };
        Action<Mind, int> feel = (m, i) => {
            m.Settle(); m.Put(Mind.Bond, 40);
            if (i == 0) { for (int joy = 55; joy < 90 && m.Feeling != Mind.Band.Happy; joy++) m.Put(Mind.Joy, joy); } else if (i == 2) m.Put(Mind.Joy, 14); else if (i == 3) m.Put(Mind.Energy, 96); else if (i == 4) m.Put(Mind.Irk, 90);
            else if (i == 5) m.Put(Mind.Company, 95); else if (i == 6) m.Put(Mind.Boredom, 90); else if (i == 7) m.Put(Mind.Joy, 88);
        };
        for (int on = 0; on < Mind.On.Count; on++)
            for (int col = 0; col < Mind.Side.Count; col++)
                foreach (bool gentle in new[] { false, true }) {
                    int[] pool = Mind.Pool(on, col, gentle); cells++;
                    string n = "answer to " + Mind.On.English[on] + ", " + Mind.Side.English[col] + ": ";
                    Check(pool.Length > 0 || (on == Mind.On.Music && col == Mind.Side.Cross), n + "there is one (a word only to music when cross)");
                    foreach (int k in pool) {
                        Check(k >= 1 && k <= Act.Count && k != Act.Stare && k != Act.Perch && k != Act.Idle, n + "a clip that answers");
                        if (col >= Mind.Side.Low) Check(Array.IndexOf(party, k) < 0, n + "no party when she is low, worn out or cross (" + Act.Names[k] + ")");
                        Check(k != Act.Shy && k != Act.Bashful && k != Act.Demure, n + "the shy clip answers the long press alone");
                        if (gentle && col == Mind.Side.Cross) Check(k != Act.Scold && k != Act.Pout && k != Act.Huff && k != Act.Folded && k != Act.Away, n + "the gentle ones never scold");
                        if (on == Mind.On.Two || on == Mind.On.Three || on == Mind.On.One) Check(k == Act.Error || Azusa.TapLine(on == Mind.On.Two ? 2 : on == Mind.On.Three ? 3 : 1, k, false) != null, n + "has its words (" + Act.Names[k] + ")");
                    }
                }
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            bool gentle = k == Mind.Timid || k == Mind.Caring;
            for (int i = 0; i < state.Length; i++) {
                Mind m = NewMind(k, time);
                feel(m, i);
                Check(m.Feeling == band[i] && m.Taking == side[i], "the checks put her where they mean to: " + state[i] + " (personality " + k + ", " + Mind.Band.English[m.Feeling] + ")");
                string tone = m.Tone;
                for (int on = 0; on < Mind.On.Count; on++) {
                    int[] pool = Mind.Pool(on, side[i], gentle); int last = 0;
                    for (int n = 0; n < 12; n++) {
                        feel(m, i);
                        long now = (on * 12 + n) * 60000L; int a;
                        bool table = true;
                        switch (on) {
                            case Mind.On.Done: a = m.TaskEvent(Agents.Finished, 1, now); break;
                            case Mind.On.Failed: a = m.TaskEvent(Agents.Failed, 1, now); break;
                            case Mind.On.Two: a = m.Tap(2, Zone.Body, now); break;
                            case Mind.On.Three: table = !m.TooMuch(3); a = m.Tap(3, Zone.Body, now); break;
                            case Mind.On.One: table = side[i] >= Mind.Side.Low || (side[i] == Mind.Side.Good && k != Mind.Timid); a = m.Tap(1, Zone.Body, now); break;       // calm it goes by her temperament
                            case Mind.On.Stroke: a = m.Stroke(now); break;
                            case Mind.On.Back: a = m.Welcome(now); break;
                            default: a = m.Answer(on, now); break;
                        }
                        string what = Mind.On.English[on] + " while " + state[i] + " (personality " + k + ", " + Act.Names[a] + ")";
                        Check(m.AnswerTone == tone, "the words go by the feeling she had before: " + what);
                        if (table) Check(pool.Length == 0 ? a == Act.Idle : Array.IndexOf(pool, a) >= 0, "the answer is one of its cell: " + what);
                        if (table && pool.Length > 1) Check(a != last, "of two answers not the same twice running: " + what);
                        Check((m.Then != 0) == ((on == Mind.On.Stroke && side[i] >= Mind.Side.Low && side[i] != Mind.Side.Worn) || (on == Mind.On.Back && side[i] == Mind.Side.Cross)), "a second half only where there is one: " + what);
                        last = a; m.Record(a, now);
                    }
                }
            }
        }
        // Two taps: a heart, and the dance only on top of one (its words say "because you came back").
        foreach (int i in new[] { 0, 1 }) {
            Mind m = NewMind(Mind.Dynamic, time); feel(m, i);
            int one = m.Tap(2, Zone.Body, 0); feel(m, i); m.Record(one, 0); int two = m.Tap(2, Zone.Body, 60000);
            Check(one == Act.Heart && two == Act.Dance, "in good spirits two taps are a heart, and right after a heart the dance (" + state[i] + ")");
        }
        for (int k = Act.Files + 1; k <= Act.Count; k++)
            Check(Act.Source(k) != Act.Work && Act.Source(k) != Act.Watch, "the film of her work and the film she watches with run on without a cut: no short movement jumps to another of their frames (" + Act.Names[k] + ")");
        for (int col = 0; col < Mind.Side.Count; col++) {
            foreach (int k in Mind.Looks(col)) {
                Check((k > Act.Files && k < Act.CoffeeQuiet) || LowUpright(k) || k == Act.Contented || k == Act.Giggle || k == Act.Quiet || (k == Act.Drowsy && col == Mind.Side.Worn), "between two stories only short movements, or standing without a smile");
                if (col == Mind.Side.Low || col == Mind.Side.Cross) Check(Array.IndexOf(new[] { Act.Contented, Act.Giggle, Act.Perch, Act.Tilt, Act.Aside, Act.Warm, Act.Pleased, Act.Bashful, Act.PatBrief, Act.Wink, Act.Chuckle, Act.GladBrief, Act.DanceBrief, Act.GreetBrief }, k) < 0, "and none that smiles when she is low or cross: " + Act.Names[k]);
            }
        }
        for (int f = 0; f < Mind.Band.Names.Length; f++) for (int col = 0; col < Mind.Side.Count; col++) foreach (int k in Mind.LooksOf(f, col)) {
            Check((k > Act.Files && k < Act.CoffeeQuiet) || LowUpright(k) || k == Act.Contented || k == Act.Giggle || (k == Act.Thrilled && f == Mind.Band.Excited) || k == Act.Quiet || (k == Act.Longing && f == Mind.Band.Lonely) || (k == Act.Drowsy && col == Mind.Side.Worn), "each feeling's own looks are short movements, or one of the quiet ones");
            if (f == Mind.Band.Bored || f == Mind.Band.Lonely || f == Mind.Band.Sad) Check(Array.IndexOf(new[] { Act.Aside, Act.Puzzled, Act.Hair, Act.Sigh, Act.Glance, Act.Stare, Act.Tearful, Act.Quiet, Act.Longing, Act.Breath, Act.Dull, Act.Downcast, Act.Sorrow }, k) >= 0, "and none that smiles when she is bored, lonely or sad: " + k);
        }
        foreach (int k in new[] { Mind.Timid, Mind.Caring }) {
            Mind g = NewMind(k, time); g.Put(Mind.Irk, 90);
            for (int i = 0; i < 20; i++) { int seen = g.Glimpse(i * 60000L); Check(g.Feeling == Mind.Band.Cross && seen != Act.Pout && seen != Act.Huff && seen != Act.Folded, "cross, the gentle ones look away and do not glare (personality " + k + ")"); }
        }
        Say("answers ok: " + cells + " cells");
    }

    /// <summary>The stories she tells by herself: the catalogue keeps its rules, and the choice follows her feeling without repeating itself.</summary>
    static void Stories() {
        int[] allowed = { Act.Bored, Act.Coffee, Act.Butterfly, Act.Sit, Act.Curious, Act.Dance, Act.Joke, Act.Read, Act.Mirror, Act.Glad, Act.Heart, Act.Laugh, Act.Work, Act.Victory, Act.Cheer, Scenes.Walk,
            Act.Glance, Act.Hair, Act.Tilt, Act.Pleased, Act.Warm, Act.Startled, Act.Bashful, Act.Wink, Act.Aside, Act.Chuckle, Act.CuriousBrief, Act.DanceBrief, Act.PatBrief, Act.GladBrief, Act.GreetBrief,
            Act.Sulk, Act.Pout, Act.Away, Act.Puzzled, Act.Tearful, Act.Sigh, Act.Stare, Act.Perch, Act.CoffeeQuiet, Act.ReadQuiet, Act.ReadAmused, Act.Quiet, Act.Longing, Act.Drowsy,
            Act.Breath, Act.Huff, Act.Dull, Act.Downcast, Act.Folded, Act.Sorrow, Act.Contented, Act.Giggle, Act.Demure, Act.Thrilled, Act.EmptyHand, Act.Tense };
        int[] stool = { Act.Bored, Act.Tearful, Act.Sigh, Act.Stare };
        // Merry by themselves, or smiling: none of them in a story for a low feeling. (Written out here again: the list in Scenes is what is being checked.)
        int[] merry = { Act.Contented, Act.Giggle, Act.Demure, Act.Thrilled, Act.EmptyHand, Act.Tense, Act.Joke, Act.Dance, Act.Glad, Act.Heart, Act.Laugh, Act.Victory, Act.Cheer, Act.Butterfly, Act.Wink, Act.Chuckle, Act.GladBrief, Act.DanceBrief, Act.GreetBrief, Act.Pleased, Act.Mirror, Act.Coffee, Act.Read, Act.ReadAmused, Act.Curious, Act.Sit, Act.Perch, Act.Tilt };
        var perFamily = new int[Mind.Family.Count]; var open = new int[Mind.Family.Count];
        var names = new System.Collections.Generic.HashSet<string>();
        var titles = new System.Collections.Generic.HashSet<string>(); var spoken = new System.Collections.Generic.HashSet<string>();
        var length = new System.Collections.Generic.Dictionary<int, int>();
        foreach (int k in allowed) length[k] = Frames(k);
        length[Act.Think] = Frames(Act.Think);
        foreach (Scene s in Scenes.All) {
            string n = "story " + s.Name + ": ";
            Check(names.Add(s.Name) && s.Arabic.Length > 0 && titles.Add(s.Arabic), n + "has a name of its own");
            Check(s.Steps.Length >= 2 && s.Steps.Length <= 4, n + "two to four steps");
            int ms = 0, lines = 0, walks = 0; bool special = s.Only != 0 || s.Never != 0 || s.MinBond > 0 || s.MinEnergy > 0, down = s.Family == Mind.Family.Tired || s.Family == Mind.Family.Sulky || s.Family == Mind.Family.Blues;
            int seated = 0;
            for (int i = 0; i < s.Steps.Length; i++) {
                Step step = s.Steps[i]; int c = step.Clip; bool last = i == s.Steps.Length - 1;
                Check(Array.IndexOf(allowed, c) >= 0 || (c == Act.Think && s.Name == "focus_solve"), n + "only clips that mean nothing else (thinking, which also means that a task began, only over her hard problem)");
                if (step.HoldMs > 0) {
                    Check((Act.CanHold(c) && step.HoldMs <= Scenes.MaxHoldMs) && (c != Act.Perch || step.HoldMs <= 5000), n + "only what can be held is held, and not for too long");
                    using (Clip held = Open(c)) ms += Act.Shown(c, held.Count, step.HoldMs) * 1000 / Clip.Fps;
                } else ms += length[c] * 1000 / Clip.Fps;
                ms += last ? 0 : step.PauseMs;
                if (c == Act.Stare) seated++;
                Check(step.PauseMs >= 0 && step.PauseMs <= Scenes.MaxPauseMs, n + "short pauses");
                Check(i == 0 || s.Steps[i - 1].Clip != c, n + "no clip twice in a row");
                if (c == Scenes.Walk) walks++;
                if (Scenes.Rest(c) > 0 && !Scenes.Common(c)) special = true;
                if (step.Line != null) {
                    lines++; spoken.Add(step.Line);
                    Check((step.Line.StartsWith("self_") || step.Line == "sulk") && Lines.Pick(step.Line, new Random(1)) != null, n + "its line exists and is a line of her own: " + step.Line);
                }
                if (c == Act.Sit) Check(last, n + "sitting down is how a story ends");
                if (Array.IndexOf(stool, c) >= 0) Check(last || step.PauseMs >= 1500 || Array.IndexOf(stool, s.Steps[i + 1].Clip) >= 0, n + "after the stool she stands a moment, or stays on it");
                if (c == Act.Perch) Check(last || step.PauseMs >= 1500, n + "down from the ledge she stands a moment");
                if (c == Act.Away && !last) Check(s.Steps[i + 1].Clip != Act.Pout, n + "turned away and pouting are two halves of one clip: they do not meet in this order");
                if (c == Act.Laugh) Check(i > 0 && s.Steps[i - 1].Clip == Act.Joke, n + "she laughs only at her own joke");
                if (c == Act.Glad || c == Act.GladBrief) Check(i > 0, n + "open arms never come first");
                if (c == Act.Mirror && !last) Check(Array.IndexOf(new[] { Act.Joke, Act.Glad, Act.Heart, Act.Wink }, s.Steps[i + 1].Clip) >= 0, n + "after the mirror comes something glad");
                if (c == Act.Heart) Check(s.MinBond >= 20, n + "a heart out of nowhere only for a friend");
                if (c == Act.Work) Check(s.Only == 1 << Mind.Diligent && last, n + "only the diligent one sits down to work by herself, and last");
                if (Array.IndexOf(stool, c) >= 0) Check(!s.Suits(Mind.Band.Happy) && !s.Suits(Mind.Band.Excited), n + "nobody droops on a stool while she is happy or excited");
                if (LowUpright(c)) Check(!s.Suits(Mind.Band.Happy) && !s.Suits(Mind.Band.Excited) && (last || step.PauseMs == 0), n + "the low looks on her feet are for low hours, and no smile follows them");
                if (c == Act.Pout || c == Act.Huff || c == Act.Folded) Check((s.Never & 1 << Mind.Timid) != 0 && (s.Never & 1 << Mind.Caring) != 0, n + "the gentle ones do not glare");
                if ((c == Act.Sulk || c == Act.Pout || c == Act.Huff || c == Act.Away) && !last) Check(step.PauseMs == 0, n + "no smile, standing, after an angry face");
                if (down) Check(Array.IndexOf(merry, c) < 0, n + "nothing merry when worn out, sulking or sad (" + (c > 0 ? Act.Names[c] : "") + ")");
                if (s.Family == Mind.Family.Playful || s.Family == Mind.Family.Spirits) Check(c != Act.Bored && c != Act.Stare && c != Act.Sigh && c != Act.Tearful && c != Act.Sulk && c != Act.Pout && c != Act.Away && !LowUpright(c), n + "no gloom in a merry story");
            }
            int most = down || seated > 0 ? Scenes.MaxLowMs : Scenes.MaxMs;       // a low story ends in a seat she stays in
            Check(ms <= most, n + "not longer than " + most / 1000 + " s (" + ms / 1000 + ")");
            Check(lines <= 1 && walks <= 1, n + "one line and one walk at most");
            perFamily[s.Family]++; if (!special) open[s.Family]++;
        }
        for (int f = 0; f < Mind.Family.Count; f++) Check(perFamily[f] >= 6 && open[f] >= 4, "every kind has six stories, four of them for everyone and any time: " + Mind.Family.English[f]);
        // A low story does not pass into the smile she stands with: she stays on her stool, or stands on without a smile.
        int lowEnds = 0;
        foreach (Scene s in Scenes.All) {
            if (s.Family != Mind.Family.Tired && s.Family != Mind.Family.Sulky && s.Family != Mind.Family.Blues) continue;
            int end = s.Steps[s.Steps.Length - 1].Clip; bool onStool = Array.IndexOf(stool, end) >= 0;
            foreach (int way in new[] { Act.Quiet, Act.Folded, Act.Sorrow }) foreach (bool stay in new[] { false, true }) {
                int then = Azusa.AfterLow(end, way, stay);
                Check((onStool && then == Act.Stare) || ((!onStool || end == Act.Stare) && (then == Act.Quiet || then == Act.Folded || then == Act.Sorrow)), "after the low story " + s.Name + " no smile and no jump onto the stool");
            }
            if (!onStool) lowEnds++;
        }
        Check(lowEnds >= 15, "and many of them end on her feet (" + lowEnds + ")");
        foreach (string key in Lines.Keys) if (key.StartsWith("self_") && key.IndexOf('.') < 0) Check(spoken.Contains(key), "every line of her own is said in some story: " + key);
        for (int band = 0; band < Mind.Band.Names.Length; band++) {
            int suits = 0, sad = 0; foreach (Scene s in Scenes.All) if (s.Suits(band) && s.Only == 0) { suits++; if ((Scenes.Low & 1 << band) != 0 && s.Family == Mind.Family.Affectionate) sad++; }
            Check(suits >= 30 && sad == 0, "there is enough to tell in every feeling, and the ones that need cheer are kept for later: " + Mind.Band.English[band]);
        }
        foreach (string key in Lines.Keys) if (key.StartsWith("self_")) Check(!Azusa.feltBy.ContainsKey(key), "her own pastime does not move her mood: " + key);

        var time = new[] { new DateTime(2026, 1, 5, 14, 0, 0) };
        // The same seed tells the same stories.
        Mind one = NewMind(0, time), two = NewMind(0, time);
        for (int i = 0; i < 50; i++) {
            long now = i * 40000L; int a = one.Plan(now, true), b = two.Plan(now, true);
            Check(a == b && a >= 0, "the choice is repeatable");
            one.Begin(a, now); two.Begin(b, now);
        }
        // What she feels decides which kind is likeliest; every kind can be reached.
        Func<int, Mind> fresh = k => NewMind(k, time);
        Mind m = fresh(0);
        Check(m.Leaning(0, true) == Mind.Family.Calm, "at rest: calm stories");
        m.Put(Mind.Joy, 80); Check(m.Leaning(0, true) == Mind.Family.Spirits, "in high spirits: the stories for that");
        m = fresh(0); m.Put(Mind.Joy, 65); Check(m.Leaning(0, true) == Mind.Family.Playful, "merry: playful stories");
        for (int k = 0; k < Mind.Personalities.Length; k++) { m = fresh(k); m.Put(Mind.Joy, 15); Check(m.Leaning(0, true) == Mind.Family.Blues, "sad: she keeps to herself (personality " + k + ")"); }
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
            for (int state = 0; state < 6; state++) {
                m = fresh(k);
                if (state == 1) m.Put(Mind.Joy, 80); else if (state == 2) m.Put(Mind.Boredom, 80); else if (state == 3) m.Put(Mind.Energy, 95); else if (state == 4) m.Put(Mind.Irk, 70); else if (state == 5) m.Put(Mind.Joy, 15);
                m.Put(Mind.Bond, state == 1 ? 70 : 20);
                int previous = -1, told = 0, shownLast = 0; var at = new long[Scenes.All.Length]; var free = new System.Collections.Generic.Dictionary<int, long>();
                var count = new int[Scenes.All.Length]; var kinds = new System.Collections.Generic.HashSet<int>();
                for (int i = 0; i < at.Length; i++) at[i] = long.MinValue / 2;
                for (int i = 0; i < 300; i++) {
                    long now = i * 37000L;
                    int leaning = m.Leaning(now, true), a = m.Plan(now, true);
                    Check((a < 0) == (leaning < 0), "she leans to nothing exactly when there is no story to tell");
                    if (a < 0) continue;
                    Scene s = Scenes.All[a];
                    Check(a != previous && now - at[a] >= Scenes.SoonestMs, "never the same story twice in a row, nor within a quarter of an hour");
                    Check(shownLast != s.Steps[0].Clip, "a story does not open with the clip that was just on (" + s.Name + ")");
                    if (state >= 3) foreach (Step step in s.Steps) Check(Array.IndexOf(merry, step.Clip) < 0, "worn out, cross or sad, nothing merry is told, whatever the kind (" + s.Name + ")");
                    Check(s.Suits(m.Feeling), "a story suits how she feels (" + s.Name + ")");
                    Check((s.Only == 0 || (s.Only & 1 << k) != 0) && (s.Never & 1 << k) == 0 && m.Get(Mind.Bond) >= s.MinBond, "a story suits who she is (" + s.Name + ", personality " + k + ")");
                    foreach (Step step in s.Steps) {
                        long until;
                        Check(Scenes.Common(step.Clip) || !free.TryGetValue(step.Clip, out until) || now >= until, "the special clips do not come round too often (" + s.Name + ")");
                        if (Scenes.Rest(step.Clip) > 0) free[step.Clip] = now + Scenes.Rest(step.Clip);
                    }
                    m.Begin(a, now); m.Told(a, now);
                    foreach (Step step in s.Steps) if (step.Clip > 0) { shownLast = step.Clip; m.Record(step.Clip, now, true); }
                    previous = a; at[a] = now; count[a]++; told++; kinds.Add(s.Family);
                }
                Check(told >= 60, "there is something to tell most of the time (personality " + k + ", state " + state + ": " + told + ")");
                if (state == 0) Check(kinds.Count >= 2, "a quiet afternoon is not all of one colour (personality " + k + ": " + kinds.Count + ")");
                if (state >= 3) Check(!kinds.Contains(Mind.Family.Playful) && !kinds.Contains(Mind.Family.Spirits) && !kinds.Contains(Mind.Family.Affectionate), "nothing merry while she is worn out, cross or sad (personality " + k + ", state " + state + ")");
                if (state == 5) Check(kinds.Contains(Mind.Family.Blues), "sad, she tells the quiet ones (personality " + k + ")");
            }
        // Two hours without a break, one story after another, with her own life going on: the targets of variety.
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            var clock = new[] { new DateTime(2026, 1, 5, 14, 0, 0) };
            m = new Mind(new Random(11 + k)); m.Clock = () => clock[0]; m.Select(k); m.Settle();
            var last = new System.Collections.Generic.Dictionary<int, long>(); int told = 0, soon = 0;
            for (long now = 0; now < 7200000; now += 38000) {
                int a = m.Plan(now, true);
                if (a >= 0) { long before; told++; if (last.TryGetValue(a, out before) && now - before < 600000) soon++; last[a] = now; m.Begin(a, now); m.Told(a, now); }
                clock[0] = clock[0].AddSeconds(38); m.Advance(38, Mind.Doing.Present);
            }
            Check(last.Count >= 22 && soon * 100 < told * 15, "two hours: many different stories, few of them soon again (personality " + k + ": " + last.Count + " of " + told + ", soon " + soon + ")");
        }
        // The favourites rest longer each time.
        Check(Scenes.Again(0, false) == Scenes.AgainMs && Scenes.Again(1, false) == Scenes.AgainMs && Scenes.Again(5, false) == 2 * Scenes.AgainMs && Scenes.Again(9, true) == 3 * Scenes.SoonestMs, "a story told often today rests longer");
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
        // The dance, her joy and their short forms all sway on the spot. In high spirits all four suit her: after one of them she
        // begins no other by herself for three minutes, neither as a look nor in a story; afterwards she does again.
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            m = fresh(k); m.Put(Mind.Joy, 80);
            Check(Array.Exists(Mind.LooksOf(m.Feeling, m.Taking), Mind.Sways), "in high spirits a look that sways is among her looks (personality " + k + ")");
            int early = 0, later = 0; long at = 1000000;
            m.Record(Act.GladBrief, at);
            for (long t = at + 4000; t < at + 15 * 60000; t += 4000) {
                bool rested = t >= at + Mind.SwayRestMs;
                int look = m.Glimpse(t), story = m.Plan(t, true); bool sway = Mind.Sways(look);
                if (story >= 0) foreach (Step step in Scenes.All[story].Steps) sway |= Mind.Sways(step.Clip);
                if (!rested) { if (sway) early++; m.Record(look, t); }         // what she really showed was no sway: the rest runs on
                else if (sway) later++;
            }
            Check(early == 0, "after swaying on the spot she does not sway again by herself for three minutes (personality " + k + ": " + early + ")");
            Check(later > 0, "and after that she does again (personality " + k + ")");
        }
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
        Check(Array.IndexOf(Mind.Pool(Mind.On.Done, Mind.Side.Calm, false), mind.TaskEvent(Agents.Finished, 1, 5)) >= 0 && mind.Get(Mind.Joy) > joy, "a finished task is celebrated");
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
        Check(m2.TaskEvent(Agents.Finished, 1, 0) == Act.Glad && Array.IndexOf(new[] { Act.Celebrate, Act.Cheer, Act.Victory, Act.Dance, Act.Thrilled }, m2.TaskEvent(Agents.Finished, 2, 0)) >= 0, "the success after a failure is relief; the next one a celebration again");
        for (int i = 0; i < 3; i++) { m2.Feel(Mind.Ev.Shaken); m2.Feel(Mind.Ev.TooMany); }
        Check(m2.TaskEvent(Agents.Started, 0, 0) == Act.Puzzled && Array.IndexOf(new[] { Act.Pleased, Act.Away }, m2.TaskEvent(Agents.Finished, 4, 0)) >= 0, "however cross, a start is thinking and a success is taken in quietly");
        m2 = NewMind(0, time);
        Check(m2.TaskEvent(Agents.Finished, 6, 0) == Act.Victory && m2.TaskEvent(Agents.Finished, 15, 0) == Act.Dance, "every third finished task is her victory dance; every fifth stays the dance");
        // A day of work together lifts her; a day with nothing does not; and working beside the user is not loneliness as long as there is a pat now and then.
        Mind busy = NewMind(0, time), idle = NewMind(0, time);
        bool lonely = false;
        for (int i = 0; i < 16; i++) {
            busy.TaskEvent(Agents.Finished, 1, 0); if (i % 2 == 1) busy.Feel(Mind.Ev.Stroke); busy.Advance(1800, Mind.Doing.Working); idle.Advance(1800, Mind.Doing.Present);
            if (busy.Feeling == Mind.Band.Lonely) lonely = true;
        }
        Check(busy.Get(Mind.Joy) > idle.Get(Mind.Joy) && !lonely, "a productive day leaves her happier than an empty one, and with a pat an hour she is never lonely (" + busy.Get(Mind.Joy) + " against " + idle.Get(Mind.Joy) + ", need " + busy.Get(Mind.Company) + ")");
        Mind empty = NewMind(0, time);
        for (int i = 0; i < 3; i++) empty.Advance(1800, Mind.Doing.Present);
        Check((empty.Feeling == Mind.Band.Bored || empty.Feeling == Mind.Band.Lonely) && empty.Best(false) == Mind.Family.Restless, "an hour and a half with nothing to do and no touch: bored or longing, and restless (" + Mind.Band.English[empty.Feeling] + ", " + Mind.Family.English[empty.Best(false)] + ", boredom " + empty.Get(Mind.Boredom) + ", need " + empty.Get(Mind.Company) + ")");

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
            d.Advance(120 * 60, Mind.Doing.Working); dil.Advance(120 * 60, Mind.Doing.Working); sl.Advance(85 * 60, Mind.Doing.Working);
            Check(d.Feeling == Mind.Band.Tired && d.WhyKey == "tired.load" && dil.Feeling != Mind.Band.Tired && sl.Feeling == Mind.Band.Tired,
                "two hours of work without a break tire her; the diligent one lasts longer, the sleepy one less");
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
            bool nagged = false; int failed = -100;
            for (int minute = 0; minute < 150; minute++) {
                w.Advance(60, Mind.Doing.Working);
                if (minute % 6 == 5) w.TaskEvent(minute == 41 || minute == 71 ? Agents.Failed : Agents.Finished, minute / 6 + 1, 0);
                int f = w.Feeling;
                if (minute == 41 || minute == 71) failed = minute;
                if (f == Mind.Band.Lonely || f == Mind.Band.Bored || ((f == Mind.Band.Cross || f == Mind.Band.Sad) && minute - failed > 10)) nagged = true;
            }
            Check(!nagged, Mind.Personalities[kind] + ": two and a half hours of work with two failures never make her lonely or bored, and sad or cross only for some minutes after a failure");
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
            quiet.Put(Mind.Bond, 40); int longs = -1;
            for (int i = 0; i < 180; i++) { quiet.Advance(60, i % 3 == 0 ? Mind.Doing.Reading : Mind.Doing.Present); if (longs < 0 && quiet.Get(Mind.Company) >= 65) longs = i; }
            Check(longs >= 55 && longs <= 110, "with the user there but never touching her the need grows slowly: longing after an hour or so (" + longs + " min)");
            // A small touch does not fill her up, a short absence is forgiven in a word, and a long one is made good by half.
            Func<int, int, int> after = (ev, away) => { Mind t = NewMind(0, time); t.Put(Mind.Bond, 40); if (away > 0) t.Advance(away * 60, Mind.Doing.Away); t.Put(Mind.Company, 40); t.Feel(ev); return t.Get(Mind.Company); };
            int pat = after(Mind.Ev.Stroke, 0), poke = after(Mind.Ev.Tap, 0), briefly = after(Mind.Ev.Back, 6), late = after(Mind.Ev.Back, 300);
            Check(pat == 34 && poke == 38 && briefly >= 36 && late <= 22, "a pat takes a part of her need, not all of it (pat " + pat + ", tap " + poke + ", back soon " + briefly + ", back late " + late + ")");
            for (int k = 0; k < Mind.Personalities.Length; k++) {
                Mind used = NewMind(k, time); used.Put(Mind.Bond, 40); int least = 100, most = 0;
                for (int i = 0; i < 480; i++) {
                    int h60 = i % 60; bool gone = h60 >= 50 && h60 < 55; used.Advance(60, gone ? Mind.Doing.Away : i / 60 % 2 == 1 ? Mind.Doing.Working : Mind.Doing.Present);
                    if (h60 == 10 || h60 == 11 || h60 == 45) used.Feel(Mind.Ev.Stroke); if (h60 == 30) used.Feel(Mind.Ev.Tap); if (h60 == 55) used.Feel(Mind.Ev.Back);
                    if (i >= 120) { least = Math.Min(least, used.Get(Mind.Company)); most = Math.Max(most, used.Get(Mind.Company)); }
                }
                Check(least >= 33 && most <= 62, "a day with some touches keeps her need in the middle, neither empty nor full (personality " + k + ": " + least + " to " + most + ")");
            }
            Func<int, int> glad = need => { Mind t = NewMind(0, time); t.Put(Mind.Company, need); int had = t.Get(Mind.Joy); t.Feel(Mind.Ev.Stroke); return t.Get(Mind.Joy) - had; };
            Check(glad(80) >= glad(35) + 4, "longing, she is far gladder of a pat (" + glad(80) + " against " + glad(35) + ")");
        }
        // ---- Calm has shades, and each has its explanation.
        {
            Mind c = NewMind(0, time);
            Check(c.Feeling == Mind.Band.Calm && c.Mild == Mind.Shade.Plain && c.Tone == null && c.WhyKey == "calm.plain", "at rest: plainly calm");
            c.Put(Mind.Energy, 55);
            Check(c.Mild == Mind.Shade.Drowsy && c.Tone == "sleepy" && c.WhyKey == "calm.drowsy", "energy half gone: calm but drowsy, and her words are sleepy");
            c.Settle(); c.Put(Mind.Company, 62);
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
            lonely2.Put(Mind.Bond, 30); lonely2.Advance(4 * 3600, Mind.Doing.Away);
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
        Check(m5.Welcome(0) == Act.Greet, "back after a moment: a wave");
        m5.Advance(4 * 3600, Mind.Doing.Away);
        Check(m5.Feeling == Mind.Band.Lonely && m5.Welcome(0) == Act.Glad && m5.Tone == "lonely", "after hours alone she misses the user and welcomes them with open arms");
        int before = m5.Get(Mind.Joy);
        m5.Feel(Mind.Ev.Back);
        Check(m5.Get(Mind.Joy) > before + 4 && m5.Feeling != Mind.Band.Lonely && m5.CauseAt(0).Ev == Mind.Ev.Back, "the return makes her happy, and is remembered as the reason");
        // Personalities differ on the same afternoon.
        Mind a1 = NewMind(Mind.Dynamic, time), a2 = NewMind(Mind.Moody, time), a3 = NewMind(Mind.Cheerful, time);
        foreach (Mind m in new[] { a1, a2, a3 }) for (int i = 0; i < 3; i++) m.Feel(Mind.Ev.TooMany);
        Check(a1.Feeling == Mind.Band.Cross && a2.Feeling == Mind.Band.Cross && a3.Feeling != Mind.Band.Cross, "pestered three times: cross, except the cheerful one");
        foreach (Mind m in new[] { a1, a2, a3 }) m.Advance(600, Mind.Doing.Present);
        Check(a1.Feeling != Mind.Band.Cross && a2.Feeling == Mind.Band.Cross, "ten minutes later only the moody one still holds it against you");
        Func<Mind, bool> crossly = m => Array.IndexOf(new[] { Act.Scold, Act.Pout, Act.Huff }, m.Tap(1, Zone.Body, 0)) >= 0;
        Check(crossly(a2) && !crossly(a1), "and answers a tap crossly");
        Mind shy = NewMind(Mind.Timid, time);
        shy.Put(Mind.Irk, 80);
        Check(Array.IndexOf(new[] { Act.Glance, Act.Aside }, shy.Tap(1, Zone.Body, 0)) >= 0 && shy.Tap(9, Zone.Body, 0) == Act.Error, "the timid one never scolds: she shrinks back");
        // The shy clip answers a long press alone: no tap and no stroke, wherever, whoever she is and however she feels.
        for (int who = 0; who < Mind.Personalities.Length; who++)
            foreach (int feeling in new[] { -1, Mind.Irk, Mind.Company, Mind.Joy })
                foreach (Zone where in Enum.GetValues(typeof(Zone))) {
                    Mind touched = NewMind(who, time); if (feeling >= 0) touched.Put(feeling, 85);
                    for (int n = 0; n < 24; n++) {
                        int by = n % 4 == 3 ? touched.Stroke(n * 30000L) : touched.Tap(n % 4 + 1, where, n * 30000L);
                        Check(by != Act.Shy && by != Act.Bashful && touched.Then != Act.Shy && touched.Then != Act.Bashful, "a touch is never answered with the shy clip (personality " + who + ", " + where + ")");
                    }
                }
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
        Check(m6.Feeling == Mind.Band.Excited && m6.Best(false) == Mind.Family.Spirits && m6.Tone == "up", "after three in a row: excited and in high spirits");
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
        Mind near = NewMind(0, time);
        for (int day = 0; day < 120; day++) { time[0] = time[0].AddDays(1); near.NewDay(1); near.Feel(Mind.Ev.Special); }
        Check(near.Get(Mind.Bond) == Mind.ByItself, "the days alone bring them close, but not all the way (" + near.Get(Mind.Bond) + ")");
        time[0] = time[0].AddDays(1); near.Stroke(1000000);
        Check(near.Get(Mind.Bond) == Mind.ByItself || near.Get(Mind.Bond) == Mind.ByItself + 1, "a touch still counts");
        for (int day = 0; day < 60; day++) { time[0] = time[0].AddDays(1); for (int i = 0; i < 12; i++) near.Stroke(2000000 + day * 86400000L + i * 1800000L); }
        Check(near.Get(Mind.Bond) >= 95, "the rest is earned by what is done with her (" + near.Get(Mind.Bond) + ")");
        near.Put(Mind.Bond, 90); time[0] = time[0].AddDays(1); near.NewDay(1);
        Check(near.Get(Mind.Bond) == 90, "and nothing of it is taken back");
        time[0] = new DateTime(2026, 1, 5, 14, 0, 0);
        // Kept between runs.
        Mind saved = NewMind(Mind.Moody, time);
        saved.Feel(Mind.Ev.TooMany); saved.Feel(Mind.Ev.TaskDone); saved.Advance(700, Mind.Doing.Present);
        string text = saved.Serialize();
        Mind other = NewMind(Mind.Moody, time);
        other.Restore(text); other.RestoreLife(saved.SerializeLife(0), 0);       // the feeling an event turned her to is kept with her own life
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
            Check(found && Array.IndexOf(new[] { "up", "low", "lonely", "sleepy", "bored", "cross", "gentle" }, key.Substring(dot + 1)) >= 0, "a line in a tone has its plain line: " + key);
        }
        bool toned;
        Check(Lines.Pick("back", "lonely", new Random(1), out toned) != null && toned && Lines.Pick("stroke", "lonely", new Random(1), out toned) != null && toned, "a lonely line, or failing that a low one");
        Check(Lines.Pick("speakers", "cross", new Random(1), out toned) != null && !toned && Lines.Pick("drive", null, new Random(1), out toned) != null, "no line in that tone: the plain one");
        Check(Mind.Ev.Names.Length == Mind.Ev.Count && Mind.Band.Names.Length == 8 && Mind.Family.Names.Length == Mind.Family.Count, "every event, feeling and leaning has its name");
        OwnLives();
        Say("mood ok");
    }

    /// <summary>One thing of an invented ordinary day: at this minute the user is there in this way, and this may happen.</summary>
    struct Hour { public int Minutes, Doing, Ev; }

    /// <summary>
    /// An ordinary day: work with a helper in the morning, lunch, more work and reading, a film in the evening, a few touches.
    /// Which is when is drawn from the seed; "Ev" is what happens at the end of a stretch (-1: nothing).
    /// </summary>
    static System.Collections.Generic.List<Hour> OrdinaryDay(int seed) {
        var chance = new Random(seed); var day = new System.Collections.Generic.List<Hour>();
        Action<int, int, int> add = (minutes, doing, ev) => day.Add(new Hour { Minutes = minutes, Doing = doing, Ev = ev });
        for (int half = 0; half < 2; half++) {
            for (int minutes = 0; minutes < 210; ) {
                int part = chance.Next(8, 26), kind = chance.Next(10);
                add(part, kind < 5 ? Mind.Doing.Working : kind < 8 ? Mind.Doing.Present : Mind.Doing.Reading,
                    kind < 4 ? (chance.Next(14) == 0 ? Mind.Ev.TaskFail : Mind.Ev.TaskDone) : kind == 5 ? Mind.Ev.Tap : kind == 6 && chance.Next(3) == 0 ? Mind.Ev.Stroke : kind > 6 ? Mind.Ev.Small : -1);
                minutes += part;
                if (chance.Next(5) == 0) { add(8, Mind.Doing.Away, Mind.Ev.Back); minutes += 8; }
            }
            add(half == 0 ? 50 : 110, Mind.Doing.Resting, Mind.Ev.Back);
        }
        add(80, Mind.Doing.Watching, -1); add(30, Mind.Doing.Present, -1);
        return day;
    }

    /// <summary>A day of hers, from nine in the morning: what she felt at the end of every minute the user was there.</summary>
    static string LiveDay(Mind mind, DateTime[] time, int seed, Action<Mind, Hour> each) {
        var felt = new StringBuilder();
        foreach (Hour h in OrdinaryDay(seed)) {
            for (int m = 0; m < h.Minutes; m++) {
                time[0] = time[0].AddMinutes(1); mind.Advance(60, h.Doing);
                if (h.Doing != Mind.Doing.Away && h.Doing != Mind.Doing.Resting) { felt.Append((char)('0' + mind.Feeling)); if (each != null) each(mind, h); }
            }
            if (h.Ev >= 0) mind.Feel(h.Ev);
        }
        return felt.ToString();
    }

    /// <summary>Her own life: the moments, the wave in her energy, and the entry they are kept in.</summary>
    static void OwnLives() {
        DateTime morning = new DateTime(2026, 1, 5, 9, 0, 0);
        var time = new[] { morning };
        Func<int, int, Mind> alive = (kind, seed) => {
            var mind = new Mind(new Random(seed)); mind.Clock = () => time[0];
            mind.Select(kind); mind.Settle();
            return mind;
        };
        Func<string, bool> arabic = shown => { foreach (char ch in shown) if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z')) return false; return !string.IsNullOrEmpty(shown) && shown.Length <= 46; };

        // The table: enough for every feeling, for everybody, and each with its own name.
        var names = new System.Collections.Generic.HashSet<string>();
        foreach (Mind.Moment m in Mind.Moments)
            Check(names.Add(m.Key) && names.Add(m.Name) && m.Who.Length == Mind.Personalities.Length && m.When.Length == 4 && m.Name.Length <= 30, "a moment has a name of its own and suits somebody at some hour: " + m.Key);
        for (int b = 0; b < Mind.Band.Names.Length; b++)
            for (int k = 0; k < Mind.Personalities.Length; k++) {
                int fit = 0;
                foreach (Mind.Moment m in Mind.Moments) if (m.Band == b && m.Who[k] != '0') fit++;
                Check(fit >= 5, "five moments at least for every feeling and everybody (" + Mind.Band.English[b] + ", personality " + k + ")");
            }
        // Each takes her where it is meant to, from rest, and is named as the reason.
        for (int k = 0; k < Mind.Personalities.Length; k++)
            for (int i = 0; i < Mind.Moments.Length; i++) {
                Mind.Moment m = Mind.Moments[i]; Mind mind = alive(k, i + 1);
                if (m.Band == Mind.Band.Tired) mind.Put(Mind.Energy, 45);
                mind.OwnLife = false;                                   // the wave stands still
                mind.Come(m.Key);
                bool reached = false, named = true;
                for (int minute = 0; minute < 6; minute++) {
                    mind.Advance(60, Mind.Doing.Present);
                    if (mind.Feeling == m.Band) { reached = true; if (m.Band != Mind.Band.Calm && !mind.WhyKey.EndsWith(".own", StringComparison.Ordinal)) named = false; }
                }
                Check(reached && mind.OwnMoment == i && named, "a moment takes her where it is meant to (" + m.Key + ", personality " + k + ": " + Mind.Band.English[mind.Feeling] + ", " + mind.WhyKey + ")");
                Check(m.Band == Mind.Band.Calm || mind.Why() == m.Name, "and is the reason the panel gives (" + m.Key + ", personality " + k + ": " + mind.WhyKey + ")");
                Check(arabic(mind.Why()) && arabic(mind.Help()) && arabic(mind.CauseText(0)) && arabic(mind.EnergyNote()) && mind.CauseEv(0) == -1, "in Arabic and short enough for its line: " + m.Key);
            }

        // The same seed and the same clock give the same day; another seed another one.
        time[0] = morning; string first = LiveDay(alive(0, 5), time, 1, null);
        time[0] = morning; string again = LiveDay(alive(0, 5), time, 1, null);
        time[0] = morning; string other = LiveDay(alive(0, 6), time, 1, null);
        Check(first == again && first != other, "the same seed gives the same day, another seed another");

        // Two-second ticks and large steps give the same day: the same moments, the same feelings, the same levels.
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            var clock = new[] { morning, morning };
            var small = new Mind(new Random(11)); small.Clock = () => clock[0]; small.Select(k); small.Settle();
            var large = new Mind(new Random(11)); large.Clock = () => clock[1]; large.Select(k); large.Settle();
            foreach (Hour h in OrdinaryDay(k + 20)) {
                for (int i = 0; i < h.Minutes * 30; i++) { clock[0] = clock[0].AddSeconds(2); small.Advance(2, h.Doing); }
                clock[1] = clock[1].AddMinutes(h.Minutes); large.Advance(h.Minutes * 60, h.Doing);
                Check(Same(small, large) && small.Feeling == large.Feeling && small.Mild == large.Mild && small.OwnMoment == large.OwnMoment && small.WhyKey == large.WhyKey,
                    "large and small steps of time give the same day (personality " + k + ", " + clock[0].ToString("HH:mm") + ")");
                if (h.Ev >= 0) { small.Feel(h.Ev); large.Feel(h.Ev); }
            }
        }

        // Hardly known yet, or left alone for a week: she can be lonely by herself all the same, and it does not crowd out the rest.
        foreach (int k in new[] { Mind.Timid, Mind.Caring }) {
            time[0] = morning; Mind far = alive(k, 21 + k); far.Put(Mind.Bond, 5);
            var felt = new int[Mind.Band.Names.Length]; var own = new int[Mind.Band.Names.Length]; int previous = -1;
            for (int day = 0; day < 3; day++) {
                time[0] = morning.AddDays(day);
                if (day > 0) { far.Advance(12 * 3600, Mind.Doing.Resting); far.Put(Mind.Bond, 5); }
                LiveDay(far, time, 60 + day, (m, h) => { felt[m.Feeling]++; int o = m.OwnMoment; if (o >= 0 && o != previous) own[Mind.Moments[o].Band]++; previous = o; });
            }
            int all = 0; foreach (int c in own) all += c;
            Check(felt[Mind.Band.Lonely] > 0 && own[Mind.Band.Lonely] < all * .5, "a stranger to the user: lonely now and then, not always (personality " + k + ": " + own[Mind.Band.Lonely] + " of " + all + " moments, " + felt[Mind.Band.Lonely] + " min)");
        }

        // Four ordinary days: every feeling comes by, both bars travel, and no moment comes where none may.
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            var seen = new int[Mind.Band.Names.Length]; int joyful = 0, wakeful = 0, moments = 0, minutes = 0; bool twice = false; string unnamed = "";
            time[0] = morning;
            Mind mind = alive(k, 3 + k); mind.Put(Mind.Bond, 40);
            var last = new System.Collections.Generic.Dictionary<int, double>(); int before = -1;
            for (int day = 0; day < 4; day++) {
                time[0] = morning.AddDays(day);
                if (day > 0) { mind.Advance(12 * 3600, Mind.Doing.Resting); mind.NewDay(1); mind.Feel(Mind.Ev.Back); }
                int jl = 0, jh = 0, el = 0, eh = 0, was = -1;
                LiveDay(mind, time, 40 + day, (m, h) => {
                    minutes++; seen[m.Feeling]++;
                    int j = m.Get(Mind.Joy), e = m.Get(Mind.Energy);
                    if (j < 50) jl++; else if (j > 50) jh++;
                    if (e < 50) el++; else if (e > 50) eh++;
                    if (m.Feeling != was) { was = m.Feeling; if (!arabic(m.Why()) || m.WhyKey == "up" || m.WhyKey == "sad" || m.WhyKey == "cross") unnamed += " " + day + "/" + time[0].ToString("HH:mm") + " " + m.WhyKey; }
                    int own = m.OwnMoment;
                    if (own >= 0 && own != before) {
                        moments++;
                        double at; if (last.TryGetValue(own, out at) && (time[0] - morning).TotalMinutes - at < 90) twice = true;
                        last[own] = (time[0] - morning).TotalMinutes;
                    }
                    before = own;
                });
                if (jl > 15 && jh > 15) joyful++;
                if (el > 15 && eh > 15) wakeful++;
            }
            // A feeling that is hardly hers (a share under four in a hundred) may take a few days longer.
            Func<bool> rare = () => { bool some = false; for (int b = 0; b < seen.Length; b++) if (seen[b] == 0) { if (Mind.want[k, b] >= .04) return false; some = true; } return some; };
            for (int day = 4; day < 9 && rare(); day++) {
                time[0] = morning.AddDays(day); mind.Advance(12 * 3600, Mind.Doing.Resting); mind.NewDay(1); mind.Feel(Mind.Ev.Back);
                LiveDay(mind, time, 40 + day, (m, h) => seen[m.Feeling]++);
            }
            for (int b = 0; b < seen.Length; b++) Check(seen[b] > 0, "every feeling comes by within four ordinary days, a rare one within nine (" + Mind.Band.English[b] + ", personality " + k + ")");
            Check(joyful >= 3 && wakeful >= 3, "on an ordinary day both bars are above the middle and below it (personality " + k + ": mood on " + joyful + " days, energy on " + wakeful + ")");
            Check(!twice && minutes / Math.Max(1, moments) >= 8 && minutes / Math.Max(1, moments) <= 22, "her moments come now and then, and none twice within an hour and a half (personality " + k + ": every " + minutes / Math.Max(1, moments) + " minutes)");
            Check(unnamed == "", "every change of feeling has a reason with a name (personality " + k + unnamed + ")");
        }
        // No moment during a match, nor right after something strong or a hello.
        {
            time[0] = morning;
            Mind game = alive(0, 9); bool came = false;
            for (int i = 0; i < 90; i++) { game.Advance(60, Mind.Doing.Playing); if (game.OwnMoment >= 0) came = true; }
            game.Feel(Mind.Ev.Won);
            for (int i = 0; i < 2; i++) { game.Advance(60, Mind.Doing.Present); if (game.OwnMoment >= 0) came = true; }
            Check(!came, "no moment of her own during a match, nor in the minutes after it was won");
            for (int i = 0; i < 40 && game.OwnMoment < 0; i++) game.Advance(60, Mind.Doing.Present);
            Check(game.OwnMoment >= 0, "but one once the joy over it has run its course");
        }
        // Good news is not answered with a low feeling: none begins within five minutes of it, unless one good thing follows another all day.
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            int lows = 0, early = 0;
            for (int seed = 1; seed <= 6; seed++) {
                time[0] = morning; Mind glad = alive(k, 70 + seed); int before = -1; double since = 0;
                for (int i = 1; i <= 600; i++) {
                    time[0] = time[0].AddMinutes(1); glad.Advance(60, Mind.Doing.Working); since++;
                    int own = glad.OwnMoment;
                    if (own >= 0 && own != before && Mind.Moments[own].Band >= Mind.Band.Bored) { lows++; if (since < 5) early++; }
                    before = own;
                    if (i % 25 == 0) { glad.Feel(Mind.Ev.TaskDone); since = 0; }
                }
            }
            Check(lows > 0 && early == 0, "no low moment right after good news (personality " + k + ": " + early + " of " + lows + ")");
        }
        // Beside the player in a match she is not lonely, however long ago she was last touched.
        {
            time[0] = morning; Mind beside = alive(Mind.Caring, 9); beside.OwnLife = false; beside.Put(Mind.Bond, 60); beside.Put(Mind.Company, 95);
            bool before = beside.Feeling == Mind.Band.Lonely, alone = false; beside.Feel(Mind.Ev.GameStart);
            for (int i = 0; i < 60; i++) { beside.Advance(60, Mind.Doing.Playing); if (beside.Feeling == Mind.Band.Lonely) alone = true; }
            Check(before && !alone, "in a match together she is not lonely");
        }
        // The low feelings together stay the smaller part of her days, for everybody: each has its share, and so has their sum.
        double sum = 0;
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            int low = 0, all = 0;
            for (int seed = 0; seed < 12; seed++) {
                time[0] = morning; Mind mind = alive(k, 200 + seed); mind.Put(Mind.Bond, 40);
                foreach (char c in LiveDay(mind, time, 300 + seed, null)) { all++; if (c - '0' >= Mind.Band.Bored) low++; }
            }
            sum += low * 100.0 / all / Mind.Personalities.Length;
            Check(low * 100 <= all * 50 && low * 100 >= all * 12, "bored, lonely, sad, tired and cross together are never most of her time (personality " + k + ": " + low * 100 / all + "%)");
        }
        Check(sum <= 45, "and clearly less than half over all of them (" + sum.ToString("0") + "%)");
        // The wave in her energy goes by universal time: the same instant is the same wave, whatever the clock on the wall says.
        {
            time[0] = morning; Mind local = alive(0, 3), utc = alive(0, 3);
            local.Clock = () => new DateTime(2026, 1, 5, 14, 0, 0, DateTimeKind.Local); utc.Clock = () => new DateTime(2026, 1, 5, 14, 0, 0, DateTimeKind.Local).ToUniversalTime();
            Check(Math.Abs(local.Wave(local.Clock()) - utc.Wave(utc.Clock())) < 1e-6, "the wave does not jump with the clock on the wall");
        }
        // What the user does turns her at once, whatever she felt before; and nothing leaps from low to high spirits.
        int[] lifting = { Mind.Ev.Stroke, Mind.Ev.TapPlay, Mind.Ev.Music, Mind.Ev.TaskDone, Mind.Ev.Back, Mind.Ev.Won }, hurting = { Mind.Ev.TaskFail, Mind.Ev.Lost };
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            foreach (int ev in lifting)
                foreach (string from in new[] { "stillness", "sad_story", "seen_all" }) {
                    time[0] = morning.AddHours(1); Mind g = alive(k, 8); g.OwnLife = false; g.Come(from);
                    for (int i = 0; i < 6; i++) g.Advance(60, Mind.Doing.Present);
                    int was = g.Feeling; g.Feel(ev); int now = g.Feeling;
                    Check(now == Mind.Band.Happy || (now == Mind.Band.Excited && (was < Mind.Band.Bored || ev == Mind.Ev.Won)), "a good thing makes her glad at once, without a leap (" + ev + ", " + from + ", personality " + k + ": " + Mind.Band.English[was] + " -> " + Mind.Band.English[now] + ")");
                    bool stayed = true; g.Advance(110, Mind.Doing.Present); if (g.Feeling != Mind.Band.Happy && g.Feeling != Mind.Band.Excited) stayed = false;
                    Check(stayed, "and she is still glad two minutes later (" + ev + ", " + from + ", personality " + k + ")");
                }
            foreach (int ev in hurting)
                foreach (string from in new[] { "stillness", "funny_memory" }) {
                    time[0] = morning.AddHours(1); Mind g = alive(k, 8); g.OwnLife = false; g.Come(from);
                    for (int i = 0; i < 6; i++) g.Advance(60, Mind.Doing.Present);
                    g.Feel(ev); int now = g.Feeling;
                    Check(now == Mind.Band.Sad || now == Mind.Band.Cross, "a failure or a lost match brings her down at once (" + ev + ", " + from + ", personality " + k + ": " + Mind.Band.English[now] + ")");
                    g.Feel(Mind.Ev.Stroke);
                    Check(g.Feeling == Mind.Band.Calm, "stroked right after it she is comforted first, not merry (" + ev + ", " + from + ", personality " + k + ": " + Mind.Band.English[g.Feeling] + ")");
                }
            // The same thing over and over soon only moves her levels: gladness cannot be kept up by it.
            {
                int joyful = 0;      // over many runs: in a single one a happy moment of her own may fall into these minutes
                for (int seed = 1; seed <= 20; seed++) { time[0] = morning.AddHours(1); Mind g = alive(k, seed); for (int i = 0; i < 60; i++) { time[0] = time[0].AddMinutes(1); g.Tap(1, Zone.Body, i * 60000L); g.Tap(1, Zone.Body, i * 60000L + 9000); g.Advance(60, Mind.Doing.Present); if (i >= 20 && (g.Feeling == Mind.Band.Happy || g.Feeling == Mind.Band.Excited)) joyful++; } }
                Check(joyful <= 20 * 24, "taps all the time do not keep her glad (personality " + k + ": " + joyful / 20 + " of 40 minutes)");
            }
            // Left to herself: 13 to 16 minutes in each feeling, the first one excepted, and between merry and hurt she passes through calm.
            int turned = 0, brief = 0, leaps = 0, late = 0; var stayed16 = new int[17];
            for (int seed = 1; seed <= 6; seed++) {
                time[0] = morning; Mind g = alive(k, 400 + seed); int was = g.Feeling, since = 0; bool opening = true;
                for (int i = 0; i < 600; i++) {
                    time[0] = time[0].AddMinutes(1); g.Advance(60, Mind.Doing.Present); since++;
                    int now = g.Feeling; if (now == was) continue;
                    if (!opening) { turned++; if (since < 13) brief++; else if (since > 16) late++; else stayed16[since]++; }
                    if (Mind.Leap(was, now)) leaps++;
                    was = now; since = 0; opening = false;
                }
            }
            Check(turned >= 200 && brief == 0 && late == 0 && leaps == 0 && stayed16[14] > 0 && stayed16[15] > 0, "left to herself she turns every 13 to 16 minutes, without flicker and without leaps (personality " + k + ": " + turned + " turns, sooner " + brief + ", later " + late + ", leaps " + leaps + ")");
        }
        // What happens in between does not chop her own feelings up: after anger, a failure or a success the next one follows directly and has
        // its full time; news that means little and a few minutes away change nothing; in a match she is neither bored nor lonely.
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            int cut = 0, seen16 = 0, small = 0, dull = 0, weak = 0, awake = 0;
            for (int seed = 1; seed <= 12; seed++) {
                foreach (int ev in new[] { Mind.Ev.TooMany, Mind.Ev.TaskFail, Mind.Ev.TaskDone, Mind.Ev.Stroke }) {
                    time[0] = morning; Mind g = alive(k, 700 + seed);
                    for (int i = 0; i < 20 + seed; i++) { time[0] = time[0].AddMinutes(1); g.Advance(60, Mind.Doing.Present); }
                    for (int i = 0; i < (ev == Mind.Ev.TooMany ? 4 : 1); i++) g.Feel(ev);
                    int was = g.Feeling, since = 0, turns = 0;
                    for (int i = 0; i < 75; i++) {
                        time[0] = time[0].AddMinutes(1); g.Advance(60, Mind.Doing.Present); since++;
                        if (g.Feeling == was) continue;
                        if (turns++ > 0) { seen16++; if (since < 12) cut++; }
                        was = g.Feeling; since = 0;
                    }
                }
                {
                    time[0] = morning; Mind g = alive(k, 800 + seed); int was = 0, since = 0, turns = 0;
                    for (int i = 0; i < 300; i++) {
                        time[0] = time[0].AddMinutes(1); g.Advance(60, i % 17 < 3 ? Mind.Doing.Away : Mind.Doing.Present);
                        int before = g.Feeling; if (i % 5 == 0) { g.Feel(i % 10 == 0 ? Mind.Ev.Waiting : Mind.Ev.Battery); if (g.Feeling != before) small++; }
                        since++; if (g.Feeling == Mind.Band.Excited && g.Get(Mind.Energy) < 28) weak++;
                        if (g.Feeling == Mind.Band.Tired && g.OwnMoment >= 0 && g.Get(Mind.Energy) > 52) awake++;
                        if (g.Feeling == was) continue;
                        if (turns++ > 0) { seen16++; if (since < 13) cut++; }
                        was = g.Feeling; since = 0;
                    }
                }
                foreach (string key in new[] { "seen_all", "wants_company" }) {
                    time[0] = morning; Mind g = alive(k, 900 + seed); g.Come(key); g.Advance(120, Mind.Doing.Present); g.Feel(Mind.Ev.GameStart);
                    for (int i = 0; i < 12; i++) { time[0] = time[0].AddMinutes(1); g.Advance(60, Mind.Doing.Playing); if (i >= 4 && (g.Feeling == Mind.Band.Bored || g.Feeling == Mind.Band.Lonely)) dull++; }
                }
            }
            Check(seen16 > 300 && cut == 0, "after what happened, and over short absences, her own feelings still have their full time (personality " + k + ": " + cut + " cut short of " + seen16 + ")");
            Check(small == 0, "news that means little does not change what she feels (personality " + k + ": " + small + ")");
            Check(dull == 0, "a match ends her boredom and her longing (personality " + k + ": " + dull + ")");
            Check(weak == 0 && awake == 0, "she is not in high spirits without strength, nor yawning wide awake (personality " + k + ": " + weak + ", " + awake + ")");
        }
        // Handled roughly while she is at something of her own, she shows it, whoever she is; a tap does not undo it, and nothing of it is left behind.
        int[] roughly = { Mind.Ev.Shaken, Mind.Ev.TooMany, Mind.Ev.Hurled };
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            int hidden = 0, all = 0;
            foreach (string from in new[] { "stillness", "daydream", "yawns", "seen_all", "wants_company", "funny_memory", "sad_story", "hair_bad" }) foreach (int ev in roughly)
                for (int seed = 1; seed <= 6; seed++) {
                    time[0] = morning; Mind g = alive(k, 1300 + seed); g.Come(from);
                    for (int i = 0; i < 2; i++) { time[0] = time[0].AddMinutes(1); g.Advance(60, Mind.Doing.Present); }
                    for (int i = 0; i < 3; i++) { g.Feel(ev); time[0] = time[0].AddSeconds(10); g.Advance(10, Mind.Doing.Present); }
                    all++; if (g.WhyKey.EndsWith(".own")) hidden++;
                }
            Check(hidden == 0, "rough handling ends what she was feeling by herself (personality " + k + ": hidden in " + hidden + " of " + all + ")");
            // Not touched for long, she is hurt by it and not simply longing for a pat; and what the panel advises then does help.
            int longing = 0, useless = 0, once = 0, twice = 0;
            foreach (string from in new[] { "funny_memory", "daydream", "wants_company", "dull_book" }) foreach (int ev in new[] { Mind.Ev.Shaken, Mind.Ev.TooMany, Mind.Ev.Hurled, Mind.Ev.Bumped, Mind.Ev.Rushed })
                for (int seed = 1; seed <= 6; seed++) {
                    time[0] = morning; Mind g = alive(k, 1500 + seed); g.Put(Mind.Company, 78); g.Put(Mind.Boredom, 60); g.Come(from);
                    for (int i = 0; i < 2; i++) { time[0] = time[0].AddMinutes(1); g.Advance(60, Mind.Doing.Present); }
                    for (int i = 0; i < 3; i++) { g.Feel(ev); time[0] = time[0].AddSeconds(10); g.Advance(10, Mind.Doing.Present); }
                    if (g.Get(Mind.Irk) > 30 && g.Feeling == Mind.Band.Sad && g.Help() != Tongue.T("مسحة على رأسها تفيد")) useless++;
                    for (int i = 0; i < 6; i++) { if (g.Feeling == Mind.Band.Lonely || g.Feeling == Mind.Band.Bored || g.WhyKey == "calm.missing" || g.WhyKey == "calm.restless") longing++; time[0] = time[0].AddSeconds(30); g.Advance(30, Mind.Doing.Present); }
                }
            foreach (int ev in new[] { Mind.Ev.Bumped, Mind.Ev.Rushed })
                for (int seed = 1; seed <= 6; seed++) {
                    time[0] = morning; Mind g = alive(k, 1600 + seed); g.Come("funny_memory"); time[0] = time[0].AddMinutes(1); g.Advance(60, Mind.Doing.Present);
                    g.Feel(ev); if (g.OwnMoment < 0) once++;
                    time[0] = time[0].AddSeconds(5); g.Advance(5, Mind.Doing.Present); g.Feel(ev); if (g.OwnMoment >= 0) twice++;
                }
            Check(longing == 0, "handled roughly, she is not simply longing or bored (personality " + k + ": " + longing + ")");
            Check(useless == 0, "sore and sad, the panel advises what helps (personality " + k + ": " + useless + ")");
            Check((once == 0 || k == Mind.Moody) && twice == 0, "one knock does not end her good moment (the moody one takes even that to heart), a second one does (personality " + k + ": " + once + ", " + twice + ")");
        }
        // Pestered with taps or shaken: it shows at once and has its reason, nothing merry comes to her by herself for eight minutes, and a stroke makes up for it.
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            int unseen = 0, merry = 0, sulking = 0;
            foreach (bool taps in new[] { true, false })
                for (int seed = 1; seed <= 8; seed++) {
                    time[0] = morning; Mind g = alive(k, 1700 + seed);
                    for (int i = 0; i < 40 + seed * 7; i++) { time[0] = time[0].AddMinutes(1); g.Advance(60, Mind.Doing.Present); }
                    if (taps) { g.Tap(1, Zone.Body, 0); g.Tap(9, Zone.Body, 0); } else for (int i = 0; i < 3; i++) g.Feel(Mind.Ev.Shaken);
                    Func<bool> shows = () => g.Feeling == Mind.Band.Sad || g.Feeling == Mind.Band.Cross || (g.Feeling == Mind.Band.Calm && g.Mild == Mind.Shade.Low);
                    if (!shows() || g.Why() == Tongue.T("شيء عكّر خاطرها قبل قليل")) unseen++;
                    string kept = g.Serialize(), life = g.SerializeLife(1000);
                    for (int i = 0; i < 15; i++) { time[0] = time[0].AddSeconds(30); g.Advance(30, Mind.Doing.Present); if (i < 5 && !shows()) unseen++; if (g.Feeling == Mind.Band.Happy || g.Feeling == Mind.Band.Excited) merry++; }
                    time[0] = time[0].AddSeconds(-450); Mind soothed = alive(k, 1700 + seed);
                    if (taps) { soothed.Tap(1, Zone.Body, 0); soothed.Tap(9, Zone.Body, 0); } else for (int i = 0; i < 3; i++) soothed.Feel(Mind.Ev.Shaken);
                    time[0] = time[0].AddSeconds(20); soothed.Advance(20, Mind.Doing.Present); soothed.Stroke(0);
                    if (soothed.Feeling == Mind.Band.Sad || soothed.Feeling == Mind.Band.Cross || (soothed.Feeling == Mind.Band.Calm && soothed.Mild == Mind.Shade.Low)) sulking++;
                }
            Check(unseen == 0, "rough handling shows on her at once and is named (personality " + k + ": " + unseen + ")");
            Check(merry == 0, "nothing merry comes to her by herself soon after it (personality " + k + ": " + merry + ")");
            Check(sulking == 0, "a stroke makes up for it (personality " + k + ": " + sulking + ")");
        }
        // The reason is what really happened: not an older offence, nor the small thing that came after it. No merry story is told over it,
        // no gladness of a moment ago hides it, and starting her again does not make it undone.
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            int wrong = 0, jolly = 0, hidden = 0, lost = 0, after = 0, grudge = 0;
            for (int seed = 1; seed <= 12; seed++) {
                Action<Mind, double> pass = (m, seconds) => { for (double s = 0; s < seconds; s += 30) { double step = Math.Min(30, seconds - s); time[0] = time[0].AddSeconds(step); m.Advance(step, Mind.Doing.Present); } };
                time[0] = morning; Mind g = alive(k, 1750 + seed); pass(g, 1200 + 60 * seed);
                g.Tap(1, Zone.Body, 0); g.Tap(9, Zone.Body, 0); pass(g, 20); g.Stroke(0); pass(g, 1500);
                g.Feel(Mind.Ev.Hurled); g.Feel(Mind.Ev.Bumped);
                if (g.Why() == Tongue.T("نقرات كثيرة متتالية") || g.Why() == Tongue.T("شيء عكّر خاطرها قبل قليل") || g.Why() == Tongue.T("شيء أزعجها")) wrong++;
                time[0] = morning; g = alive(k, 1750 + seed); pass(g, 1200); g.Tap(1, Zone.Body, 0); g.Tap(9, Zone.Body, 0); pass(g, 60); g.Feel(Mind.Ev.Battery);
                if (g.Why() == Tongue.Cap(Mind.Ev.Names[Mind.Ev.Battery])) wrong++;
                time[0] = morning; g = alive(k, 1750 + seed); pass(g, 1200); g.Feel(Mind.Ev.Tossed); pass(g, 1); g.Feel(Mind.Ev.Shaken); pass(g, 20);
                for (int i = 0; i < 4; i++) { int story = g.Plan((long)(i + 1) * 40000, true); if (story >= 0 && (Scenes.All[story].Family == Mind.Family.Playful || Scenes.All[story].Family == Mind.Family.Spirits)) jolly++; }
                foreach (int ev in new[] { Mind.Ev.Bumped, Mind.Ev.Rushed }) {
                    time[0] = morning; g = alive(k, 1750 + seed); pass(g, 1200); g.Stroke(0); pass(g, 20); g.Feel(ev); g.Feel(ev);
                    if (g.Feeling == Mind.Band.Happy || g.Feeling == Mind.Band.Excited) hidden++;
                }
                time[0] = morning; g = alive(k, 1750 + seed); pass(g, 1200); g.Tap(1, Zone.Body, 0); g.Tap(9, Zone.Body, 0); pass(g, 10);
                string mood = g.Serialize(), life = g.SerializeLife(1000), hurt = g.SerializeHurt();
                time[0] = time[0].AddSeconds(4); Mind revived = alive(k, 90 + seed); revived.Restore(mood); revived.RestoreLife(life, 1000);
                if (!revived.RestoreHurt(hurt) || revived.Why() != Tongue.T("نقرات كثيرة متتالية")) lost++;
                foreach (string bad in new[] { null, "", "1 2 3", "x" + hurt, hurt + " 1", hurt + ",1" }) if (revived.RestoreHurt(bad)) lost++;
                for (int i = 0; i < 14; i++) { pass(revived, 30); if (revived.Feeling == Mind.Band.Happy || revived.Feeling == Mind.Band.Excited) after++; }
            }
            // Longing after more than an hour, hurt, and started again seconds later: it still shows. A moment that came after it keeps its reason.
            for (int seed = 1; seed <= 6; seed++) {
                Action<Mind, double> pass = (m, seconds) => { for (double s = 0; s < seconds; s += 30) { double step = Math.Min(30, seconds - s); time[0] = time[0].AddSeconds(step); m.Advance(step, Mind.Doing.Present); } };
                Func<Mind, Mind> reborn = m => { string a = m.Serialize(), b = m.SerializeLife(1000), c = m.SerializeHurt(); time[0] = time[0].AddSeconds(4); Mind n = alive(k, 95); n.Restore(a); n.RestoreLife(b, 1000); n.RestoreHurt(c); return n; };
                time[0] = morning; Mind g = alive(k, 1770 + seed); pass(g, 5400 + 60 * seed); g.Feel(Mind.Ev.Shaken); g.Feel(Mind.Ev.Shaken); pass(g, 10);
                g = reborn(g); if (!(g.Feeling == Mind.Band.Sad || g.Feeling == Mind.Band.Cross || (g.Feeling == Mind.Band.Calm && g.Mild == Mind.Shade.Low)) || g.Why() != Tongue.T("هززتها وهي محمولة")) { lost++; if (listing) Say("  reborn hurt: " + Mind.Band.English[g.Feeling] + " " + g.WhyKey); }
                time[0] = morning; g = alive(k, 1770 + seed); pass(g, 1200); g.Feel(Mind.Ev.Shaken); g.Feel(Mind.Ev.Shaken); pass(g, 200); g.Come("sad_story"); pass(g, 5);
                if (g.Feeling == Mind.Band.Sad) { string said = g.Why(); Mind r = reborn(g); if (r.Why() != said) { lost++; if (listing) Say("  reborn: " + said + " became " + r.Why()); } }
                // Let go with a swing after a shaking, or tapped once: comforted first, not glad at once.
                foreach (int ev in new[] { Mind.Ev.Tossed, Mind.Ev.Tap }) { time[0] = morning; g = alive(k, 1770 + seed); pass(g, 1200); g.Feel(Mind.Ev.Shaken); pass(g, 1.5); g.Feel(ev); if (g.Feeling == Mind.Band.Happy || g.Feeling == Mind.Band.Excited) jolly++; }
                // A lost match stays the reason when something small follows; a shaking after failures becomes it.
                time[0] = morning; g = alive(k, 1770 + seed); pass(g, 1200); g.Feel(Mind.Ev.Lost); string over = g.Why(); int then = g.Feeling; pass(g, 30); g.Feel(Mind.Ev.Bad); if (then == Mind.Band.Sad && g.Feeling == then && g.Why() != over) { wrong++; if (listing) Say("  after a lost match: " + over + " became " + g.Why()); }
                time[0] = morning; g = alive(k, 1770 + seed); pass(g, 1200); for (int i = 0; i < 4; i++) { g.Feel(Mind.Ev.TaskFail); pass(g, 20); } g.Feel(Mind.Ev.Shaken); if (g.Why() != Tongue.T("هززتها وهي محمولة")) { wrong++; if (listing) Say("  shaken after failures: " + g.WhyKey + " " + g.Why()); }
                // Four times too many taps, then a stroke: that is made up, also half an hour later.
                time[0] = morning; g = alive(k, 1770 + seed); pass(g, 1200); for (int i = 0; i < 4; i++) { g.Feel(Mind.Ev.TooMany); pass(g, 10); } g.Stroke(0);
                for (int i = 0; i < 30; i++) { pass(g, 60); if (g.WhyKey == "cross.taps") { grudge++; break; } }
            }
            Check(grudge == 0, "a stroke has made up for it for good (personality " + k + ": " + grudge + ")");
            Check(wrong == 0, "the panel names what really happened, not something older or smaller (personality " + k + ": " + wrong + ")");
            Check(jolly == 0, "shaken after a toss, she tells no merry story (personality " + k + ": " + jolly + ")");
            Check(hidden == 0, "glad of a stroke, a second knock or rush still shows (personality " + k + ": " + hidden + ")");
            Check(lost == 0 && after == 0, "started again, she has not forgotten it (personality " + k + ": " + lost + ", " + after + ")");
            time[0] = morning; Mind lone = alive(k, 5); lone.Feel(Mind.Ev.TaskDone); string one = lone.Why();
            for (int i = 0; i < 3; i++) { lone.Feel(Mind.Ev.TaskFail); time[0] = time[0].AddMinutes(1); lone.Advance(60, Mind.Doing.Present); }
            bool smooth = false; for (int i = 0; i < 6; i++) { lone.Feel(Mind.Ev.TaskDone); if (lone.WhyKey == "up.done" && (lone.Why() == Tongue.T("العمل يسير بسلاسة") || lone.Why() == Tongue.T("المهام تنجح"))) smooth = true; lone.Feel(Mind.Ev.TaskFail); }
            Check(one != Tongue.T("انتهت مهمة أخرى") && one != Tongue.T("خطوة أخرى إلى الأمام") && !smooth, "the first task is not called another one, and work does not go smoothly between failures (personality " + k + ")");
        }
        // Left to herself she does not swing between the same two feelings: hardly once a day, taken over many days.
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            int swings = 0; const int days = 8;
            for (int seed = 1; seed <= days; seed++) {
                time[0] = morning; Mind g = alive(k, 1800 + seed); var turns = new System.Collections.Generic.List<int>();
                for (int i = 0; i < 14 * 60; i++) { time[0] = time[0].AddMinutes(1); g.Advance(60, Mind.Doing.Present); if (turns.Count == 0 || turns[turns.Count - 1] != g.Feeling) turns.Add(g.Feeling); }
                for (int i = 3; i < turns.Count; i++) if (turns[i] == turns[i - 2] && turns[i - 1] == turns[i - 3]) swings++;
            }
            Check(swings <= days * 3 / 2, "she does not swing between two feelings all day (personality " + k + ": " + swings + " times in " + days + " days)");
        }
        {
            time[0] = morning; Mind g = alive(Mind.Dynamic, 5); g.OwnLife = false; var told = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 6; i++) { g.Feel(Mind.Ev.TaskDone); if (g.WhyKey == "up.done") { told.Add(g.Why()); Check(g.Why() == g.Why(), "the panel's words stand still"); } time[0] = time[0].AddMinutes(9); g.Advance(540, Mind.Doing.Working); }
            Check(told.Count >= 5, "one finished task after another has words that take turns (" + told.Count + ")");
        }
        foreach (int k in new[] { Mind.Dynamic, Mind.Moody, Mind.Diligent }) {
            time[0] = morning; Mind g = alive(k, 42); g.Feel(Mind.Ev.TaskFail); bool agree = true;
            for (int i = 0; i < 12; i++) { time[0] = time[0].AddSeconds(10); g.Advance(10, Mind.Doing.Present); g.Feel(Mind.Ev.Shaken); if (g.Get(Mind.Irk) >= 72 && g.Feeling != Mind.Band.Cross) agree = false; }
            Check(agree && g.Feeling == Mind.Band.Cross, "a failure and then a shaking: sad at first, and cross when it is too much (personality " + k + ")");
            time[0] = morning; g = alive(k, 42); agree = true; bool scolded = false;
            for (int i = 0; i < 10; i++) { if (g.TaskEvent(Agents.Failed, 0, 0) == Act.Scold) { scolded = true; if (g.Feeling != Mind.Band.Cross) agree = false; } time[0] = time[0].AddMinutes(2); g.Advance(120, Mind.Doing.Working); }
            Check(agree && scolded, "when she scolds over a failure she is cross, and not only her face (personality " + k + ")");
            // The sadness that turned to anger leaves no weight behind: later she is where the shaking alone would have left her, less the failure itself.
            var later = new double[2];
            for (int n = 0; n < 2; n++) {
                time[0] = morning; Mind calmer = alive(k, 42); calmer.OwnLife = false; if (n == 1) calmer.Feel(Mind.Ev.TaskFail);
                for (int i = 0; i < 10; i++) calmer.Feel(Mind.Ev.Shaken);
                for (int i = 0; i < 45; i++) { time[0] = time[0].AddMinutes(1); calmer.Advance(60, Mind.Doing.Playing); }
                later[n] = calmer.Get(Mind.Joy);
            }
            Check(later[0] - later[1] < 7, "three quarters of an hour later nothing of it weighs on her (personality " + k + ": " + later[0].ToString("0") + " and " + later[1].ToString("0") + ")");
        }
        {
            time[0] = morning; Mind g = alive(Mind.Dynamic, 42); g.OwnLife = false; g.Feel(Mind.Ev.TooMany); g.Feel(Mind.Ev.Shaken);
            double sore = g.Get(Mind.Irk); g.Tap(1, Zone.Body, 0);
            Check(sore >= 30 && g.Feeling != Mind.Band.Happy && g.Feeling != Mind.Band.Excited, "still sore, she does not beam after a single tap (" + sore.ToString("0") + ")");
            g.Feel(Mind.Ev.Stroke); Check(g.Get(Mind.Irk) < sore, "a stroke does soothe her");
        }
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            time[0] = morning; Mind g = alive(k, 8); g.Come("funny_memory"); time[0] = time[0].AddMinutes(2); g.Advance(120, Mind.Doing.Present); g.Feel(Mind.Ev.Won);
            Check(g.WhyKey == "up.won", "after a win the win is the reason, not what she was thinking of (personality " + k + ": " + g.WhyKey + ")");
            time[0] = time[0].AddMinutes(1); g.Advance(60, Mind.Doing.Present); g.Feel(Mind.Ev.Small);
            Check(g.WhyKey == "up.won", "... and a small thing after it does not take its place (personality " + k + ": " + g.WhyKey + ")");
        }
        // Hours without a touch let her need grow, and still she does not tell the same few stories over and over.
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            int twice = 0, narrated = 0;
            for (int seed = 1; seed <= 4; seed++) {
                time[0] = morning; Mind g = alive(k, 1100 + seed); g.Put(Mind.Bond, 45); var when = new System.Collections.Generic.Dictionary<int, long>(); long now = 1000000;
                for (int i = 0; i < 240; i++) {
                    time[0] = time[0].AddSeconds(90); now += 90000; g.Advance(90, Mind.Doing.Present);
                    int story = g.Plan(now, true); if (story < 0) continue;
                    long before; if (when.TryGetValue(story, out before) && now - before < 20 * 60000) twice++;
                    when[story] = now; narrated++; g.Begin(story, now); g.Told(story, now);
                }
            }
            Check(narrated > 800 && twice * 100 <= narrated * 9, "alone for hours beside the user she still tells ever new stories (personality " + k + ": " + twice + " of " + narrated + " within twenty minutes)");
        }
        // What has happened goes on in the story after it, whoever she is.
        foreach (int[] pair in new[] { new[] { Mind.Ev.Stroke, Mind.Family.Affectionate }, new[] { Mind.Ev.TapPlay, Mind.Family.Playful }, new[] { Mind.Ev.Music, Mind.Family.Playful }, new[] { Mind.Ev.Won, Mind.Family.Spirits }, new[] { Mind.Ev.Lost, Mind.Family.Blues } }) {
            int fits = 0, all = 0;
            for (int k = 0; k < Mind.Personalities.Length; k++) for (int seed = 1; seed <= 20; seed++) {
                time[0] = morning; Mind g = alive(k, 1000 + seed); g.Advance(300, Mind.Doing.Present); g.Feel(pair[0]); g.Advance(20, Mind.Doing.Present);
                int story = g.Plan(400000, true); all++; if (story >= 0 && Scenes.All[story].Family == pair[1]) fits++;
            }
            Check(fits >= all * .55, "after \"" + Mind.Ev.Names[pair[0]] + "\" the next story is mostly of its kind (" + fits + " of " + all + ")");
        }
        // Found in review: news that means little ends no feeling of her own; a touch in a lonely moment takes a share, and the rest does not drop away;
        // how glad a touch makes her shows at once; beside the player she does not miss him; copying does not wear her boredom down; and Why names the touch.
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            int chopped = 0, late = 0, missed = 0; double shownBefore = 0, shownAfter = 0, shownLater = 0; bool named = true;
            for (int seed = 1; seed <= 10; seed++) {
                foreach (int ev in new[] { Mind.Ev.Bad, Mind.Ev.Good, Mind.Ev.Video }) {
                    time[0] = morning; Mind g = alive(k, 1200 + seed); int was = 0, since = 0, turns = 0;
                    for (int i = 0; i < 240; i++) {
                        time[0] = time[0].AddMinutes(1); g.Advance(60, Mind.Doing.Present); if (i % 37 == 20) g.Feel(ev); since++;
                        if (g.Feeling == was) continue;
                        if (turns++ > 0 && since < 12) chopped++;
                        was = g.Feeling; since = 0;
                    }
                }
                {
                    time[0] = morning; Mind g = alive(k, 1300 + seed); g.Put(Mind.Bond, 40); g.Put(Mind.Company, 40); g.Come("wants_company"); g.Advance(360, Mind.Doing.Present);
                    shownBefore += g.Get(Mind.Company); g.Feel(Mind.Ev.Stroke); shownAfter += g.Get(Mind.Company); g.Advance(600, Mind.Doing.Present); shownLater += g.Get(Mind.Company);
                }
                {
                    time[0] = morning; Mind g = alive(k, 1400 + seed); g.Put(Mind.Bond, 40); g.Put(Mind.Company, 80); g.Advance(60, Mind.Doing.Present); g.Feel(Mind.Ev.Stroke); int at = g.Feeling, since = 0;
                    for (int i = 0; i < 75; i++) { time[0] = time[0].AddMinutes(1); g.Advance(60, Mind.Doing.Present); since++; if (g.Feeling != at) { if (g.Feeling == Mind.Band.Excited && since < 12 && g.OwnMoment < 0) late++; at = g.Feeling; since = 0; } }
                }
                {
                    time[0] = morning; Mind g = alive(k, 1500 + seed); g.Put(Mind.Bond, 40); g.Put(Mind.Company, 80); g.Feel(Mind.Ev.GameStart);
                    for (int i = 0; i < 40; i++) { time[0] = time[0].AddMinutes(1); g.Advance(60, Mind.Doing.Playing); if (i > 3 && g.WhyKey == "calm.missing") missed++; }
                }
                { time[0] = morning; Mind g = alive(k, 1600 + seed); g.Advance(300, Mind.Doing.Present); g.Feel(Mind.Ev.Stroke); time[0] = time[0].AddMinutes(1); g.Advance(60, Mind.Doing.Present); g.Feel(Mind.Ev.Small); if (g.Feeling == Mind.Band.Happy && g.WhyKey != "up.touch") named = false; }
            }
            Check(chopped == 0, "small news ends no feeling of her own (personality " + k + ": " + chopped + ")");
            Check(shownAfter >= .8 * shownBefore && shownLater >= .55 * shownBefore, "a pat in a lonely moment takes a share of what the panel shows, and the rest stays (personality " + k + ": " + (int)shownBefore / 10 + ", " + (int)shownAfter / 10 + ", ten minutes later " + (int)shownLater / 10 + ")");
            Check(late == 0 && missed == 0 && named, "her gladness shows its size at once, in a match she does not miss the player, and the touch is named (personality " + k + ": " + late + ", " + missed + ", " + named + ")");
        }
        { Mind g = NewMind(0, time); g.Put(Mind.Boredom, 34); for (int i = 0; i < 60; i++) { g.Advance(180, Mind.Doing.Present); g.Feel(Mind.Ev.Small); } Check(g.Get(Mind.Boredom) >= 25, "copying again and again does not cure her boredom (" + g.Get(Mind.Boredom) + ")"); }
        // A story told in one feeling is not told on in its opposite.
        {
            time[0] = morning; Mind g = alive(0, 8); g.OwnLife = false; g.Come("sad_story");
            for (int i = 0; i < 6; i++) g.Advance(60, Mind.Doing.Present);
            bool sadHalts = false, gladHalts = false, own = !g.Jars(Scenes.Find("blue_sigh"));
            for (int i = 0; i < Scenes.All.Length; i++) if (Scenes.All[i].Family == Mind.Family.Playful && g.Jars(i)) sadHalts = true;
            g.Feel(Mind.Ev.TaskDone); gladHalts = g.Jars(Scenes.Find("blue_sigh"));
            Check(sadHalts && own && gladHalts, "a merry story ends when she turns sad, a sad one when she turns glad");
        }
        // What happens is stronger than a moment: the user can always help.
        for (int k = 0; k < Mind.Personalities.Length; k++)
            foreach (string key in new[] { "sad_story", "old_photo", "seen_all", "hair_bad" })
                foreach (int help in new[] { Mind.Ev.Stroke, Mind.Ev.TapPlay, Mind.Ev.TaskDone }) {
                    if (help == Mind.Ev.TaskDone && key != "sad_story") continue;       // a finished task is good news, but nobody to sit with and nothing to play
                    if (help == Mind.Ev.TapPlay && key == "hair_bad") continue;         // cross, she wants to be soothed, not played with
                    time[0] = morning.AddHours(1); Mind low = alive(k, 4);
                    low.OwnLife = false; low.Come(key);
                    for (int i = 0; i < 6; i++) low.Advance(60, Mind.Doing.Present);
                    int band = low.Feeling, joy = low.Get(Mind.Joy);
                    low.Feel(help);
                    Check(band >= Mind.Band.Bored && band != Mind.Band.Tired && low.Feeling != band && low.OwnMoment < 0 && low.Get(Mind.Joy) > joy + 5, "a stroke, a game or good news turns a low mood of her own (" + key + ", " + help + ", personality " + k + ": " + Mind.Band.English[band] + " -> " + Mind.Band.English[low.Feeling] + ")");
                    bool back = false;
                    for (int i = 0; i < 15; i++) { low.Advance(60, Mind.Doing.Present); if (low.Feeling == band) back = true; }
                    Check(!back, "and it does not come straight back (" + key + ", " + help + ", personality " + k + ")");
                }
        // Kept between runs: she goes on where she was, and the stories told are remembered; a damaged entry is refused whole.
        {
            time[0] = morning;
            Mind kept = alive(Mind.Timid, 21);
            LiveDay(kept, time, 64, null); kept.Put(Mind.Energy, 20);       // rested: at the edge of being tired the word itself is not kept, only the levels are
            kept.Come("old_song"); kept.Begin(Scenes.Find("calm_book"), 5000000); kept.Begin(Scenes.Find("aff_glance"), 5200000);
            kept.OwnLife = false; kept.Advance(300, Mind.Doing.Present); kept.OwnLife = true;       // no other moment of her own in these five minutes
            string mood = kept.Serialize(), life = kept.SerializeLife(5500000);
            Mind next = alive(Mind.Timid, 99);
            next.Restore(mood);
            Check(next.RestoreLife(life, 1000) && Same(kept, next) && next.Feeling == kept.Feeling && next.OwnMoment == kept.OwnMoment && next.Why() == kept.Why() && next.SerializeLife(1000) == life, "her own life goes on after a restart");
            Mind evening = alive(Mind.Timid, 98);
            time[0] = time[0].AddHours(3); evening.Restore(mood);
            Check(evening.RestoreLife(life, 1000) && evening.OwnMoment < 0, "three hours later the moment has passed");
            time[0] = time[0].AddHours(-3);
            string good = next.SerializeLife(1000); bool refused = true;
            for (int i = 0; i < life.Length; i++) {
                if (next.RestoreLife(life.Remove(i, 1), 1000) || next.RestoreLife(life.Substring(0, i), 1000) || next.RestoreLife(life.Substring(0, i) + (life[i] == '7' ? '3' : '7') + life.Substring(i + 1), 1000)) refused = false;
            }
            foreach (string bad in new[] { null, "", " ", "1", "x y", life + " 1", "2" + life.Substring(1) }) if (next.RestoreLife(bad, 1000)) refused = false;
            Check(refused && next.SerializeLife(1000) == good, "a damaged entry of her own life is refused whole");
            // Saved at any second over the end of a moment, with the user there and away (away, the moment is let go of up to ten minutes late).
            foreach (int doing in new[] { Mind.Doing.Present, Mind.Doing.Away, Mind.Doing.Resting }) {
                time[0] = morning; Mind over = alive(Mind.Timid, 31); over.Come("old_song"); over.Advance(600, Mind.Doing.Present);
                bool loads = true, held = over.OwnMoment >= 0;
                for (int i = 0; i < 5400; i++) {
                    time[0] = time[0].AddSeconds(1); over.Advance(1, doing);
                    if (i % 7 == 0 && !alive(Mind.Timid, 97).RestoreLife(over.SerializeLife(5000000), 1000)) loads = false;
                }
                Check(held && loads, "her own life can be read again whenever it was written (" + doing + ")");
            }
            Check(mood.Split(' ').Length == 13 && mood.StartsWith("3 ", StringComparison.Ordinal) && mood.IndexOf('=') < 0 && life.IndexOf('=') < 0, "the older entry keeps its format, for the versions before this one");
        }
        Say("her own life ok: " + Mind.Moments.Length + " moments");
    }

    /// <summary>AzusaTest.exe mood [0-6|all] [productive|ignored|poked|gaming|failing|restart] : her levels over a scripted day, every half hour and whenever her feeling changes, with the reason the panel gives.</summary>
    static void MoodDay(string who, string scenario) {
        for (int k = 0; k < Mind.Personalities.Length; k++) {
            int only;
            if (who != "all" && (!int.TryParse(who, out only) || only != k)) continue;
            var time = new[] { new DateTime(2026, 1, 5, 8, 0, 0) };
            Mind mind = NewMind(k, time);
            mind.OwnLife = true;
            int shown = -1;
            var bands = new int[8];
            Say("personality " + k + ", " + scenario);
            Say("time   feeling  leaning       mood energy irk company boredom bond  why");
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
                if (of % 30 == 0 || mind.Feeling != shown)
                    Say(string.Format("{0:00}:{1:00}  {2,-8} {3,-13} {4,4} {5,6} {6,3} {7,7} {8,7} {9,4}  {10}: {11}", hour % 24, of, Mind.Band.English[mind.Feeling], Mind.Family.English[mind.Best(doing == Mind.Doing.Working)],
                        mind.Get(Mind.Joy), mind.Get(Mind.Energy), mind.Get(Mind.Irk), mind.Get(Mind.Company), mind.Get(Mind.Boredom), mind.Get(Mind.Bond), mind.WhyKey, mind.Why()));
                shown = mind.Feeling;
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
                Say(string.Format("closed for the night, started at 08:00: {0}, mood {1}, energy {2}, company {3}, hello: {4}", Mind.Band.English[next.Feeling], next.Get(Mind.Joy), next.Get(Mind.Energy), next.Get(Mind.Company), Act.Names[next.Welcome(0)]));
            }
            Say("");
        }
    }

    /// <summary>A pull along the ground makes her walk; anything steeper lifts her.</summary>
    static void Pulls() {
        Check(Azusa.Level(40, 0) && Azusa.Level(-40, 0) && Azusa.Level(40, 12) && Azusa.Level(-60, -20) && Azusa.Level(40, 26) && Azusa.Level(-40, -28), "a level pull, either way, is walking, also when the hand slants a little");
        Check(!Azusa.Level(0, 40) && !Azusa.Level(0, -40) && !Azusa.Level(30, 30) && !Azusa.Level(-30, 25) && !Azusa.Level(40, -34), "up, down and diagonal pulls lift her");
        // The speed of the hand when she is let go, on a quiet computer, on a busy one, and after a rest.
        var times = new long[16]; var points = new Point[16]; double vx, vy; int count = 0;
        for (int i = 0; i < 40; i++, count++) { times[count % 16] = 1000 + i * 8; points[count % 16] = new Point(-i * 12, i * 4); }
        Check(Azusa.Swing(times, points, count, 1314, out vx, out vy) && Math.Abs(vx + 1.5) < .01 && Math.Abs(vy - .5) < .01, "the hand's speed is read, also after the trail has come round");
        Check(!Azusa.Swing(times, points, count, 1312 + 81, out vx, out vy), "a hand that has come to rest throws nothing");
        times[0] = 1000; times[1] = 1140; points[0] = new Point(0, 0); points[1] = new Point(280, 0);
        Check(Azusa.Swing(times, points, 2, 1200, out vx, out vy) && Math.Abs(vx - 2) < .01, "moves that come far apart (a busy computer) are still a throw");
        Check(!Azusa.Swing(times, points, 1, 1001, out vx, out vy), "one move alone is no throw");
        Check(!Azusa.Swing(new long[] { 1000, 1001 }, new[] { new Point(0, 0), new Point(1, 0) }, 2, 1020, out vx, out vy), "one pixel in one millisecond is no throw");
        times[2] = 1141; points[2] = new Point(281, 0);
        Check(Azusa.Swing(times, points, 3, 1150, out vx, out vy) && Math.Abs(vx - 281 / 141.0) < .01, "two moves a moment apart after a stall do not decide it");
        foreach (string key in new[] { "morning", "noon", "evening", "night", "late", "back", "start", "done", "done5", "fail", "fail_cross", "waiting", "stroke", "heart", "annoyed", "shaken", "carry",
            "sleep", "wake", "bored", "break", "music", "battery", "plugged", "unplugged", "charged", "typing", "curious", "sit", "held", "game", "watch", "copy", "cut", "paste", "moved", "copy_line", "cut_line", "paste_pair", "paste_line", "burst", "read", "shot", "caught", "died", "died_funny", "ally_kill", "ally_died", "their_objective", "turret", "turret_lost", "aced", "kill", "streak", "ace", "assist", "objective", "objective_big", "gg", "won", "lost", "milestone",
            "offline", "limit", "inhibitor", "inhibitor_lost", "died_flash", "double", "revived", "recall", "healed", "item", "level6", "level11", "level16", "farm", "survived", "objective_dragon", "objective_elder", "objective_baron", "objective_herald", "objective_grubs", "objective_atakhan", "online", "drive", "download", "headphones", "speakers", "birthday", "newyear", "eid", "ramadan", "missed", "relief", "sulk", "team_on", "team_one", "team_done" }) {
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
            using (var off = new Agents(false)) {
                File.AppendAllText(session, "{\"parentUuid\":null,\"isSidechain\":false,\"type\":\"user\",\"message\":{}}\n");
                bool heard = false; for (int i = 0; i < 10; i++) { Thread.Sleep(50); if (off.Poll(1000 + i * 3000) != 0) heard = true; }
                Check(!heard && !off.Busy, "turned off, she follows no session");
            }
            // A session file that its program still holds open: the folder's list lags behind, and what is in it is history all the same.
            string open = Path.Combine(codex, "rollout-open.jsonl");
            using (var writer = new FileStream(open, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete)) {
                byte[] old = System.Text.Encoding.ASCII.GetBytes("{\"timestamp\":\"2026-01-01T00:00:00Z\",\"type\":\"event_msg\",\"payload\":{\"type\":\"task_started\"}}\n{\"timestamp\":\"2026-01-01T00:00:00Z\",\"type\":\"event_msg\",\"payload\":{\"type\":\"task_complete\"}}\n");
                writer.Write(old, 0, old.Length); writer.Flush();
                using (var beside = new Agents()) { int told = 0; for (int i = 0; i < 12; i++) { Thread.Sleep(30); told |= beside.Poll(1000 + i * 3000); } Check(told == 0, "started beside an open session, she does not celebrate what is long done"); }
            }
            File.Delete(open);
            using (var agents = new Agents()) {
                long now = 1000;
                Func<int> wait = () => { int got = 0; for (int i = 0; i < 60 && got == 0; i++) { Thread.Sleep(50); got = agents.Poll(now += 50); } return got; };
                Check(agents.Poll(now) == 0 && !agents.Busy, "old history starts nothing");
                string[] kinds = { "task_started", "exec_approval_request", "task_complete", "task_started", "turn_aborted", "task_started", "error" };
                int[] expect = { Agents.Started, Agents.Waiting, Agents.Finished, Agents.Started, Agents.Stopped, Agents.Started, Agents.Failed };
                {   // The mark of a failed request may stand far along its line, after a long message.
                    string entry = "{\"parentUuid\":\"x\",\"isSidechain\":false,";
                    File.AppendAllText(session, entry + "\"type\":\"user\",\"message\":{}}\n"); Check(wait() == Agents.Started, "a prompt starts a task");
                    File.AppendAllText(session, entry + "\"message\":{\"content\":\"" + new string('m', 900) + "\"},\"isApiErrorMessage\":true,\"type\":\"assistant\"}\n");
                    Check(wait() == Agents.Failed && !agents.Busy, "a failed request is seen wherever it says so");
                }
                {   // Claude's allowance is used up: not a failure of the task. It stops the session and the helpers it was waiting for.
                    string entry = "{\"parentUuid\":\"x\",\"isSidechain\":false,", asks = entry + "\"type\":\"user\",\"message\":{}}\n",
                        limit = entry + "\"message\":{\"content\":\"" + new string('m', 900) + "\"},\"error\":\"rate_limit\",\"isApiErrorMessage\":true,\"type\":\"assistant\"}\n",
                        helpers = Path.Combine(session.Substring(0, session.Length - ".jsonl".Length), "subagents");
                    Directory.CreateDirectory(helpers);
                    File.WriteAllText(Path.Combine(helpers, "agent-limit.meta.json"), "{}"); File.WriteAllText(Path.Combine(helpers, "agent-limit.jsonl"), "{}\n");
                    File.AppendAllText(session, asks); Check(wait() == Agents.Started, "a prompt before the limit");
                    File.AppendAllText(session, entry + "\"message\":{\"content\":[{\"type\":\"tool_use\",\"name\":\"Agent\"}],\"stop_reason\":\"tool_use\"},\"type\":\"assistant\"}\n");
                    File.AppendAllText(session, entry + "\"message\":{\"content\":[],\"stop_reason\":\"end_turn\"},\"type\":\"assistant\"}\n");
                    int handed = 0; for (int i = 0; i < 80 && handed == 0; i++) { Thread.Sleep(50); handed = agents.Poll(now += 400); }
                    Check(handed == Agents.Handed && agents.Busy && agents.Helpers == 1, "its turn ends while a helper works on (" + handed + ", " + agents.Helpers + ")");
                    File.AppendAllText(session, limit);
                    Check(wait() == Agents.Limited && !agents.Busy && agents.Helpers == 0, "the used-up allowance is told as that, and its helpers are not waited for");
                    File.AppendAllText(session, asks);
                    Check(wait() == 0 && !agents.Busy, "what is written right after the limit starts nothing");
                    now += agents.LimitHushMs;
                    File.AppendAllText(session, asks); Check(wait() == Agents.Started, "a prompt later is tried again");
                    File.AppendAllText(session, limit); Check(wait() == Agents.Stopped && !agents.Busy, "running into the limit again soon after is not told twice");
                    now += agents.LimitTellMs;
                    File.AppendAllText(session, asks); Check(wait() == Agents.Started, "a prompt much later");
                    File.AppendAllText(session, limit); Check(wait() == Agents.Limited && !agents.Busy, "and the limit is told again");
                    Directory.Delete(helpers, true);
                    now += agents.LimitHushMs;      // the checks after this one write to the same session
                }
                {   // Half a line at the end of a file is no answer to a question.
                    string asking = Path.Combine(codex, "rollout-ask.jsonl"), line = "{\"timestamp\":\"2026-01-01T00:00:00Z\",\"type\":\"event_msg\",\"payload\":{\"type\":\"";
                    File.WriteAllText(asking, line + "task_started\"}}\n"); Check(wait() == Agents.Started, "a task that will ask");
                    File.AppendAllText(asking, line + "exec_approval_request\"}}\n{\"timest"); Check(wait() == Agents.Waiting, "it asks");
                    for (int i = 0; i < 20; i++) { Thread.Sleep(20); agents.Poll(now += 400); }
                    Check(agents.Asking, "half a line is not an answer");
                    File.AppendAllText(asking, "amp\":0}\n" + line + "task_complete\"}}\n"); Check(wait() == Agents.Finished && !agents.Asking, "and it ends as usual");
                }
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
                File.WriteAllText(Path.Combine(root, "off.zip.crdownload"), "x");
                things.Take(now += 50, false, false);
                File.Move(Path.Combine(root, "off.zip.crdownload"), Path.Combine(root, "off.zip"));
                bool heard = false; for (int i = 0; i < 10; i++) { Thread.Sleep(50); if (things.Take(now += 50, false, false) != 0) heard = true; }
                Check(!heard && !seen(Happenings.Downloaded), "turned off, downloads are not watched, and nothing is told later");
                File.WriteAllText(Path.Combine(root, "big.zip.crdownload"), "x");
                File.WriteAllText(Path.Combine(root, "notes.txt"), "x");
                File.Move(Path.Combine(root, "notes.txt"), Path.Combine(root, "notes2.txt"));
                Check(!seen(Happenings.Downloaded), "an ordinary rename is not a download");
                File.Move(Path.Combine(root, "big.zip.crdownload"), Path.Combine(root, "big.zip"));
                Check(seen(Happenings.Downloaded), "a finished download is noticed");
                File.WriteAllText(Path.Combine(root, "~WRD0001.tmp"), "x");
                File.Move(Path.Combine(root, "~WRD0001.tmp"), Path.Combine(root, "report.docx"));
                Check(!seen(Happenings.Downloaded), "Word saving a document is not a download");
                for (int i = 0; i < 5; i++) things.Post(Happenings.Downloaded);
                things.Post(Happenings.Won);
                Check(things.Take(now += 50) == Happenings.Downloaded && things.Take(now += 50) == Happenings.Won && things.Take(now += 50) == 0, "several of a kind at once are told once, and hide nothing behind them");
                things.Post(Happenings.Killed); things.Post(Happenings.Asked); things.Post(Happenings.Won); things.Forget();
                Check(things.Take(now += 50) == Happenings.Asked && things.Take(now += 50) == 0, "after a pause only the open question is left");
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
            string beside = Path.Combine(root, "Azusa.exe");        // a fork that is really there
            File.WriteAllText(beside, "");
            string other = ClaudeHook.Apply(sample, true, beside), both = ClaudeHook.Apply(other, true, exe);
            Check(both != other && ClaudeHook.Apply(both, false, exe) == other, "a fork's line stays when this one's comes and goes");
            Check(plain.Contains("\u0639\u0631\u0628\u064A \\\"q\\\" \\\\ \\n") && plain.Contains("\"ratio\": 1.5") && plain.Contains("\"none\": null") && plain.Contains("\"list\": []"), "other values survive");
            Check(ClaudeHook.Apply("{}", false, exe).Trim() == "{}" && ClaudeHook.Apply(ClaudeHook.Apply("{}", true, exe), false, exe).Trim() == "{}", "an empty file stays empty");
            // The setup's box: put in at the first start, once; what the user turns off or takes out stays out.
            string home = Path.Combine(root, "claude-home"), its = Path.Combine(home, "settings.json"), was = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR");
            Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR", home);
            try {
                var own = new Settings(Path.Combine(root, "own.txt"));
                own.Set("claude", 1); Check(!ClaudeHook.Start(own, exe) && !Directory.Exists(home) && own.Text("claude", "") == "1", "no Claude Code here: nothing is made, and it is tried again");
                Directory.CreateDirectory(home); File.WriteAllText(its, sample);
                own.Set("claude", ""); Check(!ClaudeHook.Start(own, exe) && File.ReadAllText(its) == sample, "nobody was asked: Claude Code's settings stay as they are");
                own.Set("claude", 0); Check(!ClaudeHook.Start(own, exe) && File.ReadAllText(its) == sample, "turned off: they stay as they are");
                own.Set("claude", 1); own.Set("helpers", false); Check(!ClaudeHook.Start(own, exe) && File.ReadAllText(its) == sample, "she does not follow Claude Code: no notice either"); own.Set("helpers", true);
                own.Frozen = true; Check(!ClaudeHook.Start(own, exe) && File.ReadAllText(its) == sample, "a run that saves nothing changes nothing"); own.Frozen = false;
                Check(ClaudeHook.Start(own, exe) && File.ReadAllText(its) == with && own.Text("claude", "") == "2", "the setup's box: the line goes in at the start");
                Check(ClaudeHook.Start(own, exe) && File.ReadAllText(its) == with, "and only once");
                File.WriteAllText(its, "{ broken"); Check(!ClaudeHook.Start(own, exe) && File.ReadAllText(its) == "{ broken" && own.Text("claude", "") == "2", "a file that cannot be read is left alone and proves nothing");
                File.WriteAllText(its, sample); Check(!ClaudeHook.Start(own, exe) && File.ReadAllText(its) == sample && own.Text("claude", "") == "0" && !ClaudeHook.Start(own, exe), "taken out by hand: it is not put back");
                File.Delete(its); own.Set("claude", 2); Check(ClaudeHook.Start(own, exe) && File.Exists(its), "Claude Code installed anew: the line comes back");
                // Somebody else saves in the very moment between reading and writing.
                File.WriteAllText(its, sample); int turns = 0;
                ClaudeHook.Meanwhile = () => { if (turns++ == 0) File.WriteAllText(its, sample.Replace("\"model\":\"x\"", "\"model\":\"y\"")); };
                Check(ClaudeHook.Set(true, exe) == null && turns == 2 && File.ReadAllText(its) == with.Replace("\"x\"", "\"y\""), "a change made meanwhile is kept, and the line is in");
                File.WriteAllText(its, sample); turns = 0;
                ClaudeHook.Meanwhile = () => { File.WriteAllText(its, sample + new string(' ', ++turns)); };
                Check(ClaudeHook.Set(true, exe) != null && File.ReadAllText(its) == sample + new string(' ', turns) && !File.Exists(its + ".azusa-tmp"), "a file that never rests is left to the others");
                File.WriteAllText(its, sample); turns = 0;
                ClaudeHook.Meanwhile = () => { File.WriteAllText(its, "{ half"); };
                Check(ClaudeHook.Set(true, exe) != null && File.ReadAllText(its) == "{ half" && !File.Exists(its + ".azusa-tmp"), "one that is only half saved is left alone, and nothing of hers stays beside it");
                File.Delete(its); turns = 0;
                ClaudeHook.Meanwhile = () => { if (turns++ == 0) File.WriteAllText(its, sample); };
                Check(ClaudeHook.Set(true, exe) == null && File.ReadAllText(its) == with, "nor is one written over that came just then");
            } finally { ClaudeHook.Meanwhile = null; Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR", was); }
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

    /// <summary>What happened while nobody could see an answer: told afterwards, once, and of the same thing only the newest. No window is shown.</summary>
    static void HeldNews() {
        string dir = Path.Combine(Path.GetTempPath(), "azusa-held-" + Process.GetCurrentProcess().Id);
        Directory.CreateDirectory(dir);
        try { foreach (string wrong in Azusa.TryHeld(dir)) Check(false, "held news: " + wrong); }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
        Say("held news ok");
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
            // Held by another program just now, it is not an empty one: nothing in it is written over.
            File.WriteAllText(path, "days=40\r\n");
            Settings held;
            using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) held = new Settings(path);
            held.Set("days", 1); held.Save();
            Check(held.Unread && !new Settings(path).Unread && !new Settings(path + ".none").Unread, "it is known that what the user chose could not be read");
            Check(!held.Watch("events") && new Settings(path).Watch("events") && new Settings(path + ".none").Watch("music"), "nothing is watched while it is not known whether the user turned it off");
            Check(held.Frozen && new Settings(path).Int("days", 0, 0, 1000) == 40, "a settings file that cannot be read is left as it is");
            using (var busy = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
                var free = new Thread(() => { Thread.Sleep(250); busy.Dispose(); }); free.Start();
                held = new Settings(path); free.Join();
            }
            Check(!held.Frozen && held.Int("days", 0, 0, 1000) == 40, "one that is busy for a moment is waited for");
            // What cannot be written is known, nothing is left lying about, and it is over with the next save that works.
            Log.Off = true;
            try {
                held.Set("days", 41); File.SetAttributes(path, FileAttributes.ReadOnly); held.Save();
                Check(held.Losing && !File.Exists(path + ".tmp") && new Settings(path).Int("days", 0, 0, 1000) == 40, "a file that cannot be written: she knows it");
                File.SetAttributes(path, FileAttributes.Normal); held.Save();
                Check(!held.Losing && new Settings(path).Int("days", 0, 0, 1000) == 41, "and it is over as soon as it can");
            } finally { Log.Off = false; File.SetAttributes(path, FileAttributes.Normal); }
            var before = Thread.CurrentThread.CurrentCulture;
            try {
                Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("ar-SA");
                Check(Settings.DayText(new DateTime(2026, 12, 25)) == "2026-12-25" && Settings.DayOf("2026-12-25") == new DateTime(2026, 12, 25), "a day is kept alike under every calendar");
                Check(Settings.DayOf("1448-07-16") == DateTime.MinValue && Settings.DayOf("") == DateTime.MinValue, "a day in another calendar is no day");
            } finally { Thread.CurrentThread.CurrentCulture = before; }
            foreach (string broken in new[] { "{ \"key\": \"sk-secret\" // mine\n }", "{ \"key\": \"sk-secret\" \"b\": 1 }", "{ \"key\": \"sk-secret", "[\"sk-secret\"" }) {
                string told = null;
                try { ClaudeHook.Apply(broken, true, "C:\\x\\Azusa.exe"); } catch (FormatException error) { told = error.Message; }
                Check(told != null && told.IndexOf("secret", StringComparison.Ordinal) < 0, "what is wrong with settings.json is told without showing what is in it");
            }
        } finally { File.Delete(path); }
        Say("settings ok");
    }

    /// <summary>The background decoder keeps up with 24 fps and its cache stays inside the budget.</summary>
    static void Decoder() {
        var clips = new Clip[Act.Count + 1];
        for (int k = 1; k <= Act.Count; k++) clips[k] = k > Act.Files ? clips[Act.Source(k)] : Open(k);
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
            // A short movement out of the clip that has just played finds its frames there.
            int[] piece = { Player.Key(Act.Glance, 60), Player.Key(Act.Glance, 61) };
            player.Want(piece, 2);
            // Both of them, and whatever was being decoded when they were asked for: on a busy machine either can be the last to come.
            for (int i = 0; i < 400 && !(player.Paint(Player.Key(Act.Idle, 60), canvas, out top, out headX) && player.Paint(Player.Key(Act.Idle, 61), canvas, out top, out headX)); i++) Thread.Sleep(10);
            for (int i = 0, last = -1; i < 20 && last != player.CachedFrames; i++) { last = player.CachedFrames; Thread.Sleep(200); }
            int kept = player.CachedFrames; double before = arrived;
            piece[0] = Player.Key(Act.Idle, 60); piece[1] = Player.Key(Act.Idle, 61);
            player.Want(piece, 2); Thread.Sleep(60);
            Check(player.Paint(Player.Key(Act.Glance, 60), canvas, out top, out headX) && player.CachedFrames == kept && arrived == before, "a clip and a piece of it share their frames in memory");
            player.Forget(); Thread.Sleep(150);
            Check(player.CachedFrames == 0 && player.CachedBytes == 0, "unseen, she gives her frames back and prepares none");
            player.Want(piece, 2);
            for (int i = 0; i < 400 && player.CachedFrames < 2; i++) Thread.Sleep(10);
            Check(player.Paint(piece[0], canvas, out top, out headX), "seen again, her frames are prepared again");
            player.Resize(200, 300);
            Check(player.CachedFrames == 0, "resize empties the cache");
            Say("decoder ok: " + shown + "/96 frames shown in real time (" + player.DecodeMs.ToString("0") + " ms per frame, step " + player.Step(watch.ElapsedMilliseconds) + ")");
        }
        // Much was held, and then little: the difference goes back to the computer.
        using (var player = new Player(clips, 160L << 20, Stopwatch.StartNew(), () => { })) {
            player.Resize(768, 1152);
            int[] many = new int[170]; for (int i = 0; i < many.Length; i++) many[i] = Player.Key(Act.Idle, i);
            player.Want(many, many.Length);
            for (int i = 0; i < 1500 && player.CachedBytes < 80L << 20 && player.CachedFrames < many.Length; i++) Thread.Sleep(10);
            long most = player.CachedBytes;
            Check(most > 64L << 20 && !player.Slack, "a clip is held whole (" + (most >> 20) + " MB)");
            player.Want(new int[0], 0); player.Resize(200, 300); Thread.Sleep(150);
            long taken = GC.GetTotalMemory(false);
            Check(player.Slack, "at a small size most of it is no longer needed");
            player.Tidy();
            Check(!player.Slack && taken - GC.GetTotalMemory(false) > most / 2, "and is given back, once (" + (taken >> 20) + " to " + (GC.GetTotalMemory(false) >> 20) + " MB)");
        }
        foreach (Clip c in clips) if (c != null) c.Dispose();
    }

    /// <summary>The last frame of one clip, the cross-fade at a quarter, half and three quarters, and the first frames of the other: on white above, on dark below.</summary>
    static unsafe void Fade(int one, int two, int height, string output) {
        int w = height * 2 / 3;
        var shown = new System.Collections.Generic.List<byte[]>();
        using (Clip a = Open(one)) using (Clip b = Open(two)) using (var scratch = new Scratch()) {
            Func<Clip, int, byte[]> draw = (c, f) => { var canvas = new byte[w * height * 4]; Packed.From(c.Read(f, w, height, scratch), null).Draw(canvas); return canvas; };
            var left = Act.Played(one, a.Count, 1); var right = Act.Played(two, b.Count, 1);
            foreach (int back in new[] { 7, 4, 1 }) shown.Add(draw(a, left[Math.Max(0, left.Count - back)]));
            byte[] last = shown[2];
            for (int mix = 64; mix < 256; mix += 64) {
                byte[] next = draw(b, right[Math.Min(right.Count - 1, mix / 64)]), mixed = new byte[next.Length];       // the clip plays on under the fade: about one frame for each quarter
                fixed (byte* p = last, q = next, o = mixed) Azusa.Blend((uint*)p, (uint*)q, (uint*)o, w * height, mix);
                shown.Add(mixed);
            }
            foreach (int ahead in new[] { 4, 7, 10 }) shown.Add(draw(b, right[Math.Min(right.Count - 1, ahead)]));
        }
        using (var sheet = new Bitmap(w * shown.Count, height * 2, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(sheet)) {
            g.Clear(Color.White);
            using (var dark = new SolidBrush(Color.FromArgb(24, 24, 28))) g.FillRectangle(dark, 0, height, sheet.Width, height);
            for (int i = 0; i < shown.Count; i++)
                fixed (byte* p = shown[i]) using (var image = new Bitmap(w, height, w * 4, PixelFormat.Format32bppPArgb, (IntPtr)p)) { g.DrawImage(image, i * w, 0, w, height); g.DrawImage(image, i * w, height, w, height); }
            sheet.Save(output, ImageFormat.Png);
        }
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

    // How the player is. The game's older pages said none of this: left alone, these pages are not served at all.
    public double Clock = -1;       // the game's clock when it is later than the newest event
    public bool Raw;                // the spells' names in another language: only the raw name says Flash
    public bool Stated, Dead; public double Health = 1; public int Level = 1, Creeps, Deaths;
    public string SpellOne = "Flash", SpellTwo = "Ignite";
    public readonly System.Collections.Generic.List<int[]> Items = new System.Collections.Generic.List<int[]>();      // number and price
    string Mine() {
        if (!Stated) return "";
        var items = new System.Collections.Generic.List<string>();
        foreach (int[] item in Items) items.Add("{\"itemID\":" + item[0] + ",\"price\":" + item[1] + "}");
        return ",\"isDead\":" + (Dead ? "true" : "false") + ",\"scores\":{\"creepScore\":" + Creeps + ",\"deaths\":" + Deaths + "},\"items\":[" + string.Join(",", items.ToArray())
            + "],\"summonerSpells\":{\"summonerSpellOne\":{" + Spell(SpellOne) + "},\"summonerSpellTwo\":{" + Spell(SpellTwo) + "}}";
    }
    string Spell(string name) {
        return Raw ? "\"displayName\":\"Blitz\",\"rawDisplayName\":\"GeneratedTip_SummonerSpell_Summoner" + name + "_DisplayName\"" : "\"displayName\":\"" + name + "\"";
    }

    public string Fetch(string what) {
        if (!Up) throw new System.Net.WebException("refused");
        switch (what) {
            case "gamestats": return "{\"gameTime\":" + (Clock < 0 ? Time : Clock).ToString(System.Globalization.CultureInfo.InvariantCulture) + "}";
            case "activeplayer":
                if (!Stated) break;
                return "{\"level\":" + Level + ",\"championStats\":{\"currentHealth\":" + (Health * 1000).ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"maxHealth\":1000}}";
            case "eventdata": return "{\"Events\":[" + string.Join(",", events.ToArray()) + "]}";
            case "activeplayername": return "\"Azu#EUW\"";
            case "playerlist":
                if (!ListUp) throw new System.Net.WebException("not yet");
                return "[{\"riotId\":\"Azu#EUW\",\"riotIdGameName\":\"Azu\",\"riotIdTagLine\":\"EUW\",\"summonerName\":\"Azu\",\"team\":\"ORDER\"" + Mine() + "},"
                    + "{\"riotId\":\"Friend#EUW\",\"riotIdGameName\":\"Friend\",\"riotIdTagLine\":\"EUW\",\"summonerName\":\"Friend\",\"team\":\"ORDER\"},"
                    + "{\"riotId\":\"Foe#EUW\",\"riotIdGameName\":\"Foe\",\"riotIdTagLine\":\"EUW\",\"summonerName\":\"Foe\",\"team\":\"CHAOS\"}]";
        }
        throw new System.Net.WebException("no such page");
    }
}
