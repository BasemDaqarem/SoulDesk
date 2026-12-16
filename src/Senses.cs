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
    public const int Started = 3, Finished = 4, Failed = 5, Waiting = 6, Stopped = 7;
    const long AskMs = 25000;                    // a tool request left unanswered this long: the helper is waiting for the user
    const long StaleMs = 5 * 60 * 1000;          // a silent Claude session stops counting as busy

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

    public bool Busy { get { return active.Count > 0; } }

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

    void Mark(object sender, FileSystemEventArgs e) { lock (pending) pending.Add(e.FullPath); }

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
                    foreach (var file in new DirectoryInfo(root).EnumerateFiles("*.jsonl", SearchOption.AllDirectories)) {
                        if (file.FullName.IndexOf(Path.DirectorySeparatorChar + "subagents" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) >= 0) continue;   // side threads never start or end a task
                        // Unknown at the first look: history, skip to its end. Unknown later: created since, all of it is new.
                        if (!offsets.ContainsKey(file.FullName)) offsets[file.FullName] = started ? 0 : file.Length;
                        if (file.LastWriteTimeUtc >= since) recent.Add(new KeyValuePair<DateTime, string>(file.LastWriteTimeUtc, file.FullName));
                    }
                } catch (IOException) { } catch (UnauthorizedAccessException) { }
            started = true;
            recent.Sort((a, b) => b.Key.CompareTo(a.Key));
            live = new string[Math.Min(MaxLive, recent.Count)];
            for (int i = 0; i < live.Length; i++) live[i] = recent[i].Value;
        }
        lock (pending) foreach (string path in live) pending.Add(path);
    }

    /// <summary>Reads what was appended since the last call. Returns Started, Finished, Failed or 0.</summary>
    public int Poll(long now) {
        Probe(now);
        string[] files;
        lock (pending) { files = new string[pending.Count]; pending.CopyTo(files); pending.Clear(); }
        int result = 0;
        foreach (string path in files)
            try {
                bool claude = path.StartsWith(claudeRoot, StringComparison.OrdinalIgnoreCase);
                using (var f = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) {
                    long start;
                    offsets.TryGetValue(path, out start);
                    f.Position = start <= f.Length ? start : 0;
                    int found = claude ? ReadClaude(f, path, now) : ReadCodex(f, path, now);
                    if (found != 0) result = found;
                }
            } catch (IOException) { } catch (UnauthorizedAccessException) { }
        if (asked.Count > 0) {
            string waited = null;
            foreach (var pair in asked) if (now - pair.Value > AskMs) waited = pair.Key;
            if (waited != null) { asked.Remove(waited); if (result == 0 && active.ContainsKey(waited)) result = Waiting; }      // said once per request
        }
        if (active.Count > 0) {
            var silent = new List<string>();
            foreach (var pair in active) if (now - pair.Value > StaleMs && pair.Key.StartsWith(claudeRoot, StringComparison.OrdinalIgnoreCase)) silent.Add(pair.Key);
            bool alive = silent.Count > 0 && running.Count > 0 && Alive();
            foreach (string path in silent) {
                if (alive && running.Contains(path)) { active[path] = now - StaleMs + 30000; continue; }      // a long tool: look again in half a minute
                active.Remove(path); asked.Remove(path); running.Remove(path);
            }
        }
        return result;
    }

    /// <summary>Walks the complete new lines of a file, giving each line's first characters to "line".</summary>
    void Scan(FileStream f, string path, Action<byte> each, Func<string, int> line, ref int result) {
        var buffer = new byte[65536]; var prefix = new StringBuilder(); int n;
        while ((n = f.Read(buffer, 0, buffer.Length)) > 0)
            for (int i = 0; i < n; i++) {
                byte b = buffer[i];
                if (b != 10) { if (prefix.Length < 400) prefix.Append((char)b); if (each != null) each(b); continue; }
                offsets[path] = f.Position - n + i + 1;      // only whole lines are consumed
                int found = line(prefix.ToString()); prefix.Clear();
                if (found != 0) result = found;
            }
    }

    int ReadCodex(FileStream f, string path, long now) {
        int result = 0;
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
        int result = 0, endAt = 0, toolAt = 0; bool ended = false, tool = false, slow = false;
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
        }, text => {
            bool wasEnd = ended, wasTool = tool, wasSlow = slow;
            ended = tool = slow = false; endAt = toolAt = 0;
            Array.Clear(slowAt, 0, slowAt.Length);
            // Conversation entries of the main thread carry "isSidechain":false near the start.
            if (text.IndexOf("\"isSidechain\":false", StringComparison.Ordinal) < 0) return 0;
            if (text.IndexOf("\"isApiErrorMessage\":true", StringComparison.Ordinal) >= 0) { active.Remove(path); running.Remove(path); return Failed; }
            if (wasEnd) { asked.Remove(path); running.Remove(path); return active.Remove(path) ? Finished : 0; }
            bool user = text.IndexOf("\"type\":\"user\"", StringComparison.Ordinal) >= 0;
            if (user && text.IndexOf("[Request interrupted by user", StringComparison.Ordinal) >= 0) {     // Esc in the middle of a task
                asked.Remove(path); running.Remove(path);
                return active.Remove(path) ? Stopped : 0;
            }
            if (wasTool || user) {
                bool fresh = !active.ContainsKey(path);
                active[path] = now;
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
        try {
            var enumerator = (IMMDeviceEnumerator)new DeviceEnumerator();
            IMMDevice device; IPropertyStore store;
            if (enumerator.GetDefaultAudioEndpoint(0 /* playback */, 1 /* multimedia */, out device) != 0 || device == null) return false;
            if (device.GetId(out id) != 0 || id == null) return false;
            if (device.OpenPropertyStore(0 /* read */, out store) == 0 && store != null) {
                var formFactor = new PropertyKey { Id = new Guid("1DA5D803-D492-4EDD-8C23-E0C0FFEE7F0E"), Pid = 0 };
                PropVariant value;
                if (store.GetValue(ref formFactor, out value) == 0 && value.Type == 19 /* VT_UI4 */) headphones = value.Number == 3 || value.Number == 5;
            }
            return true;
        } catch (COMException) { return false; } catch (InvalidCastException) { return false; }
    }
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
        if (!listen) { Music = false; heard = samples = 0; return; }
        Peak = ReadPeak(now);
        samples = Math.Min(samples + 1, 22);
        heard = Math.Max(0, Math.Min(22, heard + (Peak > .015f ? 1 : -3)));
        Music = samples >= 22 && heard >= 19;
        Video = Music && ScreenKeptOn();
    }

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
