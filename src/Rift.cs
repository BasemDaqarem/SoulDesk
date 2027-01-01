using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

/// <summary>
/// League of Legends. While a match runs, the game itself serves a list of what has happened in it on
/// this computer (Riot's "Live Client Data", https://127.0.0.1:2999). This reads that list once a
/// second and passes on what concerns the player: the start, a death, a kill, a streak, the result.
/// Two more of its pages say how the player is: alive or dead, health, level, items, minions, and on
/// which key Flash is. Nothing is read from the game's memory and nothing leaves the machine.
/// </summary>
sealed class Rift : IDisposable {
    const int Port = 2999;
    const string Address = "https://127.0.0.1:2999/liveclientdata/";
    const int LostAfter = 6;
    readonly Action<int> post;
    readonly Func<string, string> fetch;
    readonly Func<bool> running;
    readonly GameKeys keys;             // null: the two keys are not watched (the user's choice)
    readonly System.Web.Script.Serialization.JavaScriptSerializer json = new System.Web.Script.Serialization.JavaScriptSerializer();
    readonly Dictionary<string, string> teams = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    volatile bool stop;
    string me, myName, myOldName, myTeam;
    int seen = -1, silent, looks, deaths;
    bool over;              // the result has been told: nothing more comes from this match
    double latest;          // game time of the newest event, in seconds

    /// <summary>A match is running and its event list answers.</summary>
    public volatile bool InGame;

    public Rift(Action<int> post, GameKeys keys = null) : this(post, Get, GameRunning, true, keys) { }

    /// <param name="fetch">Returns the answer of one of the game's local pages ("eventdata", "playerlist", ...), or throws.</param>
    /// <param name="threaded">False for the tests and the trial, which call Poll themselves.</param>
    public Rift(Action<int> post, Func<string, string> fetch, Func<bool> running, bool threaded, GameKeys keys = null) {
        this.post = post; this.fetch = fetch; this.running = running; this.keys = keys;
        Clock = keys != null ? (Func<long>)(() => keys.Now) : () => ticking.ElapsedMilliseconds;
        if (threaded) new Thread(Run) { IsBackground = true, Name = "rift" }.Start();
    }

    public void Dispose() { stop = true; }

    public static bool GameRunning() {
        var found = System.Diagnostics.Process.GetProcessesByName("League of Legends");
        foreach (var p in found) p.Dispose();
        return found.Length > 0;
    }

    void Run() {
        while (!stop) {
            bool there = false;
            try { there = Poll(); } catch (Exception error) { Log.Write("rift", error); }
            Thread.Sleep(there ? 1000 : 8000);
        }
    }

    /// <summary>One look at the game. Returns whether the game's program is running at all.</summary>
    public bool Poll() {
        bool there = false;
        try { there = running(); } catch (Exception) { }
        if (!there) { Leave(); return false; }
        if (over) return true;
        try { Step(); silent = 0; }
        catch (Exception) { if (++silent > LostAfter) Leave(); }       // loading screen, or the match is over: the list is not served
        return true;
    }

    /// <summary>The match is gone. If it was a real match and nobody said how it ended, that is still worth a word.</summary>
    void Leave() {
        if (InGame && latest >= 600) post(Happenings.Ended);
        InGame = false; over = false; me = myName = myOldName = myTeam = null; teams.Clear(); seen = -1; silent = 0; looks = 0; latest = 0; deaths = 0;
        Forget();
    }

    static string Get(string what) {
        if (!Served(Port)) throw new IOException("the game does not serve its list");
        return Fetch(Address + what);
    }

    /// <summary>
    /// Is it the game that answers on this port? Any program could sit there, and what it says would be believed. When Windows
    /// does not tell, it is taken for the game.
    /// </summary>
    static bool Served(int port) {
        List<int> owners = Listeners(port);
        if (owners == null) return true;
        foreach (int id in owners)
            try {
                // Asked three times a second during a match: the one process only, and remembered for some seconds.
                string name = Native.ProcessName((uint)id);
                if (name == null || (!name.StartsWith("League", StringComparison.OrdinalIgnoreCase) && !name.StartsWith("Riot", StringComparison.OrdinalIgnoreCase))) return false;
            } catch (ArgumentException) { return false; } catch (InvalidOperationException) { return false; }        // gone again
        return owners.Count > 0;
    }

    [DllImport("iphlpapi.dll")] static extern int GetExtendedTcpTable(IntPtr table, ref int size, bool sorted, int family, int kind, int reserved);

    /// <summary>The programs that wait for connections on a port of this computer, by their numbers; null when Windows does not tell.</summary>
    internal static List<int> Listeners(int port) {
        var found = new List<int>();
        foreach (int family in new[] { 2, 23 }) {                   // both kinds of address; a row of each, and where in it the port and the program are
            int row = family == 2 ? 24 : 56, portAt = family == 2 ? 8 : 20, ownerAt = family == 2 ? 20 : 52, size = 0;
            GetExtendedTcpTable(IntPtr.Zero, ref size, false, family, 3, 0);        // 3: those that listen, with their programs
            bool read = false;
            for (int tries = 0; tries < 4 && !read; tries++) {      // the table can grow between the two calls
                size += 1024;
                IntPtr table = Marshal.AllocHGlobal(size);
                try {
                    if (GetExtendedTcpTable(table, ref size, false, family, 3, 0) != 0) continue;
                    read = true;
                    for (int i = 0, rows = Marshal.ReadInt32(table); i < rows; i++) {
                        int at = 4 + i * row, raw = Marshal.ReadInt32(table, at + portAt);
                        if (((raw & 0xFF) << 8 | raw >> 8 & 0xFF) == port) found.Add(Marshal.ReadInt32(table, at + ownerAt));
                    }
                } finally { Marshal.FreeHGlobal(table); }
            }
            if (!read) return null;
        }
        return found;
    }

    const int MostBytes = 4 << 20, MostMs = 5000;      // the list of a long match is a small part of this

    internal static string Fetch(string address) {
        System.Net.ServicePointManager.SecurityProtocol |= (System.Net.SecurityProtocolType)3072;     // TLS 1.2
        var request = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(address);
        request.Timeout = 1500; request.ReadWriteTimeout = 1500; request.Proxy = null;
        request.AllowAutoRedirect = false;              // an answer that points elsewhere is not followed: she speaks to this computer only
        // The game signs this local server itself; it is accepted for this one address on this computer only.
        request.ServerCertificateValidationCallback = delegate { return true; };
        var clock = System.Diagnostics.Stopwatch.StartNew();
        using (var response = (System.Net.HttpWebResponse)request.GetResponse()) {
            if (response.StatusCode != System.Net.HttpStatusCode.OK) throw new IOException("answered " + (int)response.StatusCode);
            using (var from = response.GetResponseStream()) using (var all = new MemoryStream()) {
                var part = new byte[16384]; int n;
                while ((n = from.Read(part, 0, part.Length)) > 0) {
                    all.Write(part, 0, n);
                    if (all.Length > MostBytes || clock.ElapsedMilliseconds > MostMs) { request.Abort(); throw new IOException("an answer without end"); }
                }
                return Encoding.UTF8.GetString(all.GetBuffer(), 0, (int)all.Length).TrimStart('\uFEFF');
            }
        }
    }

    static string Text(Dictionary<string, object> map, string key) {
        object value;
        return map.TryGetValue(key, out value) && value != null ? value.ToString() : "";
    }

    /// <summary>Who the player is and who is on which side: the forms of each name that events may use.</summary>
    void Learn() {
        me = json.Deserialize<string>(fetch("activeplayername")) ?? "";
        int hash = me.IndexOf('#');
        myName = hash > 0 ? me.Substring(0, hash) : me;
        var players = json.DeserializeObject(fetch("playerlist")) as object[];
        if (players == null) return;
        teams.Clear();
        foreach (object entry in players) {
            var player = entry as Dictionary<string, object>;
            if (player == null) continue;
            string id = Text(player, "riotId"), name = Text(player, "riotIdGameName"), old = Text(player, "summonerName"), team = Text(player, "team");
            foreach (string form in new[] { id, name, old })
                if (form.Length > 0) teams[form] = teams.ContainsKey(form) && !Same(teams[form], team) ? "" : team;      // the same name on both sides tells nothing
            bool mine = Same(id, me) || Same(name + "#" + Text(player, "riotIdTagLine"), me) || Same(old, me) || (id.Length == 0 && Same(name, myName));
            if (!mine) continue;
            if (name.Length > 0) myName = name;
            myOldName = old; myTeam = team;
        }
    }

    static bool Same(string a, string b) { return a.Length > 0 && string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
    bool Me(string name) { return me != null && me != "Spectator" && (Same(name, me) || Same(name, myName ?? "") || Same(name, myOldName ?? "")); }
    /// <summary>The player, or someone on the player's side.</summary>
    bool Ours(string name) {
        string team;
        return Me(name) || (myTeam != null && teams.TryGetValue(name, out team) && Same(team, myTeam));
    }
    /// <summary>Someone known to be on the other side.</summary>
    bool Theirs(string name) {
        string team;
        return myTeam != null && !Me(name) && teams.TryGetValue(name, out team) && team.Length > 0 && !Same(team, myTeam);
    }
    static bool Number(Dictionary<string, object> e, string key, out double value) {
        object o; value = 0;
        if (!e.TryGetValue(key, out o) || o == null) return false;
        try { value = Convert.ToDouble(o, CultureInfo.InvariantCulture); return true; }
        catch (FormatException) { return false; } catch (InvalidCastException) { return false; }
    }

    /// <summary>When several things happen in the same second, she answers the one that matters most.</summary>
    static int Rank(int what) {
        switch (what) {
            case Happenings.Won: case Happenings.Lost: return 9;
            case Happenings.GameStart: case Happenings.Ace: case Happenings.Streak: return 8;
            // The player's own death comes before the player's kill, and before the wipe it completed: else she would not fall at all.
            case Happenings.Died: case Happenings.DiedFunny: case Happenings.DiedFlashed: return 7;
            case Happenings.Aced: return 6;
            case Happenings.BigObjective: return 5;
            case Happenings.Double: return 4;
            case Happenings.Killed: return 3;
            case Happenings.Objective: case Happenings.Assist: case Happenings.AllyKill: case Happenings.AllyDied:
            case Happenings.TheirObjective: case Happenings.Turret: case Happenings.TurretLost: return 1;
        }
        return 0;
    }

    void Step() {
        var data = json.DeserializeObject(fetch("eventdata")) as Dictionary<string, object>;
        object list;
        if (data == null || !data.TryGetValue("Events", out list)) throw new InvalidDataException();
        var events = list as object[] ?? new object[0];
        if ((me == null || myTeam == null) && looks++ % 5 == 0)
            try { Learn(); } catch (Exception) { }      // asked again later: without it nothing is "mine"
        bool joining = !InGame, ended = false;
        int best = 0;
        Keys();
        foreach (object entry in events) {
            var e = entry as Dictionary<string, object>;
            double id, time;
            if (e == null || !Number(e, "EventID", out id)) continue;
            if (Number(e, "EventTime", out time)) latest = Math.Max(latest, time);
            if ((int)id <= seen) continue;
            seen = (int)id;
            int what = Meaning(e);
            if (what == Happenings.Won || what == Happenings.Lost) ended = true;
            if (what != 0 && Rank(what) >= Rank(best)) best = what;
        }
        if (joining) {      // first sight of this match: what already happened is not acted out again
            if (ended) { over = true; return; }
            InGame = true; Match = System.Threading.Interlocked.Increment(ref matches);
            Player(true);
            // ... unless it has only just begun. The newest event can be old in a match where nothing has happened yet: the game's clock says.
            double clockNow = GameTime();
            if (events.Length > 0 && latest < 90 && (clockNow < 0 || clockNow < 150)) post(Happenings.GameStart);
            return;
        }
        if (ended) { over = true; InGame = false; Forget(); }
        if (best != 0) post(best);
        if (!ended) Player(false);
    }

    // ------------------------------------------------------------------ how the player is

    /// <summary>The player is dead and waits to come back.</summary>
    static int matches;
    /// <summary>A number of its own for the match that is followed.</summary>
    public volatile int Match;
    public volatile bool Dead;
    /// <summary>The game says whether the player is dead. An older one does not: then nobody waits for them to come back.</summary>
    public volatile bool TellsDead;
    /// <summary>The player's health in hundredths, or -1 when the game does not say.</summary>
    public volatile int Health = -1;
    /// <summary>The last thing the player's side took: "dragon", "elder", "baron", "herald", "grubs", "atakhan".</summary>
    public volatile string Objective;
    /// <summary>What fell last, on either side: "turret" or "inhibitor".</summary>
    public volatile string Structure;
    /// <summary>The key Flash is on, chosen by the user: 0 lets the game say.</summary>
    public volatile int FlashChoice;
    /// <summary>The key Flash is on in this match (GameKeys.D or F), or 0 when the player does not have it.</summary>
    public int FlashKey { get; private set; }

    const long HomeMs = 6000, FlashMs = 5000, LookAgoMs = 1500, FlashAgainMs = 4 * 60000, RecallAgainMs = 30000, RecallFreshMs = 90000,
        HealAgainMs = 45000, AfterRevivalMs = 20000, CloseCallMs = 8000;
    static readonly System.Diagnostics.Stopwatch ticking = System.Diagnostics.Stopwatch.StartNew();
    /// <summary>The clock of the two keys, or one of her own. Replaceable in the checks.</summary>
    public Func<long> Clock;
    bool primed;                        // the player's state has been read once in this match: from then on a change is news
    int level, farm;
    readonly HashSet<int> items = new HashSet<int>();
    long flashSeen = -1, flashUsed = -1, recallSeen = -1, recallTold = -1, healedAt = -1, revivedAt = -1, lowSince = -1;
    double before = -1, riseFrom; int rising;
    double homeLow = 2; bool homeDone = true;       // the lowest health since the key for home, and whether that way home has had its potion
    bool closeCall;

    void Forget() {
        Dead = false; TellsDead = false; Health = -1; Objective = null; FlashKey = 0; primed = false; level = farm = 0; items.Clear();
        flashSeen = flashUsed = recallSeen = recallTold = healedAt = revivedAt = lowSince = -1; before = -1; rising = 0; closeCall = false; homeLow = 2; homeDone = true;
        if (keys != null) keys.Watch(false, 0);
    }

    /// <summary>
    /// The two keys. Flash counts when the player is alive and has it, and when its key was not pressed in the four
    /// minutes before (it could not have been ready). The key for home counts when the player is alive, once in half a minute.
    /// </summary>
    void Keys() {
        if (keys == null) return;
        long flash = keys.FlashAt, recall = keys.RecallAt;
        if (flash >= 0 && flash != flashSeen) {
            flashSeen = flash;
            if (!Dead && FlashKey != 0 && (flashUsed < 0 || flash - flashUsed >= FlashAgainMs)) flashUsed = flash;
        }
        if (recall >= 0 && recall != recallSeen) {
            recallSeen = recall;
            if (!Dead && InGame && (recallTold < 0 || recall - recallTold >= RecallAgainMs)) { recallTold = recall; homeLow = 2; homeDone = false; post(Happenings.Recall); }
        }
    }

    /// <summary>The game's own clock in seconds, or -1.</summary>
    double GameTime() {
        try {
            var stats = json.DeserializeObject(fetch("gamestats")) as Dictionary<string, object>;
            double seconds;
            if (stats != null && Number(stats, "gameTime", out seconds)) return seconds;
        } catch (Exception) { }
        return -1;
    }

    /// <summary>
    /// Flash was used a moment before this death. The news of a death can be a second old, and many a player hammers the key
    /// once more when they are already dead: so the game's clock says when the death was, and a press after it is no Flash
    /// (and is forgotten, or it would shut out the next real one for four minutes).
    /// </summary>
    bool JustFlashed(Dictionary<string, object> death) {
        if (keys == null || flashUsed < 0) return false;
        long now = Clock();
        if (now - flashUsed > FlashMs + LookAgoMs) return false;
        double at, clockNow;
        if (!Number(death, "EventTime", out at) || (clockNow = GameTime()) < 0) return true;
        long diedAt = now - (long)(Math.Max(0, clockNow - at) * 1000);
        if (flashUsed > diedAt + 250) { flashUsed = -1; return false; }
        return diedAt - flashUsed <= FlashMs;
    }

    /// <summary>The name shown is in the player's language; the other one is not.</summary>
    static bool IsFlash(Dictionary<string, object> spell) {
        return spell != null && (Text(spell, "displayName").IndexOf("Flash", StringComparison.OrdinalIgnoreCase) >= 0 || Text(spell, "rawDisplayName").IndexOf("Flash", StringComparison.OrdinalIgnoreCase) >= 0);
    }

    static Dictionary<string, object> Part(Dictionary<string, object> map, string key) {
        object value;
        return map != null && map.TryGetValue(key, out value) ? value as Dictionary<string, object> : null;
    }

    /// <summary>
    /// Reads how the player is, and tells what changed. Each page and each number stands for itself: one that is missing or
    /// has another shape silences only what depends on it. "joining": nothing that is found is news.
    /// </summary>
    void Player(bool joining) {
        if (me == null) return;
        long now = Clock();
        Dictionary<string, object> mine = null;
        try {
            var players = json.DeserializeObject(fetch("playerlist")) as object[];
            // By the whole name first: two players can share the part before the "#".
            if (players != null)
                foreach (bool whole in new[] { true, false }) {
                    foreach (object entry in players) {
                        var player = entry as Dictionary<string, object>;
                        if (player != null && (whole ? Me(Text(player, "riotId")) : Me(Text(player, "riotIdGameName")) || Me(Text(player, "summonerName")))) { mine = player; break; }
                    }
                    if (mine != null) break;
                }
        } catch (Exception) { }
        bool first = joining || !primed;
        if (mine != null) {
            // Flash: the first spell is on D, the second on F, unless the user said otherwise.
            var spells = Part(mine, "summonerSpells");
            bool one = IsFlash(Part(spells, "summonerSpellOne")), two = IsFlash(Part(spells, "summonerSpellTwo"));
            FlashKey = !one && !two ? 0 : FlashChoice != 0 ? FlashChoice : one ? GameKeys.D : GameKeys.F;
            if (keys != null) keys.Watch(true, FlashKey);

            object deadNow;
            if (mine.TryGetValue("isDead", out deadNow) && deadNow is bool) {
                bool dead = (bool)deadNow; TellsDead = true;
                if (!first && Dead && !dead) { revivedAt = now; post(Happenings.Revived); }
                Dead = dead;
            }
            var scores = Part(mine, "scores");
            double number;
            if (scores != null && first && Number(scores, "deaths", out number)) deaths = Math.Max(deaths, (int)number);      // the third death is the third of the match, not of her watching
            if (scores != null && Number(scores, "creepScore", out number)) {
                int fifties = (int)number / 50;
                if (!first && fifties > farm) post(Happenings.Farm);
                farm = Math.Max(farm, fifties);
            }
            object list;
            if (mine.TryGetValue("items", out list) && list is object[]) {
                bool bought = false;
                foreach (object entry in (object[])list) {
                    var item = entry as Dictionary<string, object>;
                    double id, price;
                    if (item == null || !Number(item, "itemID", out id)) continue;
                    // A finished item: the game gives the price of the whole thing, and nothing smaller costs this much.
                    if (items.Add((int)id) && !first && Number(item, "price", out price) && price >= FinishedPrice) bought = true;
                }
                if (bought) post(Happenings.Item);
            }
        }
        try {
            var active = json.DeserializeObject(fetch("activeplayer")) as Dictionary<string, object>;
            double number, health, most;
            if (active != null && Number(active, "level", out number)) {
                int reached = (int)number;
                if (!joining && level > 0) foreach (int step in new[] { 6, 11, 16 }) if (level < step && reached >= step) { post(Happenings.Level); break; }
                level = reached;
            }
            var stats = Part(active, "championStats");
            if (stats != null && Number(stats, "currentHealth", out health) && Number(stats, "maxHealth", out most) && most > 0) Feel(health / most, now, joining);
            else { Health = -1; before = -1; rising = 0; }
        } catch (Exception) { Health = -1; before = -1; rising = 0; }
        if (mine != null) primed = true;        // a list that did not come is not "nothing there": what it shows next time is not news either
    }
    const double FinishedPrice = 2200;
    /// <summary>The level she last heard of: 6, 11 or 16 right after its news.</summary>
    public int ReachedLevel { get { return level; } }

    /// <summary>
    /// Health. At the base it rises fast and evenly, second after second; a heal jumps once. So "filled up at the base" is: alive,
    /// from under 60 hundredths to 90 or more, rising for three seconds in a row by at least a tenth each (7 hundredths are
    /// enough when the key for home was pressed in the last minute and a half). And "a close call": under 15 hundredths, and
    /// still alive eight seconds later.
    /// </summary>
    void Feel(double share, long now, bool first) {
        Health = (int)Math.Round(share * 100);
        if (Dead || first || before < 0) { before = Dead ? -1 : share; rising = 0; lowSince = -1; closeCall = false; return; }
        bool home = recallTold >= 0 && now - recallTold <= RecallFreshMs;
        // The plain case: the key for home, and within a minute and a half health is full that was not. However it climbed.
        if (home && !homeDone) {
            homeLow = Math.Min(homeLow, share);
            if (share >= .9 && homeLow < .85 && now - recallTold >= HomeMs) {      // nobody is home sooner: the way takes eight seconds
                homeDone = true; rising = 0;
                if ((healedAt < 0 || now - healedAt >= HealAgainMs) && (revivedAt < 0 || now - revivedAt >= AfterRevivalMs)) { healedAt = now; post(Happenings.Healed); }
            }
        }
        if (share - before >= (home ? .07 : .10) - 1e-9) { if (rising++ == 0) riseFrom = before; }
        else if (share < .9) rising = 0;
        if (rising >= 3 && share >= .9 && riseFrom < .6) {
            rising = 0;
            if ((healedAt < 0 || now - healedAt >= HealAgainMs) && (revivedAt < 0 || now - revivedAt >= AfterRevivalMs)) { healedAt = now; post(Happenings.Healed); }
        }
        // A close call: under 15 hundredths once, and still alive eight seconds later, wherever health is by then.
        if (share < .15 && share > 0 && lowSince < 0) lowSince = now;
        if (lowSince >= 0 && !closeCall && now - lowSince >= CloseCallMs) { closeCall = true; post(Happenings.Survived); }
        if (share >= .4 && (closeCall || lowSince < 0 || now - lowSince >= CloseCallMs)) { lowSince = -1; closeCall = false; }
        before = share;
    }

    int Meaning(Dictionary<string, object> e) {
        string killer = Text(e, "KillerName");
        bool stolen = Same(Text(e, "Stolen"), "True");
        switch (Text(e, "EventName")) {
            case "GameStart": return Happenings.GameStart;
            case "ChampionKill":
                string victim = Text(e, "VictimName");
                // Dying is sad; but the third time, and the sixth, she cannot help laughing.
                // Every death is counted, the one after Flash too; but Flash wasted is the better joke.
                if (Me(victim)) { bool third = ++deaths % 3 == 0; return JustFlashed(e) ? Happenings.DiedFlashed : third ? Happenings.DiedFunny : Happenings.Died; }
                if (Me(killer)) return Happenings.Killed;
                object helpers;
                if (e.TryGetValue("Assisters", out helpers) && helpers is object[])
                    foreach (object helper in (object[])helpers) if (helper != null && Me(helper.ToString())) return Happenings.Assist;
                if (Ours(killer) && Theirs(victim)) return Happenings.AllyKill;
                return Ours(victim) && Theirs(killer) ? Happenings.AllyDied : 0;
            case "Multikill":
                double row;
                if (!Me(killer)) return 0;
                return Number(e, "KillStreak", out row) && (int)row == 2 ? Happenings.Double : Happenings.Streak;
            case "Ace": return myTeam == null || Text(e, "AcingTeam").Length == 0 ? 0 : Same(Text(e, "AcingTeam"), myTeam) ? Happenings.Ace : Happenings.Aced;
            case "BaronKill": if (Ours(killer)) Objective = "baron"; return Ours(killer) ? Happenings.BigObjective : Theirs(killer) ? Happenings.TheirObjective : 0;
            case "DragonKill":
                bool elder = Same(Text(e, "DragonType"), "Elder");
                if (Ours(killer)) Objective = elder ? "elder" : "dragon";
                return !Ours(killer) ? (Theirs(killer) ? Happenings.TheirObjective : 0) : stolen || elder ? Happenings.BigObjective : Happenings.Objective;
            case "HeraldKill": case "HordeKill": case "AtakhanKill":
                if (Ours(killer)) Objective = Text(e, "EventName") == "HeraldKill" ? "herald" : Text(e, "EventName") == "HordeKill" ? "grubs" : "atakhan";
                return !Ours(killer) ? (Theirs(killer) ? Happenings.TheirObjective : 0) : stolen ? Happenings.BigObjective : Happenings.Objective;
            case "TurretKilled": case "InhibKilled": Structure = Text(e, "EventName") == "InhibKilled" ? "inhibitor" : "turret"; return Ours(killer) ? Happenings.Turret : Theirs(killer) ? Happenings.TurretLost : 0;
            case "GameEnd":
                string result = Text(e, "Result");
                return Same(result, "Win") ? Happenings.Won : Same(result, "Lose") ? Happenings.Lost : 0;
        }
        return 0;
    }

    /// <summary>For "AzusaTest.exe lol": what can be read right now.</summary>
    public static string Probe() {
        if (!GameRunning()) return "League of Legends is not in a match (no game process).";
        var text = new StringBuilder("game process found.");
        foreach (string what in new[] { "activeplayername", "eventdata" }) {
            try { string body = Get(what); text.Append("\n" + what + ": " + (body.Length > 600 ? body.Substring(0, 600) + " ..." : body)); }
            catch (Exception error) { text.Append("\n" + what + ": " + error.Message); }
        }
        return text.ToString();
    }
}
