using System;
using System.Drawing;
using System.Runtime.InteropServices;

/// <summary>Win32 calls used by the app, in one place.</summary>
static class Native {
    public const int WS_EX_TOPMOST = 0x8, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80,
                     WS_EX_LAYERED = 0x80000, WS_EX_NOACTIVATE = 0x8000000;
    public const int WM_TICK = 0x8001;            // WM_APP + 1: "a frame is due"
    public const int SW_HIDE = 0, SW_SHOWNOACTIVATE = 4;
    const int ULW_ALPHA = 2;

    [StructLayout(LayoutKind.Sequential)]
    public struct BITMAPINFOHEADER {
        public int biSize, biWidth, biHeight; public short biPlanes, biBitCount;
        public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
    }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct BLENDFUNCTION { public byte Op, Flags, Alpha, Format; }
    [StructLayout(LayoutKind.Sequential)]
    struct LASTINPUTINFO { public uint cbSize, dwTime; }

    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr dst, IntPtr pos, ref Size size,
        IntPtr src, ref Point srcPos, int key, ref BLENDFUNCTION blend, int flags);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hwnd, int cmd);
    [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr hwnd, int index);
    [DllImport("user32.dll")] static extern int SetWindowLongW(IntPtr hwnd, int index, int value);

    /// <summary>Lets clicks fall through the window to whatever is under it (a game), or takes them again.</summary>
    public static void ClickThrough(IntPtr hwnd, bool on) {
        int style = GetWindowLongW(hwnd, -20 /* GWL_EXSTYLE */);
        SetWindowLongW(hwnd, -20, on ? style | WS_EX_TRANSPARENT : style & ~WS_EX_TRANSPARENT);
    }
    public static bool IsClickThrough(IntPtr hwnd) { return (GetWindowLongW(hwnd, -20) & WS_EX_TRANSPARENT) != 0; }
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr icon);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    /// <summary>Is the main mouse button down right now? (The right one for a left-handed mouse.) Only the button: no key is looked at.</summary>
    public static bool ButtonDown() { return GetAsyncKeyState(System.Windows.Forms.SystemInformation.MouseButtonsSwapped ? 2 : 1) < 0; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO info);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER info, int usage,
        out IntPtr bits, IntPtr section, int offset);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("kernel32.dll", EntryPoint = "RtlZeroMemory")] public static extern void Zero(IntPtr dst, IntPtr bytes);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr CreateWaitableTimerExW(IntPtr attr, string name, uint flags, uint access);
    [DllImport("kernel32.dll")]
    public static extern bool SetWaitableTimer(IntPtr timer, ref long due, int period, IntPtr fn, IntPtr arg, bool resume);
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);

    /// <summary>The system tick of the last keyboard or mouse input (it changes when there is new input).</summary>
    public static uint LastInputTick() {
        var info = new LASTINPUTINFO { cbSize = 8 };
        return GetLastInputInfo(ref info) ? info.dwTime : 0;
    }

    /// <summary>Milliseconds since the last keyboard or mouse input anywhere in the session.</summary>
    public static uint IdleMs() {
        var info = new LASTINPUTINFO { cbSize = 8 };
        return GetLastInputInfo(ref info) ? unchecked((uint)Environment.TickCount - info.dwTime) : 0;
    }

    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    // What kind of program has the whole screen. The lists are the usual full-screen programs; anything else is taken for a game.
    public const int KindUnknown = 0, KindGame = 1, KindBrowser = 2, KindPlayer = 3, KindCall = 4, KindSlides = 5, KindOther = 6, KindFrame = 7;
    public static readonly string[] KindNames = { "unknown", "game", "browser", "player", "call", "slides", "other", "app frame" };
    static readonly string[] browsers = { "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "chromium", "librewolf", "waterfox" };
    static readonly string[] players = { "vlc", "mpv", "mpvnet", "mpc-hc", "mpc-hc64", "mpc-be", "mpc-be64", "wmplayer", "video.ui", "microsoft.media.player",
        "potplayer", "potplayermini", "potplayermini64", "kmplayer", "kmplayer64", "smplayer", "gom", "gomplayer", "qqplayer", "5kplayer", "mediaplayer", "zune" };
    static readonly string[] playerFrames = { "Movies & TV", "Films & TV", "Media Player" };       // Store players: their window belongs to the frame host
    static readonly string[] films = { ".mp4", ".mkv", ".avi", ".mov", ".webm", ".wmv", ".m4v", ".flv", ".mpg", ".mpeg" };       // not ".ts": that is TypeScript far more often than video
    static readonly string[] calls = { "zoom", "ms-teams", "teams", "skype", "discord", "slack", "webex", "atmgr" };
    static readonly string[] slides = { "powerpnt", "soffice.bin" };
    static readonly string[] others = { "explorer", "photos", "obs64", "acrobat", "acrord32", "code", "devenv", "windowsterminal",
        "league of legends", "leagueclientux", "leagueclient", "riot client" };       // that game tells her itself when a match starts
    static readonly string[] callTitles = { "Meet - ", "Google Meet", "Zoom", "Microsoft Teams", "Jitsi", "Whereby" };       // a call in a browser tab

    /// <summary>The kind of the program in front, from its process name (lower case) and the title of its window.</summary>
    public static int Kind(string process, string title) {
        if (string.IsNullOrEmpty(process)) return KindUnknown;
        if (Array.IndexOf(calls, process) >= 0) return KindCall;
        if (Array.IndexOf(browsers, process) >= 0) {
            foreach (string t in callTitles) if (title != null && title.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0) return KindCall;
            return KindBrowser;
        }
        if (Array.IndexOf(players, process) >= 0) return KindPlayer;
        if (Array.IndexOf(slides, process) >= 0) return KindSlides;
        if (process == "applicationframehost") {
            foreach (string t in playerFrames) if (title != null && title.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0) return KindPlayer;
            return KindFrame;
        }      // the window of a Store app: a player (Films & TV) as well as anything else
        if (Array.IndexOf(others, process) >= 0) return KindOther;
        // Any other program whose window is named after a video file is a player too, whatever it is called.
        if (title != null) foreach (string f in films) { int at = title.IndexOf(f, StringComparison.OrdinalIgnoreCase); if (at > 0 && (at + f.Length == title.Length || !char.IsLetterOrDigit(title[at + f.Length]))) return KindPlayer; }
        return KindGame;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(IntPtr window, System.Text.StringBuilder text, int max);

    /// <summary>The program in front (lower case, without ".exe") and the title of its window; empty when unknown.</summary>
    public static void Foreground(out string process, out string title) { bool self; Foreground(out process, out title, out self); }

    public const int WM_POWERBROADCAST = 0x218, PBT_POWERSETTINGCHANGE = 0x8013;
    [DllImport("user32.dll")] static extern IntPtr RegisterPowerSettingNotification(IntPtr window, ref Guid setting, int flags);
    /// <summary>Asks Windows to tell this window when the display goes off and comes on again.</summary>
    public static void WatchDisplay(IntPtr window) {
        try { var display = new Guid("6FE69556-704A-47A0-8F24-C28D936FDA47"); RegisterPowerSettingNotification(window, ref display, 0); }
        catch (Exception) { }       // an old Windows: she simply goes on drawing
    }

    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, uint id);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(IntPtr process, int flags, System.Text.StringBuilder name, ref int size);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();

    /// <summary>Her own process, asked once.</summary>
    public static readonly uint OwnProcess = GetCurrentProcessId();

    static readonly System.Collections.Generic.Dictionary<uint, string> names = new System.Collections.Generic.Dictionary<uint, string>();
    static long namesAt;

    /// <summary>
    /// The name of a program, lower case, without ".exe": what the task manager shows. Asked of that one process
    /// only (the general way lists every process on the computer each time, which costs milliseconds), and
    /// remembered for a few seconds, since the program in front is asked about again and again.
    /// </summary>
    public static string ProcessName(uint id) {
        long now = Environment.TickCount;
        lock (names) {
            if (now - namesAt > 5000 || now < namesAt || names.Count > 64) { names.Clear(); namesAt = now; }     // a process number is given out again after its program has gone
            string known;
            if (names.TryGetValue(id, out known)) return known;
        }
        string name = null;
        IntPtr process = OpenProcess(0x1000 /* query limited information */, false, id);
        if (process != IntPtr.Zero) {
            try {
                var path = new System.Text.StringBuilder(1024);
                int size = path.Capacity;
                if (QueryFullProcessImageNameW(process, 0, path, ref size)) name = System.IO.Path.GetFileNameWithoutExtension(path.ToString(0, size));
            } finally { CloseHandle(process); }
        }
        if (string.IsNullOrEmpty(name))        // a protected program: the slow way still knows its name
            using (var p = System.Diagnostics.Process.GetProcessById((int)id)) name = p.ProcessName;
        name = name.ToLowerInvariant();
        lock (names) names[id] = name;
        return name;
    }

    /// <summary>One of her own windows (her menu, the mood panel, the settings) is in front. Nothing else is asked about it.</summary>
    public static bool OwnFront() { uint id; GetWindowThreadProcessId(GetForegroundWindow(), out id); return id == OwnProcess; }

    /// <summary>The same, with the window itself. "self": it is one of her own windows (her menu, the mood panel).</summary>
    public static IntPtr Foreground(out string process, out string title, out bool self) {
        process = ""; title = ""; self = false;
        IntPtr window = IntPtr.Zero;
        try {
            window = GetForegroundWindow();
            uint id;
            GetWindowThreadProcessId(window, out id);
            if (id == 0) return window;
            self = id == OwnProcess;
            var text = new System.Text.StringBuilder(512);
            GetWindowTextW(window, text, text.Capacity);
            title = text.ToString();
            process = ProcessName(id);
        } catch (Exception) { }
        return window;
    }

    /// <summary>
    /// A guess: the program in front is a game when it is none of the usual full-screen programs
    /// (browsers, players, slides, calls). Meant to be asked when the screen has just become busy.
    /// </summary>
    delegate bool WindowProc(IntPtr window, IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(WindowProc each, IntPtr data);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out RECT rect);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int WindowLong(IntPtr window, int index);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    /// <summary>
    /// Round corners for a window without a frame, and a thin line of the given colour around it. Windows 11 does both itself
    /// (smoothly, and its shadow follows the corners); false where it does not, and the window stays as it was.
    /// </summary>
    public static bool Rounded(IntPtr window, System.Drawing.Color edge) {
        try {
            int corners = 2, colour = edge.R | edge.G << 8 | edge.B << 16;          // 33: the corners (2: round); 34: the colour of the line, as 0x00BBGGRR
            if (DwmSetWindowAttribute(window, 33, ref corners, 4) != 0) return false;
            DwmSetWindowAttribute(window, 34, ref colour, 4);
            return true;
        } catch (Exception) { return false; }
    }

    /// <summary>
    /// A video player whose window covers a whole screen, whether or not it is the window in front (a player
    /// started from another program often is not). Windows are looked at from the top down, and on each screen the
    /// first one that covers it decides: a player hidden behind another full-screen window is not a film being watched.
    /// </summary>
    public static bool FullScreenPlayer(out IntPtr window, out string process, out string title) {
        IntPtr found = IntPtr.Zero; string name = "", text = "";
        var decided = new System.Collections.Generic.List<System.Drawing.Rectangle>();
        uint own = OwnProcess;
        try {
            EnumWindows((h, data) => {
                RECT r;
                if (!IsWindowVisible(h) || !GetWindowRect(h, out r)) return true;
                int cloaked = 0, ex = WindowLong(h, -20), style = WindowLong(h, -16);
                try { DwmGetWindowAttribute(h, 14, out cloaked, 4); } catch (Exception) { }
                if (cloaked != 0) return true;                                  // on another desktop, or a suspended Store app
                if ((ex & 0x20) != 0 || (ex & 0x80) != 0 || (ex & 0x08000000) != 0) return true;      // click-through, tool and never-active windows: overlays, not programs
                System.Drawing.Rectangle screen = System.Windows.Forms.Screen.FromHandle(h).Bounds;
                if (r.Left > screen.Left || r.Top > screen.Top || r.Right < screen.Right || r.Bottom < screen.Bottom) return true;
                if (decided.Contains(screen)) return true;
                try {
                    uint id;
                    GetWindowThreadProcessId(h, out id);
                    if (id == 0 || id == own) return true;
                    string p = ProcessName(id);
                    var caption = new System.Text.StringBuilder(512);
                    GetWindowTextW(h, caption, caption.Capacity);
                    if (p == "explorer" && caption.Length == 0) return true;      // the desktop itself and its helpers
                    decided.Add(screen);
                    bool framed = (style & 0x00C00000) == 0x00C00000 && (style & 0x01000000) != 0;      // maximised with its title bar: a window, not full screen
                    if (framed || Kind(p, caption.ToString()) != KindPlayer) return true;
                    found = h; name = p; text = caption.ToString();
                    return false;
                } catch (Exception) { return true; }
            }, IntPtr.Zero);
        } catch (Exception) { }
        window = found; process = name; title = text;
        return found != IntPtr.Zero;
    }

    /// <summary>What Windows says about the screen: 2 a full-screen program, 3 a full-screen game (exclusive), 4 presentation mode; anything else is free.</summary>
    public const int ScreenFull = 2;
    public static int ScreenState() {
        int state;
        return SHQueryUserNotificationState(out state) == 0 ? state : 0;
    }

    /// <summary>True while a full-screen app, a full-screen game or presentation mode owns the screen.</summary>

    /// <summary>
    /// A top-down 32-bit premultiplied bitmap that a layered window shows directly.
    /// It is created once per window size, so presenting a frame allocates nothing.
    /// </summary>
    public sealed unsafe class Surface : IDisposable {
        readonly IntPtr dc, bitmap, previous;
        public readonly int Width, Height;
        public readonly byte* Bits;
        public int Length { get { return Width * Height * 4; } }

        public Surface(int width, int height) {
            Width = width; Height = height;
            var info = new BITMAPINFOHEADER { biSize = 40, biWidth = width, biHeight = -height, biPlanes = 1, biBitCount = 32 };
            IntPtr bits;
            dc = CreateCompatibleDC(IntPtr.Zero);
            bitmap = CreateDIBSection(dc, ref info, 0, out bits, IntPtr.Zero, 0);
            if (bitmap == IntPtr.Zero) throw new OutOfMemoryException("CreateDIBSection");
            previous = SelectObject(dc, bitmap);
            Bits = (byte*)bits;
        }
        public void Clear() { Zero((IntPtr)Bits, (IntPtr)Length); }

        /// <summary>Shows the bitmap in the window; alpha is the opacity of the whole window (0-255).</summary>
        public bool Present(IntPtr hwnd, byte alpha) {
            var size = new Size(Width, Height); var zero = Point.Empty;
            var blend = new BLENDFUNCTION { Alpha = alpha, Format = 1 };
            return UpdateLayeredWindow(hwnd, IntPtr.Zero, IntPtr.Zero, ref size, dc, ref zero, 0, ref blend, ULW_ALPHA);
        }
        public void Dispose() { SelectObject(dc, previous); DeleteObject(bitmap); DeleteDC(dc); }
    }
}
