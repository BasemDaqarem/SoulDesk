using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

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
        try { return File.Exists(SettingsPath) && Has(Parse(File.ReadAllText(SettingsPath)), Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Azusa.exe")); }
        catch (Exception) { return false; }
    }

    /// <summary>Is the hook there, and does it run this copy of the program (and not another one elsewhere)?</summary>
    public static bool PointsAt(string exe) {
        try {
            if (!Installed()) return false;
            string text = File.ReadAllText(SettingsPath);
            return text.IndexOf(exe.Replace("\\", "\\\\"), StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf(exe.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase) >= 0;
        } catch (Exception) { return false; }
    }

    /// <summary>She is being removed: her line goes, and with it the copy of the settings that was made before each change.</summary>
    public static void Leave(string exe) {
        if (PointsAt(exe) && Set(false, exe) != null) return;
        DropCopy();
    }

    /// <summary>Takes the copy of the settings away, unless a line of hers is still in them.</summary>
    static void DropCopy() {
        // Another copy of her still has its line there, or the settings cannot be read: the copy may still be needed.
        try { if (File.Exists(SettingsPath) && Has(Parse(File.ReadAllText(SettingsPath)), null)) return; }
        catch (Exception) { return; }
        try { File.Delete(SettingsPath + ".azusa-backup"); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    /// <summary>
    /// At her start: puts the line in if the setup was told to, and says whether it is there. In her settings "claude" is
    /// 1: wanted, not put in yet (Claude Code may be installed later); 2: put in; 0: turned off. Nothing: nobody was asked, so nothing is changed.
    /// </summary>
    public static bool Start(Settings settings, string exe) {
        bool file, there;
        try { file = File.Exists(SettingsPath); there = file && Has(Parse(File.ReadAllText(SettingsPath)), exe); }
        catch (Exception) { return false; }                                 // it cannot be read just now: that says nothing about the line
        if (settings.Frozen) return there;
        string said = settings.Text("claude", "");
        if (there) { settings.Set("claude", 2); return true; }
        if (said == "2" && file) { settings.Set("claude", 0); return false; }       // the user took it out of the file: it is not put back
        if ((said != "1" && said != "2") || !settings.Watch("helpers") || !Directory.Exists(Path.GetDirectoryName(SettingsPath))) return false;
        string error = Set(true, exe);
        if (error != null) { Log.Write("claude", new IOException(error)); return false; }
        settings.Set("claude", 2);
        return true;
    }

    /// <summary>For the checks: another program that saves just then.</summary>
    internal static Action Meanwhile;

    /// <summary>Turns the hook on or off. Returns null, or what went wrong (the file is then untouched).</summary>
    public static string Set(bool on, string exe) {
        string path = SettingsPath, temp = path + ".azusa-tmp";
        try {
            for (int tries = 1; ; tries++) {
                string before = File.Exists(path) ? File.ReadAllText(path) : null;
                string after = Apply(before ?? "{}", on, exe);
                Parse(after);                                                   // what is written must read back
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                if (before != null) { File.Copy(path, path + ".azusa-backup", true); using (var copy = new FileStream(path + ".azusa-backup", FileMode.Open, FileAccess.Write)) copy.Flush(true); }
                byte[] bytes = new UTF8Encoding(false).GetBytes(after);
                // Really on the disk before it takes the place of the old one: this file is not hers, and a power cut must not cost it.
                using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None)) { file.Write(bytes, 0, bytes.Length); file.Flush(true); }
                if (Meanwhile != null) Meanwhile();
                // Claude Code or an editor may have saved since it was read: then all is done again from what is there now, so that nothing of theirs is lost.
                if ((File.Exists(path) ? File.ReadAllText(path) : null) != before) {
                    if (tries < 5) continue;
                    throw new IOException(Tongue.T("ملف settings.json يتغيّر الآن. حاول بعد قليل."));
                }
                if (before != null) File.Replace(temp, path, null); else File.Move(temp, path);
                break;
            }
            if (!on) DropCopy();
            return null;
        } catch (Exception error) {
            // Her own half-done copy does not stay behind; the settings themselves are where they were.
            try { if (File.Exists(path)) File.Delete(temp); } catch (Exception) { }
            return error.Message;
        }
    }

    const string NotJson = "ملف settings.json فيه خطأ في الكتابة (ليس JSON سليماً).";
    static Dictionary<string, object> Parse(string json) {
        Dictionary<string, object> root;
        // The parser's own message holds the text it could not read, keys and all, and this one is shown in a box: only that it failed is said.
        try { root = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 1 << 26 }.DeserializeObject(json) as Dictionary<string, object>; }
        catch (ArgumentException) { throw new FormatException(Tongue.T(NotJson)); } catch (InvalidOperationException) { throw new FormatException(Tongue.T(NotJson)); }
        if (root == null) throw new FormatException("settings.json is not a JSON object");
        return root;
    }

    /// <summary>Is this the line of this copy? A fork beside it has a line of its own, which is left alone.</summary>
    /// <param name="exe">Null: the line of any copy that is still there.</param>
    /// <param name="gone">Also count the line of a copy that is no longer there (its folder was moved or deleted).</param>
    static bool Ours(object handler, string exe, bool gone) {
        var h = handler as Dictionary<string, object>;
        object command, args;
        if (h == null || !h.TryGetValue("command", out command) || !h.TryGetValue("args", out args)) return false;
        var list = args as object[];
        return command is string && ((string)command).EndsWith("Azusa.exe", StringComparison.OrdinalIgnoreCase)
            && (exe == null ? File.Exists((string)command) : ((string)command).Replace('/', '\\').Equals(exe, StringComparison.OrdinalIgnoreCase) || gone && !File.Exists((string)command))
            && list != null && list.Length > 0 && "signal".Equals(list[0]);
    }

    static bool Has(Dictionary<string, object> root, string exe) {
        object hooks, groups, inner;
        if (!root.TryGetValue("hooks", out hooks) || !(hooks is Dictionary<string, object>)) return false;
        if (!((Dictionary<string, object>)hooks).TryGetValue("Notification", out groups) || !(groups is object[])) return false;
        foreach (object group in (object[])groups) {
            var g = group as Dictionary<string, object>;
            if (g != null && g.TryGetValue("hooks", out inner) && inner is object[])
                foreach (object handler in (object[])inner) if (Ours(handler, exe, false)) return true;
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
                foreach (object handler in (object[])inner) if (!Ours(handler, exe, true)) kept.Add(handler);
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
