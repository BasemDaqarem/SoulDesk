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
        try {
            foreach (string line in File.ReadAllLines(path, Encoding.UTF8)) {
                int cut = line.IndexOf('=');
                if (cut > 0) values[line.Substring(0, cut).Trim()] = line.Substring(cut + 1).Trim();
            }
        } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    /// <summary>When set, nothing is written to disk.</summary>
    public bool Frozen;

    public bool Has(string key) { return values.ContainsKey(key); }
    public string Text(string key, string fallback) { string v; return values.TryGetValue(key, out v) ? v : fallback; }
    public int Int(string key, int fallback, int min, int max) {
        int v;
        return int.TryParse(Text(key, ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) && v >= min && v <= max ? v : fallback;
    }
    public bool Flag(string key, bool fallback) { return Int(key, fallback ? 1 : 0, 0, 1) != 0; }
    public void Set(string key, string value) { values[key] = value; }
    public void Set(string key, int value) { values[key] = value.ToString(CultureInfo.InvariantCulture); }
    public void Set(string key, bool value) { values[key] = value ? "1" : "0"; }

    /// <summary>Writes to a temporary file first so a crash cannot leave half a settings file.</summary>
    public void Save() {
        if (Frozen) return;
        try {
            var text = new StringBuilder();
            foreach (var pair in values) text.Append(pair.Key).Append('=').Append(pair.Value).Append("\r\n");
            string temp = path + ".tmp";
            File.WriteAllText(temp, text.ToString(), new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path);
        } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}

static class Log {
    static readonly string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "azusa.log");
    public static void Write(string where, Exception error) {
        try {
            if (File.Exists(file) && new FileInfo(file).Length > 200000) File.Delete(file);
            File.AppendAllText(file, DateTime.Now.ToString("s") + " " + where + ": " + error + "\r\n");
        } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
