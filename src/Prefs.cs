using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

/// <summary>
/// One thing on a settings page: a switch, a choice among names, a choice among pictures, a button, a line of
/// explanation, the heading of a group, or a picture the program draws itself.
/// </summary>
sealed class Pref {
    public const int Switch = 0, Chips = 1, Tiles = 2, Button = 3, Note = 4, Head = 5, Canvas = 6;
    public int Kind;
    public string Title, Hint;
    public Func<bool> On; public Action<bool> Turn;
    public Func<bool> Live;                 // null: always. False: shown dimmed and not to be used (what it depends on is off)
    public string[] Names, Hints; public Bitmap[] Art; public Func<int> Chosen; public Action<int> Choose;
    public Action Press;
    public Func<string> Words;              // a note whose text follows the settings
    public float Tall; public Action<Graphics, RectangleF, float> Paint;

    public static Pref Toggle(string title, string hint, Func<bool> on, Action<bool> turn) { return new Pref { Kind = Switch, Title = Tongue.T(title), Hint = Tongue.T(hint), On = on, Turn = turn }; }
    public static Pref Among(string title, string[] names, Func<int> chosen, Action<int> choose) { return new Pref { Kind = Chips, Title = Tongue.T(title), Names = Tongue.T(names), Chosen = chosen, Choose = choose }; }
    public static Pref Pictures(string title, string[] names, string[] hints, Bitmap[] art, Func<int> chosen, Action<int> choose) { return new Pref { Kind = Tiles, Title = Tongue.T(title), Names = Tongue.T(names), Hints = Tongue.T(hints), Art = art, Chosen = chosen, Choose = choose }; }
    public static Pref Do(string title, string hint, Action press) { return new Pref { Kind = Button, Title = Tongue.T(title), Hint = Tongue.T(hint), Press = press }; }
    public static Pref Say(string text) { return new Pref { Kind = Note, Title = Tongue.T(text) }; }
    public static Pref Say(Func<string> words) { return new Pref { Kind = Note, Words = words }; }
    public static Pref Group(string title) { return new Pref { Kind = Head, Title = Tongue.T(title) }; }
    public static Pref Draw(float tall, Action<Graphics, RectangleF, float> paint) { return new Pref { Kind = Canvas, Tall = tall, Paint = paint }; }
    /// <summary>Usable only while this holds.</summary>
    public Pref When(Func<bool> live) { Live = live; return this; }
    /// <summary>For a choice among names: a line under its title.</summary>
    public Pref With(string hint) { Hint = Tongue.T(hint); return this; }
}

sealed class PrefPage {
    public const int Heart = 0, Target = 1, Face = 2, Frame = 3, Bolt = 4, Chat = 5, Gear = 6, Shield = 7, Star = 8;
    public string Name, Lead;
    public int Icon;
    public Pref[] Items;
    public bool Living;                     // it shows things that change by themselves: redrawn every second or two
    public PrefPage(string name, int icon, string lead, params Pref[] items) { Name = Tongue.T(name); Icon = icon; Lead = Tongue.T(lead); Items = items; }
}

/// <summary>
/// The settings window: her picture, how she feels and the pages on a dark rail; the page itself on paper, its
/// settings gathered in white panels. Everything is drawn here (no stock controls), a change takes effect at once,
/// and it works from the keyboard: Tab or the arrows move, Space or Enter chooses, Esc closes. A page taller than
/// the window scrolls with the wheel.
/// </summary>
sealed class SettingsWindow : Form {
    struct Hit { public RectangleF At; public int Page, Item, Option; }

    readonly PrefPage[] pages;
    readonly Bitmap face;
    readonly Func<string> caption, feeling;
    readonly Func<bool> losing;     // changes do not reach the disk just now
    readonly float s = Look.Scale();
    readonly List<Hit> hits = new List<Hit>();
    readonly Timer beat = new Timer { Interval = 1500 };
    int page, focus = -1, hover = -1;
    float scroll, overflow;         // how far the page is scrolled, and how far it can be
    bool keys;                      // the keyboard is in use: show where the focus is

    public static readonly Color Line = Color.FromArgb(240, 229, 230), Soft = Color.FromArgb(128, 110, 134), Blush = Color.FromArgb(250, 236, 239),
        Off = Color.FromArgb(218, 208, 216), Deep = Color.FromArgb(196, 104, 132), Card = Color.White, Ground = Color.FromArgb(251, 245, 243);

    public SettingsWindow(PrefPage[] pages, Bitmap face, Func<string> caption, Func<string> feeling, Func<bool> losing, Icon icon) {
        this.pages = pages; this.face = face; this.caption = caption; this.feeling = feeling; this.losing = losing;
        Text = Tongue.T("إعدادات أزوسا"); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen; DoubleBuffered = true; KeyPreview = true; BackColor = Ground;
        if (icon != null) Icon = icon; else ShowIcon = false;
        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;       // the screen it will open on
        ClientSize = new Size((int)(920 * s), (int)(680 * s));
        Size frame = Size - ClientSize;                                       // the title bar and borders count too
        ClientSize = new Size(Math.Min(ClientSize.Width, area.Width - frame.Width - 16), Math.Min(ClientSize.Height, area.Height - frame.Height - 16));
        // The rail says how she feels, and that changes by itself; the page is redrawn only when it shows such things too.
        beat.Tick += delegate {
            if (!Visible || WindowState == FormWindowState.Minimized) return;
            int railWide = (int)(228 * s);
            if (pages[page].Living) Invalidate(); else Invalidate(new Rectangle(Tongue.English ? 0 : ClientSize.Width - railWide, 0, railWide, ClientSize.Height));
        };
        beat.Start();
    }

    protected override void Dispose(bool disposing) { if (disposing) beat.Dispose(); base.Dispose(disposing); }


    public static Font Face(float size, FontStyle style, float scale) { return new Font("Segoe UI", size * scale, style, GraphicsUnit.Pixel); }
    Font Face(float size, FontStyle style) { return Face(size, style, s); }

    // ------------------------------------------------------------------ the small pictures beside the page names

    void Glyph(Graphics g, int kind, RectangleF r, Color colour) {
        float x = r.X, y = r.Y, w = r.Width, h = r.Height, cx = x + w / 2, cy = y + h / 2;
        using (var pen = new Pen(colour, 1.7f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) using (var fill = new SolidBrush(colour))
        using (var path = new GraphicsPath()) {
            switch (kind) {
                case PrefPage.Heart:
                    path.AddBezier(cx, y + h * .30f, cx - w * .10f, y - h * .02f, x - w * .12f, y + h * .22f, x + w * .08f, y + h * .52f);
                    path.AddLine(x + w * .08f, y + h * .52f, cx, y + h * .94f);
                    path.AddLine(cx, y + h * .94f, x + w * .92f, y + h * .52f);
                    path.AddBezier(x + w * .92f, y + h * .52f, x + w * 1.12f, y + h * .22f, cx + w * .10f, y - h * .02f, cx, y + h * .30f);
                    g.DrawPath(pen, path);
                    break;
                case PrefPage.Target:
                    g.DrawEllipse(pen, x + 1, y + 1, w - 2, h - 2);
                    g.FillEllipse(fill, cx - w * .17f, cy - h * .17f, w * .34f, h * .34f);
                    break;
                case PrefPage.Face:
                    g.DrawEllipse(pen, x + 1, y + 1, w - 2, h - 2);
                    g.FillEllipse(fill, cx - w * .24f, cy - h * .18f, w * .12f, h * .12f); g.FillEllipse(fill, cx + w * .12f, cy - h * .18f, w * .12f, h * .12f);
                    g.DrawArc(pen, cx - w * .24f, cy - h * .20f, w * .48f, h * .46f, 25, 130);
                    break;
                case PrefPage.Frame:
                    using (var box = Look.Rounded(new RectangleF(x + 1, y + 1, w - 2, h - 2), 3.5f * s)) g.DrawPath(pen, box);
                    g.DrawLine(pen, x + w * .32f, y + h * .68f, x + w * .68f, y + h * .32f);
                    g.DrawLines(pen, new[] { new PointF(x + w * .44f, y + h * .32f), new PointF(x + w * .68f, y + h * .32f), new PointF(x + w * .68f, y + h * .56f) });
                    break;
                case PrefPage.Bolt:
                    g.DrawPolygon(pen, new[] { new PointF(x + w * .58f, y), new PointF(x + w * .16f, y + h * .56f), new PointF(x + w * .46f, y + h * .56f),
                        new PointF(x + w * .38f, y + h), new PointF(x + w * .84f, y + h * .40f), new PointF(x + w * .54f, y + h * .40f) });
                    break;
                case PrefPage.Chat:
                    using (var box = Look.Rounded(new RectangleF(x + 1, y + 1, w - 2, h * .72f), 4 * s)) g.DrawPath(pen, box);
                    g.DrawLines(pen, new[] { new PointF(x + w * .62f, y + h * .76f), new PointF(x + w * .74f, y + h * .98f), new PointF(x + w * .80f, y + h * .76f) });
                    break;
                case PrefPage.Star: {
                    var points = new PointF[10];
                    for (int k = 0; k < 10; k++) {
                        double a = -Math.PI / 2 + k * Math.PI / 5, reach = k % 2 == 0 ? .52 : .22;
                        points[k] = new PointF(cx + (float)(Math.Cos(a) * reach * w), cy + h * .04f + (float)(Math.Sin(a) * reach * h));
                    }
                    g.DrawPolygon(pen, points);
                    break;
                }
                case PrefPage.Gear:
                    g.DrawEllipse(pen, cx - w * .24f, cy - h * .24f, w * .48f, h * .48f);
                    for (int k = 0; k < 8; k++) {
                        double a = k * Math.PI / 4;
                        g.DrawLine(pen, cx + (float)Math.Cos(a) * w * .36f, cy + (float)Math.Sin(a) * h * .36f, cx + (float)Math.Cos(a) * w * .50f, cy + (float)Math.Sin(a) * h * .50f);
                    }
                    break;
                default:
                    path.AddLine(x + w * .10f, y + h * .12f, cx, y);
                    path.AddLine(cx, y, x + w * .90f, y + h * .12f);
                    path.AddBezier(x + w * .90f, y + h * .12f, x + w * .92f, y + h * .62f, x + w * .74f, y + h * .86f, cx, y + h);
                    path.AddBezier(cx, y + h, x + w * .26f, y + h * .86f, x + w * .08f, y + h * .62f, x + w * .10f, y + h * .12f);
                    g.DrawPath(pen, path);
                    g.DrawLines(pen, new[] { new PointF(cx - w * .18f, cy), new PointF(cx - w * .04f, cy + h * .14f), new PointF(cx + w * .20f, cy - h * .14f) });
                    break;
            }
        }
    }

    // ------------------------------------------------------------------ how tall each thing is

    static bool Row(Pref item) { return item.Kind == Pref.Switch || item.Kind == Pref.Chips || item.Kind == Pref.Button; }

    float ChipsTall(Graphics g, Pref item, Font chip, float width) {
        float x = width, lines = 1;
        foreach (string name in item.Names) {
            float wide = g.MeasureString(name, chip).Width + 26 * s;
            if (x - wide < 0) { x = width; lines++; }
            x -= wide + 8 * s;
        }
        return (item.Hint != null ? 54 : 36) * s + lines * 40 * s + 6 * s;
    }

    float RowTall(Graphics g, Pref item, Font chip, float width) {
        if (item.Kind == Pref.Switch) return (item.Hint != null ? 58 : 46) * s;
        if (item.Kind == Pref.Button) return 56 * s;
        return ChipsTall(g, item, chip, width);
    }

    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        hits.Clear();
        float rail = 228 * s, w = ClientSize.Width, h = ClientSize.Height;
        var m = new Flip(new RectangleF(0, 0, w, h));          // everything below is placed as in Arabic, the rail on the right
        using (var rtl = new StringFormat(Tongue.Flow))
        using (var one = new StringFormat(Tongue.Flow | StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter })
        using (var mid = new StringFormat(Tongue.Flow | StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
        using (var ink = new SolidBrush(Look.Ink)) using (var soft = new SolidBrush(Soft)) using (var white = new SolidBrush(Color.White)) {
            // ---------------------------------------------------------------- the rail
            var railBox = new RectangleF(w - rail, 0, rail, h);
            using (var night = new LinearGradientBrush(m.Of(railBox), Color.FromArgb(48, 38, 58), Look.Night, 90f)) g.FillRectangle(night, m.Of(railBox));
            bool tight = h < 640 * s;           // a small screen: the picture gives way to the page names
            float cx = railBox.X + rail / 2, portrait = (tight ? 56 : 104) * s;
            var circle = new RectangleF(cx - portrait / 2, (tight ? 14 : 28) * s, portrait, portrait);
            var halo = circle; halo.Inflate(7 * s, 7 * s);
            using (var glow = new SolidBrush(Color.FromArgb(34, Look.Rose))) g.FillEllipse(glow, m.Of(halo));
            using (var back = new SolidBrush(Blush)) g.FillEllipse(back, m.Of(circle));
            if (face != null) {
                using (var clipTo = new GraphicsPath()) {
                    clipTo.AddEllipse(m.Of(circle));
                    GraphicsState before = g.Save();
                    g.SetClip(clipTo, CombineMode.Intersect);
                    g.DrawImage(face, m.Of(circle));
                    g.Restore(before);
                }
            }
            using (var ring = new Pen(Look.Rose, 2.4f * s)) g.DrawEllipse(ring, m.Of(circle));
            float under = circle.Bottom + 10 * s;
            if (!tight) { using (var name = Face(20, FontStyle.Bold)) g.DrawString(Tongue.Name, name, white, m.Of(new RectangleF(railBox.X, circle.Bottom + 12 * s, rail, 30 * s)), mid); under = circle.Bottom + 46 * s; }
            string mood = feeling != null ? feeling() : null;
            if (!string.IsNullOrEmpty(mood))
                using (var small = Face(12.5f, FontStyle.Bold)) {
                    float wide = Math.Min(rail - 28 * s, g.MeasureString(mood, small).Width + 26 * s);
                    var pill = new RectangleF(cx - wide / 2, under, wide, 26 * s);
                    using (var fill = new SolidBrush(Color.FromArgb(60, Look.Rose))) using (var shape = Look.Rounded(m.Of(pill), 13 * s)) g.FillPath(fill, shape);
                    using (var rose = new SolidBrush(Color.FromArgb(255, 214, 224))) g.DrawString(mood, small, rose, m.Of(new RectangleF(pill.X + 4 * s, pill.Y + 4 * s, pill.Width - 8 * s, 18 * s)), mid);
                    under += 32 * s;
                }
            if (!tight) using (var small = Face(12, FontStyle.Regular)) using (var dim = new SolidBrush(Color.FromArgb(190, 180, 200)))
                g.DrawString(caption(), small, dim, m.Of(new RectangleF(railBox.X + 8 * s, under, rail - 16 * s, 20 * s)), mid);
            float navTop = under + (tight ? 4 : 36) * s, navStep = Math.Min(46 * s, (h - navTop - 44 * s) / pages.Length);
            using (var nav = Face(14.5f, FontStyle.Regular)) using (var navOn = Face(14.5f, FontStyle.Bold)) {
                for (int i = 0; i < pages.Length; i++) {
                    var row = new RectangleF(railBox.X + 14 * s, navTop + i * navStep, rail - 28 * s, navStep - 6 * s);
                    bool on = i == page;
                    if (on || hover == hits.Count)
                        using (var fill = new SolidBrush(Color.FromArgb(on ? 58 : 24, Look.Rose))) using (var shape = Look.Rounded(m.Of(row), 10 * s)) g.FillPath(fill, shape);
                    if (on) using (var bar = new SolidBrush(Look.Rose)) using (var shape = Look.Rounded(m.Of(new RectangleF(row.Right - 4 * s, row.Y + 9 * s, 4 * s, row.Height - 18 * s)), 2 * s)) g.FillPath(bar, shape);
                    float icon = 17 * s;
                    Glyph(g, pages[i].Icon, m.Of(new RectangleF(row.Right - 20 * s - icon, row.Y + (row.Height - icon) / 2, icon, icon)), on ? Color.FromArgb(255, 200, 214) : Color.FromArgb(176, 164, 190));
                    g.DrawString(pages[i].Name, on ? navOn : nav, white, m.Of(new RectangleF(row.X + 8 * s, row.Y + (row.Height - 22 * s) / 2, row.Width - 56 * s, 24 * s)), one);
                    Add(m.Of(row), i, -1, -1);
                }
            }
            bool lost = losing();
            using (var small = Face(11.5f, FontStyle.Regular)) using (var dim = new SolidBrush(lost ? Color.FromArgb(255, 176, 150) : Color.FromArgb(150, 140, 162)))
                g.DrawString(lost ? Tongue.T("تعذّر حفظ التغييرات على القرص") : Tongue.T("كل تغيير يُحفظ ويُطبَّق فوراً"), small, dim, m.Of(new RectangleF(railBox.X + 8 * s, h - 32 * s, rail - 16 * s, 18 * s)), mid);

            // ---------------------------------------------------------------- the page
            PrefPage p = pages[page];
            float left = 34 * s, right = w - rail - 34 * s, width = right - left, pad = 18 * s, y = 28 * s - scroll;
            GraphicsState whole = g.Save();
            g.SetClip(m.Of(new RectangleF(0, 0, w - rail, h)), CombineMode.Intersect);
            using (var title = Face(26, FontStyle.Bold)) g.DrawString(p.Name, title, ink, m.Of(new RectangleF(left, y, width, 38 * s)), one);
            using (var mark = new SolidBrush(Look.Rose)) using (var shape = Look.Rounded(m.Of(new RectangleF(right - 34 * s, y + 42 * s, 34 * s, 3.5f * s)), 2 * s)) g.FillPath(mark, shape);
            y += 54 * s;
            using (var lead = Face(13.5f, FontStyle.Regular)) {
                float tall = g.MeasureString(p.Lead, lead, (int)width, rtl).Height;
                g.DrawString(p.Lead, lead, soft, m.Of(new RectangleF(left, y, width, tall + 2)), rtl);
                y += tall + 16 * s;
            }
            using (var label = Face(14.5f, FontStyle.Bold)) using (var body = Face(14.5f, FontStyle.Regular)) using (var hint = Face(12, FontStyle.Regular)) using (var chip = Face(13.5f, FontStyle.Regular))
            using (var head = Face(12.5f, FontStyle.Bold)) using (var rule = new Pen(Line, 1)) using (var faint = new SolidBrush(Color.FromArgb(176, 164, 180))) {
                for (int i = 0; i < p.Items.Length; i++) {
                    Pref item = p.Items[i];
                    bool live = item.Live == null || item.Live();
                    if (Row(item) && (i == 0 || !Row(p.Items[i - 1]))) {       // a run of settings begins: the white panel behind it
                        float tall = 0;
                        for (int k = i; k < p.Items.Length && Row(p.Items[k]); k++) tall += RowTall(g, p.Items[k], chip, width - 2 * pad);
                        var panel = new RectangleF(left, y, width, tall);
                        using (var fill = new SolidBrush(Card)) using (var edge = new Pen(Line, 1)) using (var shape = Look.Rounded(m.Of(panel), 14 * s)) { g.FillPath(fill, shape); g.DrawPath(edge, shape); }
                    }
                    bool last = i + 1 >= p.Items.Length || !Row(p.Items[i + 1]);
                    float inL = left + pad, inR = right - pad, inW = inR - inL;
                    switch (item.Kind) {
                        case Pref.Switch: {
                            float tall = RowTall(g, item, chip, inW);
                            var row = new RectangleF(left, y, width, tall);
                            bool on = item.On();
                            g.DrawString(item.Title, body, live ? ink : faint, m.Of(new RectangleF(inL + 62 * s, y + (item.Hint != null ? 8 : 12) * s, inW - 62 * s, 22 * s)), one);
                            if (item.Hint != null) g.DrawString(item.Hint, hint, live ? soft : faint, m.Of(new RectangleF(inL + 62 * s, y + 31 * s, inW - 62 * s, 18 * s)), one);
                            var pill = new RectangleF(inL, y + (tall - 24 * s) / 2, 44 * s, 24 * s);
                            using (var fill = new SolidBrush(!live ? Color.FromArgb(236, 230, 234) : on ? Look.Rose : Off)) using (var shape = Look.Rounded(m.Of(pill), 12 * s)) g.FillPath(fill, shape);
                            float knob = 18 * s;
                            g.FillEllipse(white, m.Of(new RectangleF(on ? pill.X + 3 * s : pill.Right - knob - 3 * s, pill.Y + 3 * s, knob, knob)));     // on is towards the end of the line, as on a phone in that language
                            if (!last) g.DrawLine(rule, m.Of(inL), y + tall, m.Of(inR), y + tall);
                            if (live) Add(m.Of(row), -1, i, -1);
                            y += tall;
                            break;
                        }
                        case Pref.Chips: {
                            float top = y;
                            g.DrawString(item.Title, label, ink, m.Of(new RectangleF(inL, y + 10 * s, inW, 22 * s)), one);
                            if (item.Hint != null) g.DrawString(item.Hint, hint, soft, m.Of(new RectangleF(inL, y + 32 * s, inW, 18 * s)), one);
                            y += (item.Hint != null ? 54 : 36) * s;
                            float x = inR; int chosen = item.Chosen();
                            for (int k = 0; k < item.Names.Length; k++) {
                                float wide = g.MeasureString(item.Names[k], chip).Width + 26 * s;
                                if (x - wide < inL) { x = inR; y += 40 * s; }
                                var box = new RectangleF(x - wide, y, wide, 32 * s);
                                bool on = k == chosen;
                                using (var shape = Look.Rounded(m.Of(box), 16 * s)) {
                                    if (on) using (var fill = new SolidBrush(live ? Look.Ink : Off)) g.FillPath(fill, shape);
                                    else {
                                        if (live && hover == hits.Count) using (var fill = new SolidBrush(Blush)) g.FillPath(fill, shape);
                                        using (var edge = new Pen(Off, 1.2f * s)) g.DrawPath(edge, shape);
                                    }
                                }
                                g.DrawString(item.Names[k], chip, on ? white : live ? ink : faint, m.Of(new RectangleF(box.X, box.Y + 6 * s, box.Width, 20 * s)), mid);
                                if (live) Add(m.Of(box), -1, i, k);
                                x -= wide + 8 * s;
                            }
                            y = top + RowTall(g, item, chip, inW);
                            if (!last) g.DrawLine(rule, m.Of(inL), y, m.Of(inR), y);
                            break;
                        }
                        case Pref.Tiles: {
                            int n = item.Names.Length, chosen = item.Chosen();
                            float gap = 12 * s, wide = (width - gap * (n - 1)) / n, art = 156 * s, tall = art + 74 * s;
                            for (int k = 0; k < n; k++) {
                                var box = new RectangleF(right - (k + 1) * wide - k * gap, y, wide, tall);
                                var pictureBox = new RectangleF(box.X, box.Y, box.Width, art);
                                bool on = k == chosen;
                                using (var shape = Look.Rounded(m.Of(pictureBox), 14 * s)) {
                                    using (var fill = new LinearGradientBrush(m.Of(pictureBox), on ? Color.FromArgb(254, 232, 238) : Color.White, on ? Color.FromArgb(251, 212, 222) : Blush, 90f)) g.FillPath(fill, shape);
                                    Bitmap picture = item.Art != null && k < item.Art.Length ? item.Art[k] : null;
                                    if (picture != null) {
                                        float room = art - 12 * s, zoom = Math.Min((wide - 12 * s) / picture.Width, room / picture.Height);
                                        float pw = picture.Width * zoom, ph = picture.Height * zoom;
                                        GraphicsState before = g.Save();
                                        g.SetClip(shape, CombineMode.Intersect);
                                        g.DrawImage(picture, m.Of(new RectangleF(pictureBox.X + (wide - pw) / 2, pictureBox.Bottom - ph, pw, ph)));
                                        g.Restore(before);
                                    }
                                    using (var edge = new Pen(on ? Look.Rose : hover == hits.Count ? Off : Line, (on ? 2.6f : 1.2f) * s)) g.DrawPath(edge, shape);
                                }
                                if (on) {       // a tick in the corner: the choice is not told by colour alone
                                    RectangleF dot = m.Of(new RectangleF(pictureBox.X + 9 * s, pictureBox.Y + 9 * s, 22 * s, 22 * s));
                                    using (var fill = new SolidBrush(Look.Rose)) g.FillEllipse(fill, dot);
                                    using (var tick = new Pen(Color.White, 2.2f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                                        g.DrawLines(tick, new[] { new PointF(dot.X + 6 * s, dot.Y + 11.5f * s), new PointF(dot.X + 9.8f * s, dot.Y + 15 * s), new PointF(dot.X + 16 * s, dot.Y + 7.5f * s) });
                                }
                                g.DrawString(item.Names[k], label, ink, m.Of(new RectangleF(box.X, pictureBox.Bottom + 8 * s, wide, 22 * s)), mid);
                                using (var wrap = new StringFormat(Tongue.Flow) { Alignment = StringAlignment.Center })
                                    g.DrawString(item.Hints[k], hint, soft, m.Of(new RectangleF(box.X, pictureBox.Bottom + 31 * s, wide, 36 * s)), wrap);
                                Add(m.Of(box), -1, i, k);
                            }
                            y += tall + 8 * s;
                            break;
                        }
                        case Pref.Button: {
                            float tall = 56 * s, wide = g.MeasureString(item.Title, chip).Width + 34 * s;
                            var box = new RectangleF(inL, y + 11 * s, wide, 34 * s);
                            using (var shape = Look.Rounded(m.Of(box), 9 * s)) {
                                if (hover == hits.Count) using (var fill = new SolidBrush(Blush)) g.FillPath(fill, shape);
                                using (var edge = new Pen(Deep, 1.3f * s)) g.DrawPath(edge, shape);
                            }
                            using (var deep = new SolidBrush(Deep)) g.DrawString(item.Title, chip, deep, m.Of(new RectangleF(box.X, box.Y + 7 * s, box.Width, 20 * s)), mid);
                            if (item.Hint != null) g.DrawString(item.Hint, body, ink, m.Of(new RectangleF(box.Right + 14 * s, y + 17 * s, inR - box.Right - 14 * s, 22 * s)), one);
                            if (!last) g.DrawLine(rule, m.Of(inL), y + tall, m.Of(inR), y + tall);
                            Add(m.Of(box), -1, i, -1);
                            y += tall;
                            break;
                        }
                        case Pref.Head: {
                            y += (i == 0 ? 0 : 16 * s);
                            g.DrawString(item.Title, head, soft, m.Of(new RectangleF(left + 4 * s, y, width - 8 * s, 20 * s)), one);
                            y += 26 * s;
                            break;
                        }
                        case Pref.Canvas: {
                            var box = new RectangleF(left, y, width, item.Tall * s);
                            item.Paint(g, m.Of(box), s);
                            y += box.Height + 8 * s;
                            break;
                        }
                        default: {
                            string text = item.Words != null ? item.Words() : item.Title;
                            float tall = g.MeasureString(text, hint, (int)(width - 8 * s), rtl).Height;
                            g.DrawString(text, hint, soft, m.Of(new RectangleF(left + 4 * s, y + 8 * s, width - 8 * s, tall + 2)), rtl);
                            y += tall + 14 * s;
                            break;
                        }
                    }
                }
            }
            overflow = Math.Max(0, y + scroll + 22 * s - h);
            bool ringed = keys && focus >= 0 && focus < hits.Count;
            if (ringed && hits[focus].Page < 0) {
                RectangleF at = hits[focus].At; at.Inflate(3 * s, 3 * s);
                using (var ring = new Pen(Deep, 2 * s)) using (var shape = Look.Rounded(at, 12 * s)) g.DrawPath(ring, shape);
            }
            g.Restore(whole);
            if (ringed && hits[focus].Page >= 0) {          // on the rail, which lies outside the page's clip
                RectangleF at = hits[focus].At; at.Inflate(-2 * s, -2 * s);
                using (var ring = new Pen(Color.FromArgb(255, 214, 224), 2 * s)) using (var shape = Look.Rounded(at, 9 * s)) g.DrawPath(ring, shape);
            }
            if (overflow > 0) {         // where in the page we are
                float track = h - 24 * s, bar = Math.Max(36 * s, track * h / (h + overflow));
                using (var fill = new SolidBrush(Color.FromArgb(70, Soft))) using (var shape = Look.Rounded(m.Of(new RectangleF(6 * s, 12 * s + (track - bar) * Math.Min(1, scroll / overflow), 4 * s, bar)), 2 * s)) g.FillPath(fill, shape);
            }
        }
        if (scroll > overflow) { scroll = overflow; Invalidate(); }
    }

    void Add(RectangleF at, int toPage, int item, int option) { hits.Add(new Hit { At = at, Page = toPage, Item = item, Option = option }); }

    int Find(Point where) { for (int i = 0; i < hits.Count; i++) if (hits[i].At.Contains(where)) return i; return -1; }

    void Use(int index) {
        if (index < 0 || index >= hits.Count) return;
        Hit hit = hits[index];
        // Drawn at once: what can be clicked is known from the drawing, and the next key or click must find the new page's.
        if (hit.Page >= 0) { page = hit.Page; scroll = 0; hover = -1; focus = keys ? hit.Page : -1; Refresh(); return; }
        if (hit.Item >= pages[page].Items.Length) return;
        Pref item = pages[page].Items[hit.Item];
        if (item.Kind == Pref.Switch) item.Turn(!item.On());
        else if (item.Kind == Pref.Button) item.Press();
        else item.Choose(hit.Option);
        if (!IsDisposed) Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e) {
        base.OnMouseMove(e);
        int over = Find(e.Location);
        if (over != hover) { hover = over; Cursor = over >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
    }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (hover != -1) { hover = -1; Invalidate(); } }
    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        keys = false;
        Use(Find(e.Location));
    }
    protected override void OnMouseWheel(MouseEventArgs e) {
        base.OnMouseWheel(e);
        float to = Math.Max(0, Math.Min(overflow, scroll - e.Delta * 60 * s / 120));
        if (to != scroll) { scroll = to; hover = -1; Refresh(); }
    }

    protected override bool ProcessCmdKey(ref Message message, Keys key) {
        Keys on = Tongue.English ? Keys.Right : Keys.Left, back = Tongue.English ? Keys.Left : Keys.Right;         // onwards is the way the text runs
        int step = key == Keys.Tab || key == Keys.Down || key == on ? 1 : key == (Keys.Tab | Keys.Shift) || key == Keys.Up || key == back ? -1 : 0;
        if (step != 0 && hits.Count > 0) {
            keys = true;
            focus = focus < 0 ? (step > 0 ? 0 : hits.Count - 1) : (focus + step + hits.Count) % hits.Count;
            RectangleF at = hits[focus].At;         // bring what has the focus into view
            if (hits[focus].Page < 0) {
                if (at.Bottom > ClientSize.Height - 16 * s) scroll = Math.Min(overflow, scroll + at.Bottom - ClientSize.Height + 24 * s);
                else if (at.Top < 16 * s) scroll = Math.Max(0, scroll + at.Top - 24 * s);
            }
            hover = -1; Refresh();
            return true;
        }
        if ((key == Keys.Space || key == Keys.Enter) && focus >= 0) { keys = true; Use(focus); return true; }
        if (key == Keys.PageDown || key == Keys.PageUp) { scroll = Math.Max(0, Math.Min(overflow, scroll + (key == Keys.PageDown ? 1 : -1) * ClientSize.Height * .8f)); hover = -1; Refresh(); return true; }
        if (key == Keys.Escape) { Close(); return true; }
        return base.ProcessCmdKey(ref message, key);
    }

    /// <summary>The page on show, kept when the window is opened anew in another language.</summary>
    public int Page { get { return page; } set { page = Math.Max(0, Math.Min(pages.Length - 1, value)); scroll = 0; } }

    /// <summary>
    /// The window as it is drawn, one picture per page (for checking the look without a screenshot of the desktop).
    /// A page taller than the window is drawn whole.
    /// </summary>
    public void SaveTo(string folder) {
        Size size = ClientSize;
        for (int i = 0; i < pages.Length; i++) {
            page = i; scroll = 0;
            using (var probe = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(probe)) using (var e = new PaintEventArgs(g, new Rectangle(Point.Empty, size))) OnPaint(e);
            float extra = overflow;
            if (extra > 0) ClientSize = new Size(size.Width, size.Height + (int)Math.Ceiling(extra));
            using (var shot = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppArgb)) {
                using (var g = Graphics.FromImage(shot)) using (var e = new PaintEventArgs(g, new Rectangle(Point.Empty, ClientSize))) { g.Clear(BackColor); OnPaint(e); }
                shot.Save(System.IO.Path.Combine(folder, "settings_" + i + ".png"), ImageFormat.Png);
            }
            System.IO.File.AppendAllText(System.IO.Path.Combine(folder, "pages.txt"), i + " " + pages[i].Name + " overflow=" + (int)extra + "\r\n");
            ClientSize = size;
        }
        page = 0; scroll = 0;
    }

    /// <summary>A frame of a clip as a picture of just the figure.</summary>
    public static unsafe Bitmap Picture(Clip clip, int frame, int height, Scratch scratch) {
        // "height" is in the units of the page. The picture is made twice as fine as the screen shows it: drawn smaller it stays
        // sharp, and a seated pose, which fills only part of that height, is not blown up into a blur.
        height = Math.Min(1400, (int)(height * 2 * Look.Scale()));
        Frame f = clip.Read(Math.Min(frame, clip.Count - 1), height * 2 / 3, height, scratch);
        var copy = new Bitmap(f.W, f.H, PixelFormat.Format32bppPArgb);
        fixed (byte* p = f.Pixels)
            using (var image = new Bitmap(f.W, f.H, f.W * 4, PixelFormat.Format32bppPArgb, (IntPtr)p))
            using (var g = Graphics.FromImage(copy)) g.DrawImage(image, 0, 0, f.W, f.H);
        return copy;
    }

    /// <summary>Her face, cut from the first frame of the waiting clip.</summary>
    public static unsafe Bitmap Portrait(Clip clip, int size, Scratch scratch) {
        const int w = 512, h = 768, side = 170;
        Frame f = clip.Read(0, w, h, scratch);
        var face = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
        fixed (byte* p = f.Pixels)
            using (var whole = new Bitmap(f.W, f.H, f.W * 4, PixelFormat.Format32bppPArgb, (IntPtr)p))
            using (var g = Graphics.FromImage(face)) {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(whole, new Rectangle(0, 0, size, size), new Rectangle(f.HeadX - side / 2 - f.X, f.Top - 18 - f.Y, side, side), GraphicsUnit.Pixel);
            }
        return face;
    }
}
