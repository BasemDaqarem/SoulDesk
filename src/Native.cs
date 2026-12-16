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
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr icon);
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

    /// <summary>True while a full-screen app, a full-screen game or presentation mode owns the screen.</summary>
    public static bool ScreenIsBusy() {
        int state;
        return SHQueryUserNotificationState(out state) == 0 && state >= 2 && state <= 4;
    }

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
