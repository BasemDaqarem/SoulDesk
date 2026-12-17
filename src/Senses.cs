using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

/// <summary>
/// Follows the coding helpers that run on this computer (Codex and Claude Code) through the session
/// files they append to. Only the kind of each new entry is looked at: prompt text, replies and tool
/// arguments are never kept, and nothing leaves the machine.
/// </summary>
sealed class Agents : IDisposable {
    public const int Started = 3, Finished = 4, Failed = 5, Waiting = 6, Stopped = 7,
        Handed = 8,         // the session's turn ended, but helpers it started go on working in the background
        Progress = 9;       // one of several helpers finished
    const long AskMs = 25000;                    // a tool request left unanswered this long: the helper is waiting for the user
    const long StaleMs = 5 * 60 * 1000;          // a silent Claude session stops counting as busy
    const long CodexStaleMs = 20 * 60 * 1000;    // a Codex session that wrote nothing for this long was closed without a word
    const long ToolMs = 45 * 60 * 1000;          // a tool silent for longer than this is no longer waited for
    readonly Dictionary<string, long> wrote = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);    // file -> when it last grew

    /// <summary>When several things are reported in one look, the one that ends a task is told; a start is the least.</summary>
    static int Rank(int what) { return what == Finished || what == Failed ? 4 : what == Waiting ? 3 : what == Stopped ? 2 : what == 0 ? 0 : 1; }

    readonly List<FileSystemWatcher> watchers = new List<FileSystemWatcher>();
    readonly Dictionary<string, long> offsets = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> pending = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, long> active = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);   // file -> last activity
    readonly string codexRoot, claudeRoot;
    static readonly Regex codexKind = new Regex(@"^.{0,100}?""type""\s*:\s*""event_msg""\s*,\s*""payload""\s*:\s*\{\s*""type""\s*:\s*""([a-z_]+)""");
    static readonly byte[] endTurn = Encoding.ASCII.GetBytes("\"stop_reason\":\"end_turn\"");
    static readonly byte[] toolUse = Encoding.ASCII.GetBytes("\"stop_reason\":\"tool_use\"");
    // Tools that run for minutes by themselves and never ask for permission: no "waiting" after these.
    static readonly byte[][] slowTools = { Encoding.ASCII.GetBytes("\"name\":\"Agent\""), Encoding.ASCII.GetBytes("\"name\":\"Task\""), Encoding.ASCII.GetBytes("\"name\":\"Workflow\"") };
    readonly Dictionary<string, long> asked = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);    // file -> time of an unanswered tool request

    // Sessions that asked the user something and have written nothing since: the question is still open.
    readonly HashSet<string> waiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>A helper asked the user something in the middle of its work, and has not gone on since.</summary>
    public bool Asking { get { foreach (string path in waiting) if (active.ContainsKey(path)) return true; return false; } }

    /// <summary>Claude Code itself said it is waiting. Its hook does not say which session: it is the one that wrote last, for it has just written its request.</summary>
    public void Ask() {
        string last = null; long when = long.MinValue;
        foreach (string path in active.Keys) {
            if (!path.StartsWith(claudeRoot, StringComparison.OrdinalIgnoreCase)) continue;
            long at;
            if (!wrote.TryGetValue(path, out at)) at = active[path];
            if (at >= when) { when = at; last = path; }
        }
        if (last != null) waiting.Add(last);
    }

    /// <summary>A task is running: in a session itself, or in helpers a session left working in the background.</summary>
    public bool Busy { get { return active.Count > 0 || teams.Count > 0 || hold.Count > 0; } }

    // ------------------------------------------------------------------ helpers in the background
    // Claude Code can end its turn while agents and workflows it started keep working, and only says
    // more when they report back. They are followed through marker files Claude Code writes beside
    // the session: "finished" in an agent's small meta file, and a workflow run's closing file.
    // Nothing a helper wrote is ever read; of its transcript only the size is looked at.
    sealed class Team {
        public int Live; public bool Told, Lost; public long SettleFrom = -1;
        public readonly HashSet<string> Done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, long> Size = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase), Grew = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
    }
    readonly Dictionary<string, Team> teams = new Dictionary<string, Team>(StringComparer.OrdinalIgnoreCase), past = new Dictionary<string, Team>(StringComparer.OrdinalIgnoreCase);
    /// <summary>The session's team, or a new one that still knows which of its earlier helpers are over.</summary>
    Team Recall(string path) {
        Team team;
        if (teams.TryGetValue(path, out team)) return team;
        if (!past.TryGetValue(path, out team)) team = new Team();
        team.Told = team.Lost = false; team.Live = 0; team.SettleFrom = -1;
        return team;
    }
    void Drop(string path, Team team) { teams.Remove(path); past[path] = team; }
    readonly Dictionary<string, long> hold = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);        // a turn ended that used helpers: decided a moment later
    readonly Dictionary<string, long> settled = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);     // the helpers' end was already celebrated
    readonly HashSet<string> spawned = new HashSet<string>(StringComparer.OrdinalIgnoreCase), quiet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    static readonly byte[] notice = Encoding.ASCII.GetBytes("\"kind\":\"task-notification\"");
    static readonly byte[] finishedMark = Encoding.ASCII.GetBytes("\"finished\":true");
    /// <summary>A helper silent this long is given up; the wait for the session's closing words; the wait for a new helper's files; how often the files are looked at.</summary>
    public long StallMs = 10 * 60000, SettleMs = 45000, GraceMs = 2500, LookMs = 3000;
    long nextLook;
    /// <summary>Helpers at work in the background right now.</summary>
    public int Helpers { get; private set; }
    /// <summary>The task that just finished was carried by helpers in the background.</summary>
    public bool WithHelpers { get; private set; }

    static bool MetaFinished(string meta) {
        try {
            using (var f = File.Open(meta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) {
                var buffer = new byte[4096]; int n = f.Read(buffer, 0, buffer.Length), at = 0;
                for (int i = 0; i < n; i++) {
                    at = buffer[i] == finishedMark[at] ? at + 1 : buffer[i] == finishedMark[0] ? 1 : 0;
                    if (at == finishedMark.Length) return true;
                }
            }
        } catch (IOException) { } catch (UnauthorizedAccessException) { }
        return false;
    }

    /// <summary>Is this helper still writing? Sizes and dates only.</summary>
    bool Moving(Team team, string key, string[] files, DateTime created, long now) {
        long size = 0; DateTime newest = created;
        foreach (string file in files)
            try { var info = new FileInfo(file); size += info.Length + 1; if (info.LastWriteTimeUtc > newest) newest = info.LastWriteTimeUtc; } catch (IOException) { } catch (UnauthorizedAccessException) { }
        long before;
        if (!team.Size.TryGetValue(key, out before)) {      // first sight: it may have been silent for a while already
            team.Size[key] = size;
            team.Grew[key] = now - (long)Math.Max(0, Math.Min(1e12, (DateTime.UtcNow - newest).TotalMilliseconds));
        } else if (size != before) { team.Size[key] = size; team.Grew[key] = now; }
        if (now - team.Grew[key] <= StallMs) return true;
        team.Done.Add(key); team.Lost = true;               // killed, or its program closed: nobody will mark it finished
        return false;
    }

    /// <summary>How many helpers of this session are still at work.</summary>
    int Live(string path, Team team, long now) {
        string session = path.Substring(0, path.Length - ".jsonl".Length), sub = Path.Combine(session, "subagents");
        int live = 0;
        try {
            if (!Directory.Exists(sub)) return 0;
            foreach (string meta in Directory.GetFiles(sub, "agent-*.meta.json")) {
                if (team.Done.Contains(meta)) continue;
                if (MetaFinished(meta)) { team.Done.Add(meta); continue; }
                if (Moving(team, meta, new[] { meta.Substring(0, meta.Length - ".meta.json".Length) + ".jsonl" }, File.GetCreationTimeUtc(meta), now)) live++;
            }
            string runs = Path.Combine(sub, "workflows");
            if (Directory.Exists(runs))
                foreach (string run in Directory.GetDirectories(runs)) {
                    if (team.Done.Contains(run)) continue;
                    if (File.Exists(Path.Combine(session, "workflows", Path.GetFileName(run) + ".json"))) { team.Done.Add(run); continue; }     // written when the run is over
                    if (Moving(team, run, Directory.GetFiles(run, "*.jsonl"), Directory.GetCreationTimeUtc(run), now)) live++;
                }
        } catch (IOException) { } catch (UnauthorizedAccessException) { }
        return live;
    }

    /// <summary>Follows the helpers. Returns Handed, Progress, Finished or 0.</summary>
    int Look(long now) {
        int news = 0;
        foreach (string path in new List<string>(hold.Keys)) {
            if (now < hold[path]) continue;
            hold.Remove(path); spawned.Remove(path);
            Team team = Recall(path);
            int before = team.Live, live = Live(path, team, now);
            if (live > 0) {
                team.Live = live; team.SettleFrom = -1; teams[path] = team;
                if (!team.Told) { team.Told = true; news = Handed; } else if (live < before && news == 0) news = Progress;
            } else { WithHelpers = team.Told; Drop(path, team); news = Finished; }       // the one celebration of the whole job
        }
        foreach (string path in new List<string>(teams.Keys)) {
            if (hold.ContainsKey(path)) continue;
            Team team = teams[path];
            int live = Live(path, team, now);
            if (live > 0 && live < team.Live && news == 0) news = Progress;
            team.Live = live;
            if (live > 0 || active.ContainsKey(path)) { team.SettleFrom = -1; continue; }
            if (team.Lost) { Drop(path, team); continue; }                 // they went silent: she simply stops, there is nothing to celebrate
            // All done. The session normally wakes to sum up; if it does not, this is the end.
            if (team.SettleFrom < 0) team.SettleFrom = now;
            else if (now - team.SettleFrom >= SettleMs) { Drop(path, team); settled[path] = now; WithHelpers = true; news = Finished; }
        }
        int sum = 0;
        foreach (Team team in teams.Values) sum += team.Live;
        Helpers = sum;
        return news;
    }

    // A tool that Claude Code started and that has not answered yet. It can run for a long time without
    // a word in the session file (a build, an upload), so the session stays busy for as long as
    // Claude Code itself is still running.
    readonly HashSet<string> running = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    /// <summary>Is Claude Code running on this computer? Replaceable in the checks.</summary>
    public Func<bool> Alive = () => {
        var found = System.Diagnostics.Process.GetProcessesByName("claude");
        foreach (var p in found) p.Dispose();
        return found.Length > 0;
    };
    /// <summary>Guess that Claude Code waits for permission from a tool request left unanswered. Off when its hook tells her directly.</summary>
    public bool Infer = true;

    public Agents() {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        codexRoot = Path.Combine(Environment.GetEnvironmentVariable("CODEX_HOME") ?? Path.Combine(home, ".codex"), "sessions");
        claudeRoot = Path.Combine(Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR") ?? Path.Combine(home, ".claude"), "projects");
        Watch(codexRoot, "rollout-*.jsonl");
        Watch(claudeRoot, "*.jsonl");
        Probe(0);       // everything written before she started is history: note the current end of each file
    }

    void Watch(string dir, string filter) {
        try {
            if (!Directory.Exists(dir)) return;
            var watcher = new FileSystemWatcher(dir, filter) {
                IncludeSubdirectories = true, InternalBufferSize = 65536,
                NotifyFilter = NotifyFilters.Size | NotifyFilters.FileName | NotifyFilters.LastWrite
            };
            watcher.Changed += Mark; watcher.Created += Mark;
            watcher.EnableRaisingEvents = true;
            watchers.Add(watcher);
        } catch (IOException) { } catch (UnauthorizedAccessException) { } catch (ArgumentException) { }
    }

    void Mark(object sender, FileSystemEventArgs e) {
        if (e.FullPath.IndexOf("\\subagents\\", StringComparison.OrdinalIgnoreCase) >= 0) return;     // helpers' own transcripts are never read
        lock (pending) pending.Add(e.FullPath);
    }

    // Windows often does not announce growth of a file that another program keeps open (a running
    // session does exactly that), so the files in use are also looked at directly once a second.
    const int ProbeMs = 1000, RescanMs = 20000, MaxLive = 12;
    string[] live = new string[0];
    long nextProbe, nextRescan;
    bool started;

    void Probe(long now) {
        if (now < nextProbe) return;
        nextProbe = now + ProbeMs;
        if (now >= nextRescan) {
            nextRescan = now + RescanMs;
            var recent = new List<KeyValuePair<DateTime, string>>();
            DateTime since = DateTime.UtcNow.AddHours(-2);
            foreach (string root in new[] { codexRoot, claudeRoot })
                try {
                    if (!Directory.Exists(root)) continue;
                    foreach (var file in Sessions(root)) {
                        // Unknown at the first look: history, skip to its end. Unknown later: created since, all of it is new.
                        if (!offsets.ContainsKey(file.FullName)) offsets[file.FullName] = started ? 0 : file.Length;
                        if (file.LastWriteTimeUtc >= since) recent.Add(new KeyValuePair<DateTime, string>(file.LastWriteTimeUtc, file.FullName));
                    }
                } catch (IOException) { } catch (UnauthorizedAccessException) { }
                recent.Sort((a, b) => b.Key.CompareTo(a.Key));
            live = new string[Math.Min(MaxLive, recent.Count)];
            for (int i = 0; i < live.Length; i++) live[i] = recent[i].Value;
            if (!started)           // helpers already at work when she appears: she joins them, without a word
                foreach (string path in live) {
                    if (!path.StartsWith(claudeRoot, StringComparison.OrdinalIgnoreCase)) continue;
                    var team = new Team { Told = true };
                    team.Live = Live(path, team, now);
                    if (team.Live > 0) teams[path] = team;
                }
            started = true;
        }
        lock (pending) foreach (string path in live) pending.Add(path);
    }

    /// <summary>The session files: Codex keeps them in dated folders; Claude Code one folder per project, with helpers' files deeper down, which are left alone.</summary>
    IEnumerable<FileInfo> Sessions(string root) {
        var top = new DirectoryInfo(root);
        if (root != claudeRoot) { foreach (var file in top.EnumerateFiles("*.jsonl", SearchOption.AllDirectories)) yield return file; yield break; }
        foreach (var file in top.EnumerateFiles("*.jsonl")) yield return file;
        foreach (var project in top.EnumerateDirectories()) {
            FileInfo[] files;
            try { files = project.GetFiles("*.jsonl"); } catch (IOException) { continue; } catch (UnauthorizedAccessException) { continue; }
            foreach (var file in files) yield return file;
        }
    }

    /// <summary>Reads what was appended since the last call. Returns Started, Finished, Failed, Waiting, Stopped, Handed, Progress or 0.</summary>
    public int Poll(long now) {
        Probe(now);
        string[] files;
        lock (pending) { files = new string[pending.Count]; pending.CopyTo(files); pending.Clear(); }
        int result = 0;
        foreach (string path in files)
            try {
                bool claude = path.StartsWith(claudeRoot, StringComparison.OrdinalIgnoreCase);
                long read;
                if (offsets.TryGetValue(path, out read) && read > 0 && new FileInfo(path).Length == read) continue;      // nothing was written since: the file is not even opened
                using (var f = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) {
                    long start;
                    offsets.TryGetValue(path, out start);
                    f.Position = start <= f.Length ? start : 0;
                    long before = f.Position;
                    int found = claude ? ReadClaude(f, path, now) : ReadCodex(f, path, now);
                    if (f.Position > before) {
                        waiting.Remove(path);       // it wrote something: it was answered, or it went on
                        wrote[path] = now;
                        if (!claude && active.ContainsKey(path)) active[path] = now;
                    }
                    if (found == Waiting) waiting.Add(path);
                    if (Rank(found) >= Rank(result) && found != 0) result = found;
                }
            } catch (IOException) { } catch (UnauthorizedAccessException) { }
        if ((teams.Count > 0 || hold.Count > 0) && now >= nextLook) {
            nextLook = now + LookMs;
            int news = Look(now);
            if (news != 0 && (result == 0 || news == Finished)) result = news;
        }
        if (asked.Count > 0) {
            string waited = null;
            foreach (var pair in asked) if (now - pair.Value > AskMs) waited = pair.Key;
            // Said once per request; when something else is told in this look, it is said in the next.
            if (waited != null && !active.ContainsKey(waited)) asked.Remove(waited);
            else if (waited != null && result == 0) { asked.Remove(waited); result = Waiting; waiting.Add(waited); }
        }
        if (active.Count > 0) {
            var silent = new List<string>();
            foreach (var pair in active) if (now - pair.Value > (pair.Key.StartsWith(claudeRoot, StringComparison.OrdinalIgnoreCase) ? StaleMs : CodexStaleMs)) silent.Add(pair.Key);
            bool alive = silent.Count > 0 && running.Count > 0 && Alive();
            foreach (string path in silent) {
                long grew;
                bool recent = !wrote.TryGetValue(path, out grew) || now - grew <= ToolMs;      // "Claude is running" may be another session, or the desktop program: not for ever
                if (alive && recent && running.Contains(path)) { active[path] = now - StaleMs + 30000; continue; }      // a long tool: look again in half a minute
                active.Remove(path); asked.Remove(path); running.Remove(path); waiting.Remove(path);
            }
        }
        return result;
    }

    readonly byte[] scanBuffer = new byte[65536];

    /// <summary>Walks the complete new lines of a file, giving each line's first characters to "line".</summary>
    void Scan(FileStream f, string path, Action<byte> each, Func<string, int> line, ref int result) {
        byte[] buffer = scanBuffer; var prefix = new StringBuilder(); int n;
        while ((n = f.Read(buffer, 0, buffer.Length)) > 0)
            for (int i = 0; i < n; i++) {
                byte b = buffer[i];
                if (b != 10) { if (prefix.Length < 400) prefix.Append((char)b); if (each != null) each(b); continue; }
                offsets[path] = f.Position - n + i + 1;      // only whole lines are consumed
                int found = line(prefix.ToString()); prefix.Clear();
                if (found != 0 && Rank(found) >= Rank(result)) result = found;
            }
    }

    // Codex starts small threads of its own beside the user's (a "guardian review" of each command, for one): each
    // has its own session file with tasks a few seconds long. Their end is not the end of the user's task.
    readonly Dictionary<string, bool> aside = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
    static readonly byte[] threadSource = Encoding.ASCII.GetBytes("\"thread_source\":\""), userThread = Encoding.ASCII.GetBytes("user\""),
        guardian = Encoding.ASCII.GetBytes("guardian_review\""), parentThread = Encoding.ASCII.GetBytes("\"parent_thread_id\":\"");
    const int HeaderMax = 262144;

    static int Find(byte[] data, int n, byte[] mark) {
        for (int i = 0; i + mark.Length <= n; i++) {
            int k = 0;
            while (k < mark.Length && data[i + k] == mark[k]) k++;
            if (k == mark.Length) return i + k;
        }
        return -1;
    }
    static bool Follows(byte[] data, int n, int at, byte[] word) {
        if (at < 0 || at + word.Length > n) return false;
        for (int j = 0; j < word.Length; j++) if (data[at + j] != word[j]) return false;
        return true;
    }

    /// <summary>
    /// Whose thread a Codex session file is, from its header (its first line): 1 the user's, 2 a side thread, 0 not
    /// known yet (the header is still being written). A side thread says so: its source is the guardian review, or
    /// it is not the user's and names a parent thread. Of the header only these marks are looked at.
    /// </summary>
    int Thread(FileStream f, string path) {
        bool known;
        if (aside.TryGetValue(path, out known)) return known ? 2 : 1;
        long back = f.Position;
        var head = new byte[(int)Math.Min(HeaderMax, Math.Max(1, f.Length))];
        f.Position = 0;
        int n = 0, got;
        while (n < head.Length && (got = f.Read(head, n, head.Length - n)) > 0) n += got;
        f.Position = back;
        int end = Array.IndexOf(head, (byte)10, 0, n);
        if (end < 0 && n < HeaderMax) return 0;
        if (end >= 0) n = end;
        int source = Find(head, n, threadSource);
        bool other = source >= 0 && (Follows(head, n, source, guardian) || (!Follows(head, n, source, userThread) && Find(head, n, parentThread) >= 0));
        aside[path] = other;
        return other ? 2 : 1;
    }

    int ReadCodex(FileStream f, string path, long now) {
        int result = 0, thread = Thread(f, path);
        if (thread == 0) return 0;                                           // nothing is consumed: looked at again when the header is whole
        if (thread == 2) { offsets[path] = f.Length; f.Position = f.Length; return 0; }
        Scan(f, path, null, text => {
            switch (codexKind.Match(text).Groups[1].Value) {
                case "task_started": active[path] = now; return Started;
                case "task_complete": return active.Remove(path) ? Finished : 0;
                case "turn_aborted": return active.Remove(path) ? Stopped : 0;
                case "error": active.Remove(path); return Failed;
                case "exec_approval_request": case "apply_patch_approval_request": return active.ContainsKey(path) ? Waiting : 0;
            }
            return 0;
        }, ref result);
        return result;
    }

    int ReadClaude(FileStream f, string path, long now) {
        int result = 0, endAt = 0, toolAt = 0, noteAt = 0; bool ended = false, tool = false, slow = false, note = false;
        var slowAt = new int[slowTools.Length];
        Scan(f, path, b => {
            for (int i = 0; i < slowTools.Length; i++) {
                slowAt[i] = b == slowTools[i][slowAt[i]] ? slowAt[i] + 1 : b == slowTools[i][0] ? 1 : 0;
                if (slowAt[i] == slowTools[i].Length) { slow = true; slowAt[i] = 0; }
            }
            endAt = b == endTurn[endAt] ? endAt + 1 : b == endTurn[0] ? 1 : 0;
            if (endAt == endTurn.Length) { ended = true; endAt = 0; }
            toolAt = b == toolUse[toolAt] ? toolAt + 1 : b == toolUse[0] ? 1 : 0;
            if (toolAt == toolUse.Length) { tool = true; toolAt = 0; }
            noteAt = b == notice[noteAt] ? noteAt + 1 : b == notice[0] ? 1 : 0;
            if (noteAt == notice.Length) { note = true; noteAt = 0; }
        }, text => {
            bool wasEnd = ended, wasTool = tool, wasSlow = slow, wasNote = note;
            ended = tool = slow = note = false; endAt = toolAt = noteAt = 0;
            Array.Clear(slowAt, 0, slowAt.Length);
            // Conversation entries of the main thread carry "isSidechain":false near the start.
            if (text.IndexOf("\"isSidechain\":false", StringComparison.Ordinal) < 0) return 0;
            if (text.IndexOf("\"isApiErrorMessage\":true", StringComparison.Ordinal) >= 0) { active.Remove(path); running.Remove(path); return Failed; }
            if (wasEnd) {
                asked.Remove(path); running.Remove(path);
                if (!active.Remove(path)) return 0;
                if (quiet.Remove(path)) return 0;                                 // the closing words for helpers already celebrated
                // Helpers were started, or are still at work: whether this is the end is decided from their files, in a moment.
                if (spawned.Contains(path) || teams.ContainsKey(path)) { hold[path] = now + GraceMs; return 0; }
                return Finished;
            }
            bool user = text.IndexOf("\"type\":\"user\"", StringComparison.Ordinal) >= 0;
            if (user && text.IndexOf("[Request interrupted by user", StringComparison.Ordinal) >= 0) {     // Esc in the middle of a task
                asked.Remove(path); running.Remove(path); hold.Remove(path); quiet.Remove(path); spawned.Remove(path);
                return active.Remove(path) ? Stopped : 0;     // helpers in the background are not stopped by it
            }
            if (wasTool || user || wasNote) {
                bool fresh = !active.ContainsKey(path), held = hold.Remove(path), team = held || teams.ContainsKey(path);     // a turn goes on: its end is decided when it comes
                active[path] = now;
                if (wasSlow) spawned.Add(path);
                long at;
                if (fresh && !team && wasNote && settled.TryGetValue(path, out at) && now - at < 600000) { quiet.Add(path); fresh = false; }
                // Woken by work it left running in the background (a shell, a monitor) after its task was already told as done: not a new task.
                if (fresh && !team && wasNote && !user) { quiet.Add(path); fresh = false; }
                if (team) fresh = false;                      // a word from the helpers, or a new prompt while they work: she is at it already
                if (wasTool) running.Add(path); else running.Remove(path);
                // A tool was requested: if no result follows for a while, the helper is waiting for a yes or no.
                if (wasTool && !wasSlow && Infer) asked[path] = now; else if (user) asked.Remove(path);
                return fresh ? Started : 0;
            }
            return 0;
        }, ref result);
        return result;
    }

    public void Dispose() { foreach (var watcher in watchers) watcher.Dispose(); }
}

/// <summary>What is going on around her on the computer: sound, power, the user's presence.</summary>
sealed class Ambient {
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class DeviceEnumerator { }
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator {
        [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IntPtr devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
    }
    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice {
        [PreserveSig] int Activate(ref Guid id, int context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object instance);
        [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore store);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }
    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetAt(int index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
    }
    [StructLayout(LayoutKind.Sequential)] struct PropertyKey { public Guid Id; public int Pid; }
    [StructLayout(LayoutKind.Explicit, Size = 24)] struct PropVariant { [FieldOffset(0)] public ushort Type; [FieldOffset(8)] public uint Number; }

    /// <summary>The sound output in use: its identifier, and whether Windows calls it headphones or a headset.</summary>
    public static bool DefaultOutput(out string id, out bool headphones) {
        id = null; headphones = false;
        IMMDevice device = null; IPropertyStore store = null;
        try {
            // Asked every two seconds: the list of devices is opened once and kept, and what is taken from it is given back at once.
            if (outputs == null) outputs = (IMMDeviceEnumerator)new DeviceEnumerator();
            if (outputs.GetDefaultAudioEndpoint(0 /* playback */, 1 /* multimedia */, out device) != 0 || device == null) return false;
            if (device.GetId(out id) != 0 || id == null) return false;
            if (device.OpenPropertyStore(0 /* read */, out store) == 0 && store != null) {
                var formFactor = new PropertyKey { Id = new Guid("1DA5D803-D492-4EDD-8C23-E0C0FFEE7F0E"), Pid = 0 };
                PropVariant value;
                if (store.GetValue(ref formFactor, out value) == 0 && value.Type == 19 /* VT_UI4 */) headphones = value.Number == 3 || value.Number == 5;
            }
            return true;
        } catch (COMException) { outputs = null; return false; } catch (InvalidCastException) { outputs = null; return false; }
        finally {
            if (store != null) Marshal.ReleaseComObject(store);
            if (device != null) Marshal.ReleaseComObject(device);
        }
    }
    [ThreadStatic] static IMMDeviceEnumerator outputs;
    [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioMeterInformation { [PreserveSig] int GetPeakValue(out float peak); }

    IAudioMeterInformation meter;
    long meterAt = long.MinValue / 2;
    int heard, samples;                 // of the last samples, how many had sound
    long activeSince = -1, lastSeen;    // the current stretch of continuous use

    public float Peak { get; private set; }
    /// <summary>Sound has been playing nearly without a pause for about ten seconds.</summary>
    public bool Music { get; private set; }
    public const int Plugged = 1, Unplugged = 2, Charged = 3;
    int powerEvent, wasOnline = -1; bool wasFull;
    /// <summary>The charger was connected, disconnected, or the battery became full since the last call (else 0).</summary>
    public int TakePowerEvent() { int e = powerEvent; powerEvent = 0; return e; }

    // Typing is recognised from its rhythm alone: new input arrives while the pointer stays where it is.
    // No key is ever read.
    public const int TypingAfterMs = 10000;     // steady typing for this long counts
    public const int TypingPauseMs = 2500;      // a pause longer than this ends the spell
    uint inputTick; System.Drawing.Point pointer;
    long keysNow, lastBeat = long.MinValue / 2, spellStart;
    /// <summary>The keyboard has been in steady use for ten seconds and still is.</summary>
    public bool Typing { get { return keysNow - lastBeat <= TypingPauseMs && lastBeat - spellStart >= TypingAfterMs; } }
    /// <summary>Called on every tick of the window.</summary>
    public void Keys(long now) {
        uint tick = Native.LastInputTick();
        System.Drawing.Point at = Cursor.Position;
        // A click with a still pointer is input too, but it is not typing.
        if (GetAsyncKeyState(1) != 0 || GetAsyncKeyState(2) != 0 || GetAsyncKeyState(4) != 0) clickUntil = now + 300;
        if (tick != inputTick && at == pointer && now >= clickUntil) Beat(now);
        inputTick = tick; pointer = at; keysNow = now;
    }
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int mouseButton);
    long clickUntil;
    /// <summary>For the trial: typing or silence as told, without looking at the real keyboard.</summary>
    public void Pretend(long now, bool typing) { if (typing) Beat(now); else keysNow = now; }
    /// <summary>One sign of keyboard use at this time.</summary>
    public void Beat(long now) {
        if (now - lastBeat > TypingPauseMs) spellStart = now;
        lastBeat = now; keysNow = now;
    }

    public bool BatteryLow { get; private set; }
    public bool OnBattery { get; private set; }
    /// <summary>Minutes the user has been at the computer without a real pause.</summary>
    public int WorkMinutes(long now) { return activeSince < 0 ? 0 : (int)((now - activeSince) / 60000); }
    public void RestTaken(long now) { activeSince = now; }

    /// <summary>Called about twice a second.</summary>
    public void Sample(long now, uint idleMs, bool listen) {
        if (idleMs < 5000) { if (activeSince < 0) activeSince = now; lastSeen = now; }
        else if (now - lastSeen > 180000) activeSince = -1;        // three minutes away is a pause
        PowerStatus power = SystemInformation.PowerStatus;
        OnBattery = power.PowerLineStatus == PowerLineStatus.Offline;
        int online = OnBattery ? 0 : 1;
        bool full = !OnBattery && power.BatteryLifePercent >= .995f && (power.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0;
        if (wasOnline >= 0 && online != wasOnline) powerEvent = online == 1 ? Plugged : Unplugged;
        else if (wasOnline >= 0 && full && !wasFull) powerEvent = Charged;
        wasOnline = online; wasFull = full;

        BatteryLow = OnBattery && power.BatteryLifePercent > 0 && power.BatteryLifePercent <= .15f;
        if (!listen) { Music = Video = false; heard = samples = loudRun = 0; return; }
        Peak = pretend ? (pretendSound ? .2f : 0f) : ReadPeak(now);
        bool loud = Peak > .015f;
        samples = Math.Min(samples + 1, 22);
        heard = Math.Max(0, Math.Min(22, heard + (loud ? 1 : -3)));
        loudRun = loud ? Math.Min(loudRun + 1, 1000) : 0;
        Music = samples >= 22 && heard >= 19;
        keptOn = pretend ? pretendKept : ScreenKeptOn();
        Video = Music && keptOn;
        if (Video) videoAt = now;
    }

    int loudRun; bool keptOn; long videoAt = long.MinValue / 2;
    bool pretend, pretendSound, pretendKept;
    /// <summary>A program keeps the display on (read together with the sound).</summary>
    public bool KeptOn { get { return keptOn; } }
    /// <summary>When Video was last true.</summary>
    public long VideoAt { get { return videoAt; } }
    /// <summary>Sound without a single gap for about ten seconds: not a quiet scene.</summary>
    public bool Steady { get { return loudRun >= 22; } }
    /// <summary>For the trial and the checks: sound and "display kept on" as told, without listening to the computer.</summary>
    public void PretendVideo(bool sound, bool kept) { pretend = true; pretendSound = sound; pretendKept = kept; }
    /// <summary>For the trial: as if this sound had been going for ten seconds already.</summary>
    public void Prime() { samples = 22; heard = pretendSound ? 22 : 0; loudRun = pretendSound ? 22 : 0; }

    /// <summary>Sound is playing while a program keeps the screen on, as players and browsers do for a running video.</summary>
    public bool Video { get; private set; }
    /// <summary>True while any program asks Windows to keep the display on.</summary>
    public static bool ScreenKeptOn() {
        uint state;
        try { return CallNtPowerInformation(16 /* SystemExecutionState */, IntPtr.Zero, 0, out state, 4) == 0 && (state & 2 /* ES_DISPLAY_REQUIRED */) != 0; }
        catch (Exception) { return false; }
    }
    [DllImport("powrprof.dll")] static extern int CallNtPowerInformation(int level, IntPtr input, int inputSize, out uint output, int outputSize);

    float ReadPeak(long now) {
        try {
            if (meter == null) {
                if (now - meterAt < 15000) return 0;       // no output device: look again later
                meterAt = now;
                var enumerator = (IMMDeviceEnumerator)new DeviceEnumerator();
                IMMDevice device; object instance;
                Guid id = typeof(IAudioMeterInformation).GUID;
                if (enumerator.GetDefaultAudioEndpoint(0 /* playback */, 1 /* multimedia */, out device) != 0 || device == null) return 0;
                if (device.Activate(ref id, 23 /* CLSCTX_ALL */, IntPtr.Zero, out instance) != 0) return 0;
                meter = (IAudioMeterInformation)instance;
            } else if (now - meterAt > 60000) { meter = null; return Peak; }   // follow a change of output device
            float peak;
            if (meter.GetPeakValue(out peak) != 0) { meter = null; return 0; }
            return peak;
        } catch (COMException) { meter = null; return 0; } catch (InvalidCastException) { meter = null; return 0; }
    }
}
