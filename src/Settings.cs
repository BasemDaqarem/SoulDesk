using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

/// <summary>Named settings in a small "key=value" text file. Unknown or damaged entries fall back to defaults.</summary>
sealed class Settings {
    readonly string path;
    readonly SortedDictionary<string, string> values = new SortedDictionary<string, string>(StringComparer.Ordinal);

    public Settings(string file) {
        path = file;
        // Only a file that is not there means a new user. One that cannot be read just now (a virus scanner, a backup) is
        // tried again for a second; after that nothing is saved in this run, so that what it holds is not written over.
        for (int tries = 1; ; tries++)
            try {
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8)) {
                    int cut = line.IndexOf('=');
                    if (cut > 0) values[line.Substring(0, cut).Trim()] = line.Substring(cut + 1).Trim();
                }
                return;
            }
            catch (FileNotFoundException) { return; } catch (DirectoryNotFoundException) { return; }
            catch (IOException) { if (GivesUp(tries)) return; } catch (UnauthorizedAccessException) { if (GivesUp(tries)) return; }
    }

    bool GivesUp(int tries) {
        if (tries >= 10) { Frozen = Unread = true; return true; }
        System.Threading.Thread.Sleep(100);
        return false;
    }

    /// <summary>A date as it is kept, the same whatever calendar Windows is set to.</summary>
    public static string DayText(DateTime day) { return day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
    /// <summary>The date that was kept; MinValue when there is none. A year before 2000 was written in another calendar by an earlier version: also none.</summary>
    public static DateTime DayOf(string text) {
        DateTime day;
        return DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day) && day.Year >= 2000 ? day : DateTime.MinValue;
    }

    /// <summary>When set, nothing is written to disk.</summary>
    public bool Frozen;
    /// <summary>The file is there but could not be read: what the user has chosen is not known in this run.</summary>
    public bool Unread { get; private set; }

    bool missed, logged;
    /// <summary>What the user chooses now is not kept: the last save did not reach the disk, or the file could not be read and is left alone.</summary>
    public bool Losing { get { return missed || Unread; } }

    public string Text(string key, string fallback) { string v; return values.TryGetValue(key, out v) ? v : fallback; }
    public int Int(string key, int fallback, int min, int max) {
        int v;
        return int.TryParse(Text(key, ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) && v >= min && v <= max ? v : fallback;
    }
    /// <summary>May she watch or listen for this? Yes, until the user turns it off; no, while it is not known whether the user did.</summary>
    public bool Watch(string key) { return !Unread && Flag(key, true); }
    public bool Flag(string key, bool fallback) { return Int(key, fallback ? 1 : 0, 0, 1) != 0; }
    public void Set(string key, string value) { values[key] = value; }
    public void Set(string key, int value) { values[key] = value.ToString(CultureInfo.InvariantCulture); }
    public void Set(string key, bool value) { values[key] = value ? "1" : "0"; }

    /// <summary>Writes to a temporary file first, and waits until it is really on the disk, so neither a crash nor a power cut can leave half a settings file.</summary>
    public void Save() {
        if (Frozen) return;
        var text = new StringBuilder();
        foreach (var pair in values) text.Append(pair.Key).Append('=').Append(pair.Value).Append("\r\n");
        byte[] bytes = new UTF8Encoding(false).GetBytes(text.ToString());
        Exception error = null;
        for (int tries = 0; tries < 3; tries++) {           // a virus scanner or a backup may hold the file for a moment
            if (tries > 0) System.Threading.Thread.Sleep(40);
            error = Write(bytes);
            if (error == null) { missed = logged = false; return; }
        }
        missed = true;
        try { File.Delete(path + ".tmp"); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        if (!logged) { logged = true; Log.Write("settings not saved", error); }
    }

    Exception Write(byte[] bytes) {
        try {
            string temp = path + ".tmp";
            using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None)) { file.Write(bytes, 0, bytes.Length); file.Flush(true); }
            if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path);
            return null;
        } catch (IOException error) { return error; } catch (UnauthorizedAccessException error) { return error; }
    }
}

static class Log {
    static readonly string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "azusa.log");
    /// <summary>For the checks that let something go wrong on purpose.</summary>
    internal static bool Off;
    public static void Write(string where, Exception error) {
        if (Off) return;
        try {
            if (File.Exists(file) && new FileInfo(file).Length > 200000) File.Delete(file);
            File.AppendAllText(file, DateTime.Now.ToString("s") + " " + where + ": " + error + "\r\n");
        } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
