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
/// Small things that happen on the computer: a drive is plugged in, the internet goes away or comes
/// back, a download finishes, the sound moves to headphones, a helper asks for permission.
/// Nothing is read beyond the fact that it happened, and nothing leaves the machine.
/// </summary>
sealed class Happenings : IDisposable {
    public const int Drive = 1, Offline = 2, Online = 3, Downloaded = 4, Headphones = 5, Speakers = 6, Asked = 7,
        Pdf = 11, GameStart = 12, Died = 13, Killed = 14, Streak = 15, Won = 16, Lost = 17,
        Assist = 18, Objective = 19, BigObjective = 20, Ace = 21, Ended = 22,
        AllyKill = 23, AllyDied = 24, TheirObjective = 25, Aced = 26, Turret = 27, TurretLost = 28, DiedFunny = 29;
    const int LookMs = 2000;
    static readonly string[] partial = { ".crdownload", ".part", ".partial", ".download", ".opdownload", ".tmp" };

    readonly Queue<int> queue = new Queue<int>();
    readonly string signals;
    FileSystemWatcher downloads;
    string[] drives = Environment.GetLogicalDrives();
    int online = -1, onlineVotes;
    string sound; bool soundKnown;
    object network;
    long nextLook;

    /// <param name="downloadsFolder">The folder to watch, or null for the user's Downloads folder.</param>
    /// <param name="signalFile">The file that "Azusa.exe signal ..." appends to.</param>
    public Happenings(string downloadsFolder, string signalFile) {
        signals = signalFile;
        try { File.Delete(signals); } catch (IOException) { } catch (UnauthorizedAccessException) { }     // anything older than this start is stale
        try {
            string folder = downloadsFolder ?? DownloadsFolder();
            if (folder != null && Directory.Exists(folder)) {
                downloads = new FileSystemWatcher(folder) { NotifyFilter = NotifyFilters.FileName };
                // Browsers write to a temporary name and give the file its real name when it is complete.
                downloads.Renamed += (s, e) => { if (IsPartial(e.OldName) && !IsPartial(e.Name)) Post(Downloaded); };
                downloads.EnableRaisingEvents = true;
            }
        } catch (IOException) { } catch (UnauthorizedAccessException) { } catch (ArgumentException) { }
    }

    static bool IsPartial(string name) {
        if (name == null) return false;
        foreach (string end in partial) if (name.EndsWith(end, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, IntPtr token, out IntPtr path);

    static string DownloadsFolder() {
        IntPtr p;
        if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out p) == 0) {
            string path = Marshal.PtrToStringUni(p);
            Marshal.FreeCoTaskMem(p);
            return path;
        }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    }

    public void Post(int what) { lock (queue) if (queue.Count < 8) queue.Enqueue(what); }

    // ------------------------------------------------------------------ reading

    long pdfSince = -1, pdfSeen = -1;
    /// <summary>The user is reading: a PDF has been in front for twenty seconds, and has not been gone for more than twenty.</summary>
    public volatile bool PdfOpen;
    static readonly string[] readers = { "acrobat", "acrord32", "sumatrapdf", "foxitpdfreader", "foxitreader", "pdfxedit", "pdfxcview", "okular", "evince" };

    /// <summary>Is a PDF in front? A glance at another window and back does not end the reading.</summary>
    void Reading(long now) {
        string process, title;
        Native.Foreground(out process, out title);
        bool pdf = Array.IndexOf(readers, process) >= 0 || title.IndexOf(".pdf", StringComparison.OrdinalIgnoreCase) >= 0;
        if (!pdf) { if (pdfSeen < 0 || now - pdfSeen > 20000) { pdfSince = -1; PdfOpen = false; } return; }
        if (pdfSince < 0) pdfSince = now;
        pdfSeen = now;
        if (now - pdfSince >= 20000) PdfOpen = true;
    }

    /// <summary>The next thing that happened, or 0. Called about twice a second.</summary>
    public int Take(long now) {
        ReadSignals();
        if (now >= nextLook) { nextLook = now + LookMs; Look(); Reading(now); }
        lock (queue) return queue.Count > 0 ? queue.Dequeue() : 0;
    }

    void Look() {
        string[] present = Environment.GetLogicalDrives();
        foreach (string drive in present) if (Array.IndexOf(drives, drive) < 0) { Post(Drive); break; }
        drives = present;

        // The connection has to read the same twice in a row, so a flicker says nothing.
        int connected = Connected() ? 1 : 0;
        if (online < 0) online = connected;
        else if (connected == online) onlineVotes = 0;
        else if (++onlineVotes >= 2) { online = connected; onlineVotes = 0; Post(connected == 1 ? Online : Offline); }

        string id; bool headphones;
        if (Ambient.DefaultOutput(out id, out headphones)) {
            if (soundKnown && id != sound) Post(headphones ? Headphones : Speakers);
            sound = id; soundKnown = true;
        }
    }

    /// <summary>Asks Windows whether it considers the computer connected to the internet (no request is made here).</summary>
    bool Connected() {
        try {
            if (network == null) network = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B")));
            return (bool)network.GetType().InvokeMember("IsConnectedToInternet", BindingFlags.GetProperty, null, network, null);
        } catch (Exception) {       // the network list service is missing or stopped: fall back to "is any adapter up"
            network = null;
            return System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable();
        }
    }

    // ------------------------------------------------------------------ signals from a Claude Code hook

    /// <summary>Run as "Azusa.exe signal waiting" by the hook: leaves a note for the running pet and exits.</summary>
    public static void Signal(string file, string kind) {
        for (int i = 0; i < 5; i++)
            try { File.AppendAllText(file, kind + "\n"); return; }
            catch (IOException) { Thread.Sleep(40); }
            catch (UnauthorizedAccessException) { return; }
    }

    void ReadSignals() {
        try {
            if (!File.Exists(signals)) return;
            string text;
            using (var f = new FileStream(signals, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {
                if (f.Length == 0) return;
                var bytes = new byte[Math.Min(f.Length, 4096)];
                int n = f.Read(bytes, 0, bytes.Length);
                text = Encoding.ASCII.GetString(bytes, 0, n);
                f.SetLength(0);
            }
            if (text.IndexOf("waiting", StringComparison.Ordinal) >= 0) Post(Asked);
        } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    public void Dispose() {
        if (downloads != null) downloads.Dispose();
    }
}

/// <summary>
/// Copying, cutting and pasting. A copy is a change of the clipboard (Windows says when it changes;
/// what was copied is never opened, only whether it is text, a picture or nothing). A paste leaves no
/// trace anywhere but the keyboard, so a hook looks at five keys (C, X, V, Insert, Delete) for the
/// six usual combinations and at nothing else; no key is counted, stored or sent anywhere.
/// It runs on a thread of its own so that no key press ever waits for the window.
/// </summary>
sealed class ClipWatch : IDisposable {
    public const int Copy = 1, Cut = 2, Paste = 3;
    public const int Ctrl = 1, Shift = 2, Alt = 4, Win = 8;
    public const int Empty = 0, Text = 1, Picture = 2, Other = 3;
    const int KeyMs = 1500, FreshMs = 3000, AwayMs = 5000, RehookMs = 10 * 60000;
    const uint Rehook = 0x8001;     // WM_APP + 1

    /// <summary>What happened since the last look: times in the clock given at the start, -1 for "nothing".</summary>
    public struct News {
        public long CopyAt, PasteAt, ShotAt; public bool Cut;
        public static News None { get { News n; n.CopyAt = n.PasteAt = n.ShotAt = -1; n.Cut = false; return n; } }
    }

    [StructLayout(LayoutKind.Sequential)] struct Msg { public IntPtr hwnd; public uint message; public IntPtr w, l; public uint time; public int x, y; }
    delegate IntPtr KeyProc(int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] static extern bool IsClipboardFormatAvailable(uint format);
    [DllImport("user32.dll")] static extern int CountClipboardFormats();
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookExW(int kind, KeyProc proc, IntPtr module, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string name);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern bool PeekMessageW(out Msg m, IntPtr window, uint first, uint last, uint remove);
    [DllImport("user32.dll")] static extern int GetMessageW(out Msg m, IntPtr window, uint first, uint last);
    [DllImport("user32.dll")] static extern bool TranslateMessage(ref Msg m);
    [DllImport("user32.dll")] static extern IntPtr DispatchMessageW(ref Msg m);
    [DllImport("user32.dll")] static extern bool PostThreadMessageW(uint thread, uint message, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool AddClipboardFormatListener(IntPtr window);
    [DllImport("user32.dll")] static extern bool RemoveClipboardFormatListener(IntPtr window);

    /// <summary>A window nobody sees, only there so that Windows can say "the clipboard changed".</summary>
    sealed class Listener : System.Windows.Forms.NativeWindow {
        readonly ClipWatch owner;
        public readonly bool Ok;
        public Listener(ClipWatch owner) {
            this.owner = owner;
            CreateHandle(new System.Windows.Forms.CreateParams { Parent = new IntPtr(-3) /* HWND_MESSAGE */ });
            Ok = AddClipboardFormatListener(Handle);
        }
        protected override void WndProc(ref System.Windows.Forms.Message m) {
            if (m.Msg == 0x031D /* WM_CLIPBOARDUPDATE */)
                try { if (owner.Live) owner.Look(owner.clock()); } catch (Exception) { }
            base.WndProc(ref m);
        }
        public void Close() { RemoveClipboardFormatListener(Handle); DestroyHandle(); }
    }

    readonly object gate = new object();
    readonly Func<long> clock;
    readonly ManualResetEvent ready = new ManualResetEvent(false);
    KeyProc keyProc;                // kept so that it is not collected while Windows calls it
    IntPtr keyHook; uint threadId; Listener listener;
    News news = News.None;
    uint seq; int downMask; long keyAt = -1, pasteKeyAt = -1, nextHook; bool keyCut, complained;
    volatile bool stop;

    /// <summary>False in the trial: the hook and the listener are installed, but what really happens is ignored.</summary>
    public volatile bool Live;
    public volatile bool Installed, ListenerOk;
    public int Copies, Cuts, Pastes, Hooks;
    /// <summary>The three things read from Windows; the trial and the tests put their own in.</summary>
    public Func<uint> Sequence = GetClipboardSequenceNumber;
    public Func<int> Kind = Holds;
    public Func<uint> IdleMs = Native.IdleMs;
    /// <summary>One line per thing seen and what was made of it (for "AzusaTest.exe clipwatch").</summary>
    public Action<string> Trace;

    public ClipWatch(Func<long> clock, bool live) : this(clock, live, true) { }

    /// <param name="watch">False builds only the part that decides (for the tests): no thread, no hook.</param>
    public ClipWatch(Func<long> clock, bool live, bool watch) {
        this.clock = clock; Live = live;
        if (!watch) return;
        seq = GetClipboardSequenceNumber();
        var thread = new Thread(Run) { IsBackground = true, Name = "clipwatch" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.WaitOne(3000);
    }

    /// <summary>Replaces what is read from Windows, and starts from the replaced clipboard's present state.</summary>
    public void Pretend(Func<uint> sequence, Func<int> kind, Func<uint> idle) {
        lock (gate) { Sequence = sequence; Kind = kind; IdleMs = idle; seq = sequence(); news = News.None; keyAt = pasteKeyAt = -1; downMask = 0; }
    }

    void Run() {
        try {
            Msg m;
            PeekMessageW(out m, IntPtr.Zero, 0, 0, 0);      // gives this thread its message queue
            threadId = GetCurrentThreadId();
            keyProc = OnKey;
            Hook();
            try { listener = new Listener(this); ListenerOk = listener.Ok; } catch (Exception) { ListenerOk = false; }
            ready.Set();
            while (!stop && GetMessageW(out m, IntPtr.Zero, 0, 0) > 0) {
                if (m.hwnd == IntPtr.Zero && m.message == Rehook) { Hook(); continue; }
                TranslateMessage(ref m); DispatchMessageW(ref m);
            }
            if (keyHook != IntPtr.Zero) { UnhookWindowsHookEx(keyHook); keyHook = IntPtr.Zero; }
            Installed = false;
            if (listener != null) listener.Close();
        } catch (Exception error) { Log.Write("clipwatch", error); }
        finally { ready.Set(); }
    }

    /// <summary>
    /// Windows drops a keyboard hook without a word when its owner was once too slow, so it is simply
    /// put in again now and then (nothing has to be watched to know when).
    /// </summary>
    void Hook() {
        if (keyHook != IntPtr.Zero) UnhookWindowsHookEx(keyHook);
        keyHook = SetWindowsHookExW(13 /* WH_KEYBOARD_LL */, keyProc, GetModuleHandleW(null), 0);
        Installed = keyHook != IntPtr.Zero; Hooks++;
        if (!Installed && !complained) { complained = true; Log.Write("keyboard hook", new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error())); }
    }

    public void Refresh() { if (threadId != 0) PostThreadMessageW(threadId, Rehook, IntPtr.Zero, IntPtr.Zero); }

    IntPtr OnKey(int code, IntPtr w, IntPtr l) {
        try {
            if (code >= 0 && Live) {
                int key = Marshal.ReadInt32(l);
                if (key == 0x43 || key == 0x58 || key == 0x56 || key == 0x2D || key == 0x2E) {     // C, X, V, Insert, Delete: every other key is passed on unseen
                    int msg = (int)w;
                    int with = (GetAsyncKeyState(0x11) < 0 ? Ctrl : 0) | (GetAsyncKeyState(0x10) < 0 ? Shift : 0) | (GetAsyncKeyState(0x12) < 0 ? Alt : 0)
                        | (GetAsyncKeyState(0x5B) < 0 || GetAsyncKeyState(0x5C) < 0 ? Win : 0);
                    KeyEvent(msg == 0x100 || msg == 0x104, key, with, clock());
                }
            }
        } catch (Exception) { }
        return CallNextHookEx(keyHook, code, w, l);
    }

    /// <summary>Which of the three a key press with these modifier keys means, or 0.</summary>
    public static int Combo(int key, int with) {
        if ((with & (Alt | Win)) != 0) return 0;        // AltGr+V types a letter on some keyboards; Win+V opens the clipboard history
        bool ctrl = (with & Ctrl) != 0, shift = (with & Shift) != 0;
        switch (key) {
            case 0x43: return ctrl ? Copy : 0;                              // Ctrl+C, and Ctrl+Shift+C in terminals
            case 0x58: return ctrl && !shift ? Cut : 0;                     // Ctrl+X
            case 0x56: return ctrl ? Paste : 0;                             // Ctrl+V, and Ctrl+Shift+V
            case 0x2D: return ctrl && !shift ? Copy : shift && !ctrl ? Paste : 0;   // Ctrl+Insert, Shift+Insert
            case 0x2E: return shift && !ctrl ? Cut : 0;                     // Shift+Delete
        }
        return 0;
    }

    /// <summary>One of the five keys went down or up. A key that is held and repeats counts once.</summary>
    public void KeyEvent(bool pressed, int key, int with, long now) {
        int bit = key == 0x43 ? 1 : key == 0x58 ? 2 : key == 0x56 ? 4 : key == 0x2D ? 8 : 16;
        if (!pressed) { downMask &= ~bit; return; }
        if ((downMask & bit) != 0) return;
        downMask |= bit;
        int what = Combo(key, with);
        if (what == 0) return;
        if (what == Paste) {
            Look(now);      // a copy made a moment ago is written down before the paste that follows it
            lock (gate) { news.PasteAt = pasteKeyAt = now; Pastes++; }
            Tell("paste keys => paste");
        } else {
            lock (gate) { keyAt = now; keyCut = what == Cut; }
            Tell(what == Cut ? "cut keys (waiting for the clipboard to change)" : "copy keys (waiting for the clipboard to change)");
        }
    }

    static int Holds() {
        if (CountClipboardFormats() == 0) return Empty;
        if (IsClipboardFormatAvailable(13) || IsClipboardFormatAvailable(1) || IsClipboardFormatAvailable(15)) return Text;     // text, or files
        if (IsClipboardFormatAvailable(2) || IsClipboardFormatAvailable(8) || IsClipboardFormatAvailable(17)) return Picture;
        return Other;
    }

    /// <summary>Has the clipboard changed, and if so, was that a copy, a cut, a screenshot or none of the user's doing?</summary>
    public void Look(long now) {
        string told;
        lock (gate) {
            uint at = Sequence();
            if (at == seq) return;
            seq = at;
            int kind = Kind();
            bool keyed = keyAt >= 0 && now - keyAt <= KeyMs;
            if (kind == Empty) told = "clipboard emptied: ignored";
            else if (!keyed && pasteKeyAt >= 0 && now - pasteKeyAt <= KeyMs) told = "changed during a paste: ignored";
            else if (!keyed && IdleMs() > AwayMs) told = "changed with nobody at the computer: ignored";      // a clipboard shared from another device, also when it is a picture
            else if (!keyed && kind == Picture) { news.ShotAt = now; told = "picture, no keys => screenshot"; }
            else {
                news.CopyAt = keyed ? keyAt : now; news.Cut = keyed && keyCut;
                keyAt = -1;
                if (news.Cut) Cuts++; else Copies++;
                told = (kind == Text ? "text" : kind == Picture ? "picture" : "other") + (keyed ? ", keyed" : ", no keys (menu or mouse)") + (news.Cut ? " => cut" : " => copy");
            }
        }
        Tell(told);
    }

    void Tell(string what) { Action<string> to = Trace; if (to != null) to(what); }

    /// <summary>What happened since the last call. Anything older than three seconds is forgotten, not acted out late.</summary>
    public News Take(long now) {
        if (Live && !ListenerOk) Look(now);
        if (Live && now >= nextHook) { if (nextHook != 0) Refresh(); nextHook = now + RehookMs; }
        lock (gate) {
            News n = news; news = News.None;
            if (n.CopyAt >= 0 && now - n.CopyAt > FreshMs) n.CopyAt = -1;
            if (n.PasteAt >= 0 && now - n.PasteAt > FreshMs) n.PasteAt = -1;
            if (n.ShotAt >= 0 && now - n.ShotAt > FreshMs) n.ShotAt = -1;
            return n;
        }
    }

    public void Dispose() {
        stop = true;
        if (threadId != 0) PostThreadMessageW(threadId, 0x12 /* WM_QUIT */, IntPtr.Zero, IntPtr.Zero);
    }
}

/// <summary>
/// League of Legends. While a match runs, the game itself serves a list of what has happened in it on
/// this computer (Riot's "Live Client Data", https://127.0.0.1:2999). This reads that list once a
/// second and passes on what concerns the player: the start, a death, a kill, a streak, the result.
/// Nothing is read from the game's memory and nothing leaves the machine.
/// </summary>
sealed class Rift : IDisposable {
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
        System.Net.ServicePointManager.SecurityProtocol |= (System.Net.SecurityProtocolType)3072;     // TLS 1.2
        var request = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(Address + what);
        request.Timeout = 1500; request.ReadWriteTimeout = 1500; request.Proxy = null;
        // The game signs this local server itself; it is accepted for this one address on this computer only.
        request.ServerCertificateValidationCallback = delegate { return true; };
        using (var response = request.GetResponse())
        using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8)) return reader.ReadToEnd();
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
/// <summary>Days worth a special greeting.</summary>
static class Occasions {
    /// <summary>The key of today's occasion ("birthday", "newyear", "eid", "ramadan") or null. "birthday" is "MM-dd".</summary>
    public static string On(DateTime day, string birthday) {
        if (birthday == day.ToString("MM-dd", CultureInfo.InvariantCulture)) return "birthday";
        if (day.Month == 1 && day.Day == 1) return "newyear";
        try {
            var hijri = new UmAlQuraCalendar();
            int month = hijri.GetMonth(day), d = hijri.GetDayOfMonth(day);
            if (month == 10 && d <= 3) return "eid";                 // Eid al-Fitr
            if (month == 12 && d >= 10 && d <= 13) return "eid";     // Eid al-Adha
            if (month == 9) return "ramadan";
        } catch (ArgumentOutOfRangeException) { }
        return null;
    }
}

/// <summary>
/// Adds or removes one entry in Claude Code's own settings file: when Claude Code has been waiting
/// for a permission answer, it runs "Azusa.exe signal waiting". Everything else in the file is kept.
/// </summary>
static class ClaudeHook {
    public static string SettingsPath {
        get {
            string home = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude");
            return Path.Combine(home, "settings.json");
        }
    }

    public static bool Installed() {
        try { return File.Exists(SettingsPath) && Has(Parse(File.ReadAllText(SettingsPath))); }
        catch (Exception) { return false; }
    }

    /// <summary>Turns the hook on or off. Returns null, or what went wrong (the file is then untouched).</summary>
    /// <summary>Is the hook there, and does it run this copy of the program (and not another one elsewhere)?</summary>
    public static bool PointsAt(string exe) {
        try {
            if (!Installed()) return false;
            string text = File.ReadAllText(SettingsPath);
            return text.IndexOf(exe.Replace("\\", "\\\\"), StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf(exe.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase) >= 0;
        } catch (Exception) { return false; }
    }

    public static string Set(bool on, string exe) {
        string path = SettingsPath;
        try {
            string before = File.Exists(path) ? File.ReadAllText(path) : "{}";
            string after = Apply(before, on, exe);
            Parse(after);                                                   // what is written must read back
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (File.Exists(path)) File.Copy(path, path + ".azusa-backup", true);
            string temp = path + ".azusa-tmp";
            File.WriteAllText(temp, after, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path);
            return null;
        } catch (Exception error) { return error.Message; }
    }

    static Dictionary<string, object> Parse(string json) {
        var root = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 1 << 26 }.DeserializeObject(json) as Dictionary<string, object>;
        if (root == null) throw new FormatException("settings.json is not a JSON object");
        return root;
    }

    static bool Ours(object handler) {
        var h = handler as Dictionary<string, object>;
        object command, args;
        if (h == null || !h.TryGetValue("command", out command) || !h.TryGetValue("args", out args)) return false;
        var list = args as object[];
        return command is string && ((string)command).EndsWith("Azusa.exe", StringComparison.OrdinalIgnoreCase)
            && list != null && list.Length > 0 && "signal".Equals(list[0]);
    }

    static bool Has(Dictionary<string, object> root) {
        object hooks, groups, inner;
        if (!root.TryGetValue("hooks", out hooks) || !(hooks is Dictionary<string, object>)) return false;
        if (!((Dictionary<string, object>)hooks).TryGetValue("Notification", out groups) || !(groups is object[])) return false;
        foreach (object group in (object[])groups) {
            var g = group as Dictionary<string, object>;
            if (g != null && g.TryGetValue("hooks", out inner) && inner is object[])
                foreach (object handler in (object[])inner) if (Ours(handler)) return true;
        }
        return false;
    }

    /// <summary>The settings text with the hook added or removed, and nothing else changed in meaning.</summary>
    public static string Apply(string json, bool on, string exe) {
        Dictionary<string, object> root = Parse(json);
        object value;
        var hooks = root.TryGetValue("hooks", out value) ? value as Dictionary<string, object> : null;
        if (hooks == null && root.ContainsKey("hooks")) throw new FormatException("\"hooks\" in settings.json is not an object");
        var groups = new List<object>();
        if (hooks != null && hooks.TryGetValue("Notification", out value)) {
            if (!(value is object[])) throw new FormatException("\"Notification\" in settings.json is not a list");
            foreach (object group in (object[])value) {
                var g = group as Dictionary<string, object>;
                object inner;
                if (g == null || !g.TryGetValue("hooks", out inner) || !(inner is object[])) { groups.Add(group); continue; }
                var kept = new List<object>();
                foreach (object handler in (object[])inner) if (!Ours(handler)) kept.Add(handler);
                if (kept.Count == ((object[])inner).Length) { groups.Add(group); continue; }
                if (kept.Count == 0) continue;              // the group held only our entry
                g["hooks"] = kept.ToArray();
                groups.Add(g);
            }
        }
        if (on) {
            groups.Add(new Dictionary<string, object> {
                { "matcher", "permission_prompt" },
                { "hooks", new object[] { new Dictionary<string, object> {
                    { "type", "command" }, { "command", exe }, { "args", new object[] { "signal", "waiting" } }, { "async", true }, { "timeout", 10 } } } }
            });
        }
        if (groups.Count > 0) {
            if (hooks == null) root["hooks"] = hooks = new Dictionary<string, object>();
            hooks["Notification"] = groups.ToArray();
        } else if (hooks != null) {
            hooks.Remove("Notification");
            if (hooks.Count == 0) root.Remove("hooks");
        }
        var text = new StringBuilder();
        Write(text, root, 0);
        return text.Append('\n').ToString();
    }

    static void Write(StringBuilder s, object v, int depth) {
        var map = v as IDictionary<string, object>;
        if (v == null) s.Append("null");
        else if (v is bool) s.Append((bool)v ? "true" : "false");
        else if (v is string) Quote(s, (string)v);
        else if (map != null) {
            if (map.Count == 0) { s.Append("{}"); return; }
            s.Append('{'); int i = 0;
            foreach (var pair in map) {
                s.Append(i++ == 0 ? "\n" : ",\n").Append(' ', depth * 2 + 2);
                Quote(s, pair.Key); s.Append(": ");
                Write(s, pair.Value, depth + 1);
            }
            s.Append('\n').Append(' ', depth * 2).Append('}');
        }
        else if (v is IEnumerable) {
            int i = 0;
            foreach (object item in (IEnumerable)v) {
                s.Append(i++ == 0 ? "[\n" : ",\n").Append(' ', depth * 2 + 2);
                Write(s, item, depth + 1);
            }
            if (i == 0) s.Append("[]"); else s.Append('\n').Append(' ', depth * 2).Append(']');
        }
        else if (v is double) s.Append(((double)v).ToString("R", CultureInfo.InvariantCulture));
        else if (v is IFormattable) s.Append(((IFormattable)v).ToString(null, CultureInfo.InvariantCulture));
        else throw new FormatException("unexpected value in settings.json");
    }

    static void Quote(StringBuilder s, string text) {
        s.Append('"');
        foreach (char c in text)
            switch (c) {
                case '"': s.Append("\\\""); break;
                case '\\': s.Append("\\\\"); break;
                case '\n': s.Append("\\n"); break;
                case '\r': s.Append("\\r"); break;
                case '\t': s.Append("\\t"); break;
                default: if (c < 32) s.Append("\\u").Append(((int)c).ToString("x4")); else s.Append(c); break;
            }
        s.Append('"');
    }
}

/// <summary>Menu actions that belong to the events above.</summary>
sealed partial class Azusa {
    readonly Happenings happenings = new Happenings(null, Path.Combine(dir, "signals.txt"));
    Rift rift;      // League of Legends, when a match runs
    ClipWatch clipWatch;    // copying, cutting and pasting
    bool hook;                  // Claude Code tells her directly when it waits for permission
    string occasion;            // today's special greeting, said once after the hello

    void LoadEvents() {
        hook = ClaudeHook.Installed();
        agents.Infer = !hook;
        Occasion();
    }

    /// <summary>Is today a special day that was not greeted yet? Asked at the start, when a new day begins, and when the birthday is set.</summary>
    void Occasion() {
        string today = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string found = Occasions.On(DateTime.Today, settings.Text("birthday", ""));
        if (events && found != null && settings.Text("occasion", "") != today + found) { occasion = found; settings.Set("occasion", today + found); }
    }

    void SetHook(bool on) {
        string error = ClaudeHook.Set(on, System.Windows.Forms.Application.ExecutablePath);
        if (error != null)
            System.Windows.Forms.MessageBox.Show("تعذّر تعديل إعدادات Claude Code، ولم يتغير شيء.\n\n" + error, "Azusa", System.Windows.Forms.MessageBoxButtons.OK,
                System.Windows.Forms.MessageBoxIcon.Warning, System.Windows.Forms.MessageBoxDefaultButton.Button1,
                System.Windows.Forms.MessageBoxOptions.RightAlign | System.Windows.Forms.MessageBoxOptions.RtlReading);
        hook = ClaudeHook.Installed();
        agents.Infer = !hook;
    }

    /// <summary>A small window to choose the day she says happy birthday.</summary>
    void AskBirthday() {
        using (var form = new System.Windows.Forms.Form {
            Text = "عيد ميلادي", FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false,
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen, TopMost = true, ClientSize = new System.Drawing.Size(300, 110),
            RightToLeft = System.Windows.Forms.RightToLeft.Yes, RightToLeftLayout = true, Font = new System.Drawing.Font("Segoe UI", 10f) }) {
            var pick = new System.Windows.Forms.DateTimePicker {
                Format = System.Windows.Forms.DateTimePickerFormat.Custom, CustomFormat = "dd MMMM", ShowUpDown = true,
                Location = new System.Drawing.Point(20, 18), Width = 260 };
            DateTime saved;
            if (DateTime.TryParseExact("2024-" + settings.Text("birthday", ""), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out saved)) pick.Value = saved;
            var save = new System.Windows.Forms.Button { Text = "حفظ", DialogResult = System.Windows.Forms.DialogResult.OK, Location = new System.Drawing.Point(20, 62), Size = new System.Drawing.Size(120, 32) };
            var clear = new System.Windows.Forms.Button { Text = "مسح", DialogResult = System.Windows.Forms.DialogResult.Abort, Location = new System.Drawing.Point(160, 62), Size = new System.Drawing.Size(120, 32) };
            form.Controls.Add(pick); form.Controls.Add(save); form.Controls.Add(clear);
            form.AcceptButton = save;
            System.Windows.Forms.DialogResult answer = form.ShowDialog();
            if (answer == System.Windows.Forms.DialogResult.OK) settings.Set("birthday", pick.Value.ToString("MM-dd", CultureInfo.InvariantCulture));
            else if (answer == System.Windows.Forms.DialogResult.Abort) settings.Set("birthday", "");
            else return;
            settings.Save();
        }
    }
}
