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
/// Nothing is read from the game's memory and nothing leaves the machine.
/// </summary>
sealed class Rift : IDisposable {
    const int Port = 2999;
    const string Address = "https://127.0.0.1:2999/liveclientdata/";
    const int LostAfter = 6;
    readonly Action<int> post;
    readonly Func<string, string> fetch;
    readonly Func<bool> running;
    readonly System.Web.Script.Serialization.JavaScriptSerializer json = new System.Web.Script.Serialization.JavaScriptSerializer();
    readonly Dictionary<string, string> teams = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    volatile bool stop;
    string me, myName, myOldName, myTeam;
    int seen = -1, silent, looks, deaths;
    bool over;              // the result has been told: nothing more comes from this match
    double latest;          // game time of the newest event, in seconds

    /// <summary>A match is running and its event list answers.</summary>
    public volatile bool InGame;

    public Rift(Action<int> post) : this(post, Get, GameRunning, true) { }

    /// <param name="fetch">Returns the answer of one of the game's local pages ("eventdata", "playerlist", ...), or throws.</param>
    /// <param name="threaded">False for the tests and the trial, which call Poll themselves.</param>
    public Rift(Action<int> post, Func<string, string> fetch, Func<bool> running, bool threaded) {
        this.post = post; this.fetch = fetch; this.running = running;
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
                using (var p = System.Diagnostics.Process.GetProcessById(id))
                    if (!p.ProcessName.StartsWith("League", StringComparison.OrdinalIgnoreCase) && !p.ProcessName.StartsWith("Riot", StringComparison.OrdinalIgnoreCase)) return false;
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
            case Happenings.Won: case Happenings.Lost: return 6;
            case Happenings.GameStart: case Happenings.Ace: return 5;
            case Happenings.Streak: case Happenings.Aced: return 4;
            case Happenings.Died: case Happenings.DiedFunny: case Happenings.BigObjective: return 3;
            case Happenings.Killed: return 2;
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
            InGame = true;
            if (events.Length > 0 && latest < 90) post(Happenings.GameStart);       // ... unless it has only just begun
            return;
        }
        if (ended) { over = true; InGame = false; }
        if (best != 0) post(best);
    }

    int Meaning(Dictionary<string, object> e) {
        string killer = Text(e, "KillerName");
        bool stolen = Same(Text(e, "Stolen"), "True");
        switch (Text(e, "EventName")) {
            case "GameStart": return Happenings.GameStart;
            case "ChampionKill":
                string victim = Text(e, "VictimName");
                // Dying is sad; but the third time, and the sixth, she cannot help laughing.
                if (Me(victim)) return ++deaths % 3 == 0 ? Happenings.DiedFunny : Happenings.Died;
                if (Me(killer)) return Happenings.Killed;
                object helpers;
                if (e.TryGetValue("Assisters", out helpers) && helpers is object[])
                    foreach (object helper in (object[])helpers) if (helper != null && Me(helper.ToString())) return Happenings.Assist;
                if (Ours(killer) && Theirs(victim)) return Happenings.AllyKill;
                return Ours(victim) && Theirs(killer) ? Happenings.AllyDied : 0;
            case "Multikill": return Me(killer) ? Happenings.Streak : 0;
            case "Ace": return myTeam == null || Text(e, "AcingTeam").Length == 0 ? 0 : Same(Text(e, "AcingTeam"), myTeam) ? Happenings.Ace : Happenings.Aced;
            case "BaronKill": return Ours(killer) ? Happenings.BigObjective : Theirs(killer) ? Happenings.TheirObjective : 0;
            case "DragonKill": return !Ours(killer) ? (Theirs(killer) ? Happenings.TheirObjective : 0) : stolen || Same(Text(e, "DragonType"), "Elder") ? Happenings.BigObjective : Happenings.Objective;
            case "HeraldKill": case "HordeKill": case "AtakhanKill": return !Ours(killer) ? (Theirs(killer) ? Happenings.TheirObjective : 0) : stolen ? Happenings.BigObjective : Happenings.Objective;
            case "TurretKilled": case "InhibKilled": return Ours(killer) ? Happenings.Turret : Theirs(killer) ? Happenings.TurretLost : 0;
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
