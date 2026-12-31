using System;
using System.Runtime.InteropServices;
using System.Threading;

/// <summary>
/// Two keys during a match of League of Legends: the one Flash is on (D or F) and B, the key that sends the player home.
/// The game does not say when either is used, so while a match runs, and only then, Windows is asked forty times a second
/// whether one of these two keys is down. Nothing else on the keyboard is looked at, there is no hook, and all that is
/// kept is the time of the last press of each, in memory, until the match is over. No key is counted, stored or sent.
/// </summary>
sealed class GameKeys : IDisposable {
    public const int None = 0, D = 0x44, F = 0x46, B = 0x42;
    const int LookMs = 25;
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);

    readonly Func<int, bool> down;
    readonly Func<bool> inFront;
    readonly Func<long> clock;
    readonly System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
    volatile bool stop, active;
    volatile int flashKey;
    bool flashWas, recallWas;
    long flashAt = -1, recallAt = -1;
    Thread thread;

    public GameKeys() : this(null, null, null, true) { }

    /// <param name="down">Is this key down right now? Null: Windows is asked.</param>
    /// <param name="inFront">Is the game the window in front? Null: Windows is asked.</param>
    /// <param name="threaded">False for the checks, which call Look themselves.</param>
    public GameKeys(Func<int, bool> down, Func<bool> inFront, Func<long> clock, bool threaded) {
        this.down = down ?? (key => (GetAsyncKeyState(key) & 0x8000) != 0);
        this.inFront = inFront ?? GameInFront;
        this.clock = clock ?? (() => watch.ElapsedMilliseconds);
        if (threaded) { thread = new Thread(Run) { IsBackground = true, Name = "game keys" }; thread.Start(); }
    }

    static bool GameInFront() {
        string process, title;
        Native.Foreground(out process, out title);
        return process.StartsWith("league of legends", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The clock these times are told in.</summary>
    public long Now { get { return clock(); } }
    /// <summary>When the key Flash is on was last pressed in the game, or -1.</summary>
    public long FlashAt { get { return Interlocked.Read(ref flashAt); } }
    /// <summary>When B was last pressed in the game, or -1.</summary>
    public long RecallAt { get { return Interlocked.Read(ref recallAt); } }

    /// <summary>A match runs, and Flash is on this key (D, F, or None when the player does not have it). Outside a match nothing is looked at, and what was kept is forgotten.</summary>
    public void Watch(bool match, int flash) {
        flashKey = flash;
        if (match == active) return;
        active = match;
        if (!match) { Interlocked.Exchange(ref flashAt, -1); Interlocked.Exchange(ref recallAt, -1); flashWas = recallWas = false; }
    }

    void Run() {
        while (!stop) {
            if (active) { Look(); Thread.Sleep(LookMs); }
            else Thread.Sleep(500);
        }
    }

    /// <summary>One look at the two keys. A key that is held counts once; with Ctrl, Alt or Shift it is another command and counts for nothing.</summary>
    public void Look() {
        if (!active) return;
        int flash = flashKey;
        bool f = flash != None && down(flash), b = down(B);
        bool flashed = f && !flashWas, recalled = b && !recallWas;
        flashWas = f; recallWas = b;
        if (!flashed && !recalled) return;
        if (down(0x11) || down(0x12) || down(0x10) || !inFront()) return;       // Ctrl, Alt, Shift; or typed into another program
        long now = clock();
        if (flashed) Interlocked.Exchange(ref flashAt, now);
        if (recalled) Interlocked.Exchange(ref recallAt, now);
    }

    public void Dispose() { stop = true; }
}
