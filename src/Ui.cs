using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

/// <summary>Colours shared by the speech bubble and the mood panel (taken from her cardigan and skirt).</summary>
static class Look {
    public static readonly Color Paper = Color.FromArgb(255, 251, 247), Rose = Color.FromArgb(226, 142, 164),
        Ink = Color.FromArgb(74, 56, 82), Night = Color.FromArgb(38, 31, 46), Mist = Color.FromArgb(92, 80, 104);
    public static readonly Color[] Levels = { Color.FromArgb(244, 160, 184), Color.FromArgb(126, 214, 190), Color.FromArgb(240, 150, 110), Color.FromArgb(178, 156, 226), Color.FromArgb(150, 176, 210), Color.FromArgb(250, 200, 120) };
    public static float Scale() { using (var g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96f; }

    public static GraphicsPath Rounded(RectangleF r, float radius) {
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90); path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

/// <summary>
/// A small speech bubble above her head. It never takes focus or mouse input (clicks go through it),
/// fades in and out, and follows her when she moves.
/// </summary>
sealed class Bubble : Form {
    const int FadeIn = 160, FadeOut = 280;
    Native.Surface surface;
    long from = -1, until;
    int tailX;                  // where the tail points, inside the bubble bitmap
    bool visible;
    int shownOpacity = -1;              // what the window was last sent; -1: new words, not sent yet
    readonly float scale = Look.Scale();

    public Bubble() {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
        CreateHandle();
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams {
        get {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_TRANSPARENT | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST;
            return cp;
        }
    }
    public bool Active { get { return from >= 0; } }

    /// <summary>Draws the bubble into a picture of the scene (used by the diagnostic snapshots).</summary>
    public unsafe void DrawTo(Graphics g, Point sceneOrigin) {
        if (from < 0 || surface == null) return;
        using (var image = new Bitmap(surface.Width, surface.Height, surface.Width * 4, PixelFormat.Format32bppPArgb, (IntPtr)surface.Bits))
            g.DrawImage(image, Left - sceneOrigin.X, Top - sceneOrigin.Y, surface.Width, surface.Height);
    }

    public unsafe void Say(string text, long now) {
        shownOpacity = -1;
        if (string.IsNullOrEmpty(text)) return;
        float pad = 13 * scale, tail = 9 * scale, edge = 5 * scale;
        using (var font = new Font("Segoe UI", 15 * scale, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) {
            SizeF size;
            using (var probe = new Bitmap(1, 1)) using (var g = Graphics.FromImage(probe)) size = g.MeasureString(text, font, (int)(230 * scale), format);
            int w = (int)Math.Ceiling(size.Width + 2 * pad + 2 * edge), h = (int)Math.Ceiling(size.Height + 1.3f * pad + tail + 2 * edge);
            if (surface != null) surface.Dispose();
            surface = new Native.Surface(w, h);
            surface.Clear();
            var card = new RectangleF(edge, edge, w - 2 * edge, h - 2 * edge - tail);
            tailX = w / 2;
            using (var canvas = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, (IntPtr)surface.Bits))
            using (var g = Graphics.FromImage(canvas))
            using (var shape = Look.Rounded(card, 14 * scale)) {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
                shape.AddPolygon(new[] { new PointF(tailX - tail, card.Bottom - 1), new PointF(tailX + tail, card.Bottom - 1), new PointF(tailX, card.Bottom + tail) });
                shape.FillMode = FillMode.Winding;
                for (int i = 3; i >= 1; i--)        // a soft shadow under the card
                    using (var shade = new Pen(Color.FromArgb(14, 40, 20, 50), i * 2 * scale) { LineJoin = LineJoin.Round }) {
                        g.TranslateTransform(0, 1.5f * scale); g.DrawPath(shade, shape); g.ResetTransform();
                    }
                using (var fill = new SolidBrush(Look.Paper)) g.FillPath(fill, shape);
                using (var line = new Pen(Look.Rose, 1.6f * scale) { LineJoin = LineJoin.Round }) g.DrawPath(line, shape);
                using (var fill = new SolidBrush(Look.Paper)) g.FillRectangle(fill, tailX - tail + 1.5f * scale, card.Bottom - 2.2f * scale, 2 * tail - 3 * scale, 2.6f * scale);
                using (var ink = new SolidBrush(Look.Ink)) g.DrawString(text, font, ink, card, format);
            }
        }
        from = now; until = now + 1700 + 60L * text.Length;
    }

    public void Dismiss() {
        from = -1;
        if (visible) { Native.ShowWindow(Handle, Native.SW_HIDE); visible = false; }
    }

    /// <summary>Places and fades the bubble. "above" is the point just over her head, in screen pixels.</summary>
    public bool Update(long now, Point above, Rectangle area) {
        if (from < 0) return false;
        if (now >= until + FadeOut) { Dismiss(); return false; }
        int x = Math.Max(area.Left, Math.Min(area.Right - surface.Width, above.X - tailX));
        int y = Math.Max(area.Top, above.Y - surface.Height - (int)(2 * scale));
        if (Location.X != x || Location.Y != y) Location = new Point(x, y);
        long age = now - from, left = until + FadeOut - now;
        double alpha = Math.Min(1, Math.Min(age / (double)FadeIn, left / (double)FadeOut));
        int opacity = (byte)(255 * Math.Max(0, alpha));
        if (opacity != shownOpacity || !visible) { surface.Present(Handle, (byte)opacity); shownOpacity = opacity; }      // fully shown and still: nothing to send
        if (!visible) { Native.ShowWindow(Handle, Native.SW_SHOWNOACTIVATE); visible = true; }
        return age < FadeIn || now >= until;       // true while a fade is running
    }

    protected override void Dispose(bool disposing) { if (disposing && surface != null) surface.Dispose(); base.Dispose(disposing); }
}

/// <summary>How she feels and why: the feeling in a word, the levels behind it, and the last things that moved her.</summary>
sealed class MoodPanel : Form {
    readonly Mind mind;
    readonly int days;
    readonly float scale = Look.Scale();
    public bool Working, Asleep;        // set by the window before each repaint
    public int Leaning;                 // the kind of thing she does by herself now
    public string Story;                // the little story she is telling, if any

    public MoodPanel(Mind mind, int days) {
        this.mind = mind; this.days = days;
        Text = Tongue.T("مزاج أزوسا"); ShowInTaskbar = false; TopMost = true; DoubleBuffered = true;
        StartPosition = FormStartPosition.Manual; FormBorderStyle = FormBorderStyle.FixedToolWindow;
        BackColor = Look.Night;
        ClientSize = new Size((int)((Tongue.English ? 420 : 304) * scale), (int)(520 * scale));       // English says the same in longer lines
    }
    protected override bool ShowWithoutActivation { get { return true; } }

    /// <summary>The feeling as the panel words it.</summary>
    public static string Word(Mind mind, bool working, bool asleep) {
        if (asleep) return Tongue.T("نائمة");
        int feeling = mind.Feeling, mild = mind.Mild;
        string word = Tongue.T(Mind.Band.Names[feeling]) + (mild != Mind.Shade.Plain ? " · " + Tongue.T(Mind.Shade.Names[mild]) : "");
        return working ? Tongue.T("مركّزة") + " · " + word : word;
    }

    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        float s = scale, left = 14 * s, width = ClientSize.Width - 28 * s;
        var m = new Flip(new RectangleF(0, 0, ClientSize.Width, ClientSize.Height));
        using (var title = new Font("Segoe UI", 15 * s, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var small = new Font("Segoe UI", 12.5f * s, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var tiny = new Font("Segoe UI", 11.5f * s, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var rtl = new StringFormat(Tongue.Flow | StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter })
        using (var far = new StringFormat(StringFormatFlags.NoWrap) { Alignment = Tongue.English ? StringAlignment.Far : StringAlignment.Near })
        using (var white = new SolidBrush(Color.White)) using (var dim = new SolidBrush(Color.FromArgb(190, 180, 200))) {
            g.DrawString(Tongue.T(Mind.Personalities[mind.Personality]) + " · " + Mind.Together(days), small, dim, m.Of(new RectangleF(left, 10 * s, width, 18 * s)), rtl);
            g.DrawString((Working && !Asleep ? "" : Tongue.T("تشعر الآن:") + " ") + Word(mind, Working, Asleep), title, white, m.Of(new RectangleF(left, 30 * s, width, 24 * s)), rtl);
            g.DrawString(Tongue.T("لماذا:") + " " + mind.Why(), small, dim, m.Of(new RectangleF(left, 56 * s, width, 18 * s)), rtl);
            using (var rose = new SolidBrush(Look.Levels[0])) g.DrawString(Tongue.T("ما يساعدها:") + " " + mind.Help(), small, rose, m.Of(new RectangleF(left, 76 * s, width, 18 * s)), rtl);
            for (int i = 0; i < Mind.Levels; i++) {
                float y = (106 + i * 38) * s; int value = mind.Get(i), trend = mind.Trend(i);
                g.DrawString(Tongue.T(Mind.LevelNames[i]), small, white, m.Of(new RectangleF(left, y, width, 18 * s)), rtl);
                using (var tint = new SolidBrush(Look.Levels[i])) {
                    g.DrawString(value + "%" + (trend > 0 ? " ↑" : trend < 0 ? " ↓" : ""), small, tint, m.Of(new RectangleF(left, y, width, 18 * s)), far);
                    var track = new RectangleF(left, y + 21 * s, width, 6 * s);
                    using (var back = new SolidBrush(Look.Mist)) using (var path = Look.Rounded(m.Of(track), 3 * s)) g.FillPath(back, path);
                    float fill = Math.Max(6 * s, width * value / 100f);
                    if (value > 0) using (var path = Look.Rounded(m.Of(new RectangleF(track.Right - fill, track.Y, fill, track.Height)), 3 * s)) g.FillPath(tint, path);
                }
                if (i == Mind.Energy && !Asleep) g.DrawString(mind.EnergyNote(), tiny, dim, m.Of(new RectangleF(left + 56 * s, y + 1 * s, width - 106 * s, 16 * s)), rtl);
            }
            float top = (106 + Mind.Levels * 38 + 4) * s;
            g.DrawString(Tongue.T("آخر ما أثّر فيها"), small, white, m.Of(new RectangleF(left, top, width, 18 * s)), rtl);
            for (int i = 0; i < Math.Min(4, mind.CauseCount); i++)
                g.DrawString(mind.CauseText(i), tiny, dim, m.Of(new RectangleF(left, top + (22 + i * 19) * s, width, 17 * s)), rtl);
            if (mind.CauseCount == 0) g.DrawString(Tongue.T("لا شيء بعد"), tiny, dim, m.Of(new RectangleF(left, top + 22 * s, width, 17 * s)), rtl);
            double echo = mind.Echo;
            if (Math.Abs(echo) >= 1) g.DrawString(Tongue.T("أثر أمس:") + " " + Tongue.T(echo > 0 ? "يوم جميل" : "يوم صعب") + (echo > 0 ? " (+" : " (\u2212") + Math.Round(Math.Abs(echo)) + ")", tiny, dim, m.Of(new RectangleF(left, top + 102 * s, width, 17 * s)), rtl);
            g.DrawString(Tongue.T("تميل الآن إلى:") + " " + Tongue.T(Mind.Family.Names[Leaning]) + (Story != null ? " · " + Tongue.T(Story) : ""), small, white, m.Of(new RectangleF(left, top + 124 * s, width, 18 * s)), rtl);
        }
    }
}
