using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

/// <summary>One thing the user can set: a switch, a choice among names, a choice among pictures, a button, or a line of explanation.</summary>
sealed class Pref {
    public const int Switch = 0, Chips = 1, Tiles = 2, Button = 3, Note = 4;
    public int Kind;
    public string Title, Hint;
    public Func<bool> On; public Action<bool> Turn;
    public string[] Names, Hints; public Bitmap[] Art; public Func<int> Chosen; public Action<int> Choose;
    public Action Press;

    public static Pref Toggle(string title, string hint, Func<bool> on, Action<bool> turn) { return new Pref { Kind = Switch, Title = title, Hint = hint, On = on, Turn = turn }; }
    public static Pref Among(string title, string[] names, Func<int> chosen, Action<int> choose) { return new Pref { Kind = Chips, Title = title, Names = names, Chosen = chosen, Choose = choose }; }
    public static Pref Pictures(string title, string[] names, string[] hints, Bitmap[] art, Func<int> chosen, Action<int> choose) { return new Pref { Kind = Tiles, Title = title, Names = names, Hints = hints, Art = art, Chosen = chosen, Choose = choose }; }
    public static Pref Do(string title, string hint, Action press) { return new Pref { Kind = Button, Title = title, Hint = hint, Press = press }; }
    public static Pref Say(string text) { return new Pref { Kind = Note, Title = text }; }
}

sealed class PrefPage {
    public string Name, Lead;
    public Pref[] Items;
    public PrefPage(string name, string lead, params Pref[] items) { Name = name; Lead = lead; Items = items; }
}

/// <summary>
/// The settings window: her picture and the pages on a dark rail, the page itself on paper. Everything is drawn
/// here (no stock controls), a change takes effect at once, and it works from the keyboard: Tab or the arrows move,
/// Space or Enter chooses, Esc closes.
/// </summary>
sealed class SettingsWindow : Form {
    struct Hit { public RectangleF At; public int Page, Item, Option; }

    readonly PrefPage[] pages;
    readonly Bitmap face;
    readonly Func<string> caption;
    readonly float s = Look.Scale();
    readonly List<Hit> hits = new List<Hit>();
    int page, focus = -1, hover = -1;
    bool keys;                      // the keyboard is in use: show where the focus is

    static readonly Color Line = Color.FromArgb(240, 229, 230), Soft = Color.FromArgb(128, 110, 134), Blush = Color.FromArgb(250, 236, 239),
        Off = Color.FromArgb(218, 208, 216), Deep = Color.FromArgb(196, 104, 132);

    public SettingsWindow(PrefPage[] pages, Bitmap face, Func<string> caption, Icon icon) {
        this.pages = pages; this.face = face; this.caption = caption;
        Text = "إعدادات أزوسا"; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen; DoubleBuffered = true; KeyPreview = true; BackColor = Look.Paper;
        if (icon != null) Icon = icon; else ShowIcon = false;
        ClientSize = new Size((int)(840 * s), (int)(600 * s));
    }

    public int Page { get { return page; } set { page = Math.Max(0, Math.Min(pages.Length - 1, value)); focus = -1; Invalidate(); } }
    public int Pages { get { return pages.Length; } }

    Font Face(float size, FontStyle style) { return new Font("Segoe UI", size * s, style, GraphicsUnit.Pixel); }

    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        hits.Clear();
        float rail = 212 * s, w = ClientSize.Width, h = ClientSize.Height;
        using (var rtl = new StringFormat(StringFormatFlags.DirectionRightToLeft))
        using (var one = new StringFormat(StringFormatFlags.DirectionRightToLeft | StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter })
        using (var mid = new StringFormat(StringFormatFlags.DirectionRightToLeft) { Alignment = StringAlignment.Center })
        using (var ink = new SolidBrush(Look.Ink)) using (var soft = new SolidBrush(Soft)) using (var white = new SolidBrush(Color.White)) {
            // ---------------------------------------------------------------- the rail
            var railBox = new RectangleF(w - rail, 0, rail, h);
            using (var night = new SolidBrush(Look.Night)) g.FillRectangle(night, railBox);
            float cx = railBox.X + rail / 2, portrait = 92 * s;
            var circle = new RectangleF(cx - portrait / 2, 30 * s, portrait, portrait);
            using (var back = new SolidBrush(Blush)) g.FillEllipse(back, circle);
            if (face != null) {
                using (var clipTo = new GraphicsPath()) {
                    clipTo.AddEllipse(circle);
                    GraphicsState before = g.Save();
                    g.SetClip(clipTo, CombineMode.Intersect);
                    g.DrawImage(face, circle);
                    g.Restore(before);
                }
            }
            using (var ring = new Pen(Look.Rose, 2.4f * s)) g.DrawEllipse(ring, circle);
            using (var name = Face(19, FontStyle.Bold)) g.DrawString("أزوسا", name, white, new RectangleF(railBox.X, circle.Bottom + 10 * s, rail, 28 * s), mid);
            using (var small = Face(12.5f, FontStyle.Regular)) using (var dim = new SolidBrush(Color.FromArgb(190, 180, 200)))
                g.DrawString(caption(), small, dim, new RectangleF(railBox.X + 8 * s, circle.Bottom + 40 * s, rail - 16 * s, 20 * s), mid);
            using (var nav = Face(15, FontStyle.Regular)) using (var navOn = Face(15, FontStyle.Bold)) {
                for (int i = 0; i < pages.Length; i++) {
                    var row = new RectangleF(railBox.X + 14 * s, (200 + i * 50) * s, rail - 28 * s, 42 * s);
                    bool on = i == page;
                    if (on || hover == hits.Count)
                        using (var fill = new SolidBrush(Color.FromArgb(on ? 54 : 22, Look.Rose))) using (var shape = Look.Rounded(row, 10 * s)) g.FillPath(fill, shape);
                    if (on) using (var bar = new SolidBrush(Look.Rose)) using (var shape = Look.Rounded(new RectangleF(row.Right - 4 * s, row.Y + 9 * s, 4 * s, row.Height - 18 * s), 2 * s)) g.FillPath(bar, shape);
                    g.DrawString(pages[i].Name, on ? navOn : nav, white, new RectangleF(row.X + 8 * s, row.Y + 10 * s, row.Width - 24 * s, 24 * s), one);
                    Add(row, i, -1, -1);
                }
            }
            using (var small = Face(11.5f, FontStyle.Regular)) using (var dim = new SolidBrush(Color.FromArgb(150, 140, 162)))
                g.DrawString("كل تغيير يُحفظ ويُطبَّق فوراً", small, dim, new RectangleF(railBox.X + 8 * s, h - 34 * s, rail - 16 * s, 18 * s), mid);

            // ---------------------------------------------------------------- the page
            PrefPage p = pages[page];
            float left = 36 * s, right = w - rail - 36 * s, width = right - left, y = 30 * s;
            using (var title = Face(25, FontStyle.Bold)) g.DrawString(p.Name, title, ink, new RectangleF(left, y, width, 36 * s), one);
            y += 42 * s;
            using (var lead = Face(13.5f, FontStyle.Regular)) {
                float tall = g.MeasureString(p.Lead, lead, (int)width, rtl).Height;
                g.DrawString(p.Lead, lead, soft, new RectangleF(left, y, width, tall + 2), rtl);
                y += tall + 18 * s;
            }
            using (var label = Face(14.5f, FontStyle.Bold)) using (var body = Face(14.5f, FontStyle.Regular)) using (var hint = Face(12, FontStyle.Regular)) using (var chip = Face(13.5f, FontStyle.Regular))
            using (var rule = new Pen(Line, 1)) {
                for (int i = 0; i < p.Items.Length; i++) {
                    Pref item = p.Items[i];
                    switch (item.Kind) {
                        case Pref.Switch: {
                            float tall = (item.Hint != null ? 56 : 44) * s;
                            var row = new RectangleF(left, y, width, tall);
                            bool on = item.On();
                            g.DrawString(item.Title, body, ink, new RectangleF(left + 64 * s, y + 6 * s, width - 64 * s, 22 * s), one);
                            if (item.Hint != null) g.DrawString(item.Hint, hint, soft, new RectangleF(left + 64 * s, y + 29 * s, width - 64 * s, 18 * s), one);
                            var pill = new RectangleF(left, y + (tall - 24 * s) / 2 - 2 * s, 44 * s, 24 * s);
                            using (var fill = new SolidBrush(on ? Look.Rose : Off)) using (var shape = Look.Rounded(pill, 12 * s)) g.FillPath(fill, shape);
                            float knob = 18 * s;
                            g.FillEllipse(white, on ? pill.X + 3 * s : pill.Right - knob - 3 * s, pill.Y + 3 * s, knob, knob);     // on is towards the reading side's end, as on a phone set to Arabic
                            g.DrawLine(rule, left, y + tall, right, y + tall);
                            Add(row, -1, i, -1);
                            y += tall + 1;
                            break;
                        }
                        case Pref.Chips: {
                            g.DrawString(item.Title, label, ink, new RectangleF(left, y + 4 * s, width, 22 * s), one);
                            y += 32 * s;
                            float x = right; int chosen = item.Chosen();
                            for (int k = 0; k < item.Names.Length; k++) {
                                float wide = g.MeasureString(item.Names[k], chip).Width + 26 * s;
                                if (x - wide < left) { x = right; y += 40 * s; }
                                var box = new RectangleF(x - wide, y, wide, 32 * s);
                                bool on = k == chosen;
                                using (var shape = Look.Rounded(box, 16 * s)) {
                                    if (on) using (var fill = new SolidBrush(Look.Ink)) g.FillPath(fill, shape);
                                    else {
                                        if (hover == hits.Count) using (var fill = new SolidBrush(Blush)) g.FillPath(fill, shape);
                                        using (var edge = new Pen(Off, 1.2f * s)) g.DrawPath(edge, shape);
                                    }
                                }
                                g.DrawString(item.Names[k], chip, on ? white : ink, new RectangleF(box.X, box.Y + 6 * s, box.Width, 20 * s), mid);
                                Add(box, -1, i, k);
                                x -= wide + 8 * s;
                            }
                            y += 32 * s + 16 * s;
                            g.DrawLine(rule, left, y - 6 * s, right, y - 6 * s);
                            y += 4 * s;
                            break;
                        }
                        case Pref.Tiles: {
                            int n = item.Names.Length, chosen = item.Chosen();
                            float gap = 12 * s, wide = (width - gap * (n - 1)) / n, art = 150 * s, tall = art + 74 * s;
                            for (int k = 0; k < n; k++) {
                                var box = new RectangleF(right - (k + 1) * wide - k * gap, y, wide, tall);
                                var pictureBox = new RectangleF(box.X, box.Y, box.Width, art);
                                bool on = k == chosen;
                                using (var shape = Look.Rounded(pictureBox, 14 * s)) {
                                    using (var fill = new SolidBrush(on ? Color.FromArgb(253, 224, 231) : Blush)) g.FillPath(fill, shape);
                                    Bitmap picture = item.Art != null && k < item.Art.Length ? item.Art[k] : null;
                                    if (picture != null) {
                                        float room = art - 12 * s, zoom = Math.Min((wide - 12 * s) / picture.Width, room / picture.Height);
                                        float pw = picture.Width * zoom, ph = picture.Height * zoom;
                                        GraphicsState before = g.Save();
                                        g.SetClip(shape, CombineMode.Intersect);
                                        g.DrawImage(picture, pictureBox.X + (wide - pw) / 2, pictureBox.Bottom - ph, pw, ph);
                                        g.Restore(before);
                                    }
                                    using (var edge = new Pen(on ? Look.Rose : hover == hits.Count ? Off : Color.Transparent, (on ? 2.6f : 1.4f) * s)) g.DrawPath(edge, shape);
                                }
                                if (on) {       // a tick in the corner: the choice is not told by colour alone
                                    var dot = new RectangleF(pictureBox.X + 9 * s, pictureBox.Y + 9 * s, 22 * s, 22 * s);
                                    using (var fill = new SolidBrush(Look.Rose)) g.FillEllipse(fill, dot);
                                    using (var tick = new Pen(Color.White, 2.2f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                                        g.DrawLines(tick, new[] { new PointF(dot.X + 6 * s, dot.Y + 11.5f * s), new PointF(dot.X + 9.8f * s, dot.Y + 15 * s), new PointF(dot.X + 16 * s, dot.Y + 7.5f * s) });
                                }
                                g.DrawString(item.Names[k], label, ink, new RectangleF(box.X, pictureBox.Bottom + 8 * s, wide, 22 * s), mid);
                                g.DrawString(item.Hints[k], hint, soft, new RectangleF(box.X, pictureBox.Bottom + 31 * s, wide, 36 * s), mid);
                                Add(box, -1, i, k);
                            }
                            y += tall + 10 * s;
                            break;
                        }
                        case Pref.Button: {
                            float tall = 56 * s, wide = g.MeasureString(item.Title, chip).Width + 34 * s;
                            var box = new RectangleF(left, y + 10 * s, wide, 34 * s);
                            using (var shape = Look.Rounded(box, 9 * s)) {
                                if (hover == hits.Count) using (var fill = new SolidBrush(Blush)) g.FillPath(fill, shape);
                                using (var edge = new Pen(Deep, 1.3f * s)) g.DrawPath(edge, shape);
                            }
                            using (var deep = new SolidBrush(Deep)) g.DrawString(item.Title, chip, deep, new RectangleF(box.X, box.Y + 7 * s, box.Width, 20 * s), mid);
                            if (item.Hint != null) g.DrawString(item.Hint, body, ink, new RectangleF(box.Right + 14 * s, y + 16 * s, right - box.Right - 14 * s, 22 * s), one);
                            g.DrawLine(rule, left, y + tall, right, y + tall);
                            Add(box, -1, i, -1);
                            y += tall + 1;
                            break;
                        }
                        default: {
                            float tall = g.MeasureString(item.Title, hint, (int)width, rtl).Height;
                            g.DrawString(item.Title, hint, soft, new RectangleF(left, y + 6 * s, width, tall + 2), rtl);
                            y += tall + 14 * s;
                            break;
                        }
                    }
                }
            }
            if (keys && focus >= 0 && focus < hits.Count) {
                RectangleF at = hits[focus].At; at.Inflate(3 * s, 3 * s);
                using (var ring = new Pen(Deep, 2 * s)) using (var shape = Look.Rounded(at, 12 * s)) g.DrawPath(ring, shape);
            }
        }
    }

    void Add(RectangleF at, int toPage, int item, int option) { hits.Add(new Hit { At = at, Page = toPage, Item = item, Option = option }); }

    int Find(Point where) { for (int i = 0; i < hits.Count; i++) if (hits[i].At.Contains(where)) return i; return -1; }

    void Use(int index) {
        if (index < 0 || index >= hits.Count) return;
        Hit hit = hits[index];
        if (hit.Page >= 0) { page = hit.Page; if (!keys) focus = -1; Invalidate(); return; }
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

    protected override bool ProcessCmdKey(ref Message message, Keys key) {
        int step = key == Keys.Tab || key == Keys.Down || key == Keys.Left ? 1 : key == (Keys.Tab | Keys.Shift) || key == Keys.Up || key == Keys.Right ? -1 : 0;
        if (step != 0 && hits.Count > 0) {
            keys = true;
            focus = focus < 0 ? (step > 0 ? 0 : hits.Count - 1) : (focus + step + hits.Count) % hits.Count;
            Invalidate();
            return true;
        }
        if ((key == Keys.Space || key == Keys.Enter) && focus >= 0) { keys = true; Use(focus); return true; }
        if (key == Keys.Escape) { Close(); return true; }
        return base.ProcessCmdKey(ref message, key);
    }

    /// <summary>The window as it is drawn, one picture per page (for checking the look without a screenshot of the desktop).</summary>
    public void SaveTo(string folder) {
        for (int i = 0; i < pages.Length; i++) {
            page = i;
            using (var shot = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppArgb)) {
                using (var g = Graphics.FromImage(shot)) using (var e = new PaintEventArgs(g, new Rectangle(Point.Empty, ClientSize))) { g.Clear(BackColor); OnPaint(e); }
                shot.Save(System.IO.Path.Combine(folder, "settings_" + i + ".png"), ImageFormat.Png);
            }
        }
        page = 0;
    }

    /// <summary>A frame of a clip as a picture of just the figure.</summary>
    public static unsafe Bitmap Picture(Clip clip, int frame, int height, Scratch scratch) {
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
