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
        AllyKill = 23, AllyDied = 24, TheirObjective = 25, Aced = 26, Turret = 27, TurretLost = 28, DiedFunny = 29,
        Double = 30,            // two kills in a row
        DiedFlashed = 31,       // the player used Flash and died within seconds all the same
        Revived = 32,           // the player is alive again
        Healed = 33,            // back at the base, the player's health filled up
        Item = 34,              // a finished item was bought
        Level = 35,             // level 6, 11 or 16
        Farm = 36,              // another fifty minions
        Survived = 37,          // almost dead, and still alive some seconds later
        Recall = 38;            // the player pressed the key that takes them home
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
                downloads.Renamed += (s, e) => { if (IsPartial(e.OldName) && !IsPartial(e.Name) && !e.OldName.StartsWith("~", StringComparison.Ordinal)) Post(Downloaded); };      // "~WRD0001.tmp": Word saving a document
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

    /// <summary>Several of a kind before the next look are one piece of news.</summary>
    public void Post(int what) { lock (queue) if (queue.Count < 8 && !queue.Contains(what)) queue.Enqueue(what); }

    /// <summary>After a pause: what happened meanwhile is no news any more. Only a question that was asked is still open.</summary>
    public void Forget() {
        lock (queue) { bool asked = queue.Contains(Asked); queue.Clear(); if (asked) queue.Enqueue(Asked); }
        drives = Environment.GetLogicalDrives(); online = -1; onlineVotes = 0; soundKnown = false;      // nor is what was plugged in or lost
    }

    // ------------------------------------------------------------------ reading

    long pdfSince = -1, pdfSeen = -1;
    /// <summary>The user is reading: a PDF or a Word document has been in front for twenty seconds, and has not been gone for more than twenty.</summary>
    public bool PdfOpen;
    static readonly string[] readers = { "acrobat", "acrord32", "sumatrapdf", "foxitpdfreader", "foxitreader", "pdfxedit", "pdfxcview", "okular", "evince", "winword", "wordpad" };

    /// <summary>Is a PDF or a Word document in front? A glance at another window and back does not end the reading.</summary>
    void Reading(long now) {
        string process, title;
        Native.Foreground(out process, out title);
        bool pdf = Array.IndexOf(readers, process) >= 0 || title.IndexOf(".pdf", StringComparison.OrdinalIgnoreCase) >= 0 || title.IndexOf(".docx", StringComparison.OrdinalIgnoreCase) >= 0;
        if (!pdf) { if (pdfSeen < 0 || now - pdfSeen > 20000) { pdfSince = -1; PdfOpen = false; } return; }
        if (pdfSince < 0) pdfSince = now;
        pdfSeen = now;
        if (now - pdfSince >= 20000) PdfOpen = true;
    }

    /// <summary>The next thing that happened, or 0. Called about twice a second.</summary>
    /// <param name="devices">Look at drives, the connection, the sound output and finished downloads.</param>
    /// <param name="reading">Look whether a document is in front.</param>
    public int Take(long now, bool devices = true, bool reading = true) {
        ReadSignals();
        Watch(devices);
        if (now >= nextLook) {
            nextLook = now + LookMs;
            if (devices) Look();
            if (reading) Reading(now); else { pdfSince = pdfSeen = -1; PdfOpen = false; }
        }
        lock (queue) return queue.Count > 0 ? queue.Dequeue() : 0;
    }

    bool watched;
    /// <summary>What the user turned off is not looked at. Turned on again, she starts from how things are then: that is no news.</summary>
    void Watch(bool on) {
        if (on == watched) return;
        watched = on;
        try { if (downloads != null) downloads.EnableRaisingEvents = on; } catch (IOException) { } catch (ArgumentException) { }
        drives = Environment.GetLogicalDrives(); online = -1; onlineVotes = 0; soundKnown = false;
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
