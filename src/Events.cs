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
    public const int Drive = 1, Offline = 2, Online = 3, Downloaded = 4, Headphones = 5, Speakers = 6, Asked = 7;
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

    void Post(int what) { lock (queue) if (queue.Count < 8) queue.Enqueue(what); }

    /// <summary>The next thing that happened, or 0. Called about twice a second.</summary>
    public int Take(long now) {
        ReadSignals();
        if (now >= nextLook) { nextLook = now + LookMs; Look(); }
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

    public void Dispose() { if (downloads != null) downloads.Dispose(); }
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
    bool hook;                  // Claude Code tells her directly when it waits for permission
    string occasion;            // today's special greeting, said once after the hello

    void LoadEvents() {
        hook = ClaudeHook.Installed();
        agents.Infer = !hook;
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
