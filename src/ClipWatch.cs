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
        public long CopyAt, PasteAt, ShotAt; public bool Cut, Again;      // Again: the same thing was pasted before
        public static News None { get { News n; n.CopyAt = n.PasteAt = n.ShotAt = -1; n.Cut = n.Again = false; return n; } }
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
    uint seq, pastedSeq; int downMask; long keyAt = -1, pasteKeyAt = -1, nextHook; bool keyCut, complained;
    volatile bool stop;

    /// <summary>False in the trial: the hook and the listener are installed, but what really happens is ignored.</summary>
    public volatile bool Live;
    public volatile bool Installed, ListenerOk;
    public int Copies, Cuts, Pastes;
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
        Installed = keyHook != IntPtr.Zero;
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
            lock (gate) { news.PasteAt = pasteKeyAt = now; news.Again = pastedSeq == seq; pastedSeq = seq; Pastes++; }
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
            else if (!keyed && pasteKeyAt >= 0 && now - pasteKeyAt <= KeyMs) { pastedSeq = at; told = "changed during a paste: ignored"; }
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
