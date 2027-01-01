using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

/// <summary>
/// The menu under the right mouse button and at her tray icon, in the look of her other windows: on top the dark head of
/// the settings window with her face, her name and her feeling, and below it a light page with one small drawing for each line.
/// </summary>
sealed class PetMenu : ContextMenuStrip {
    /// <summary>The small drawings beside the lines.</summary>
    public const int Plain = 0, Heart = 1, Star = 2, Gear = 3, Globe = 4, Pause = 5, Leave = 6;

    static readonly Color Edge = Color.FromArgb(236, 214, 222);
    static bool round = true;           // Windows rounds the corners itself (11); where it does not, the menu gets a plain line around it
    /// <summary>Whether Windows took the round corners (for the pictures of the windows, which cannot show them).</summary>
    public static bool RoundedByWindows { get { return round; } }
    readonly float s = Look.Scale();
    readonly Func<Bitmap> face;
    readonly Func<string> feeling;
    readonly Font words, small;
    readonly Room head;                 // the room at the top for her face, her name and her feeling
    readonly Bitmap blank = new Bitmap(1, 1);       // every line has a picture of nothing: that keeps room beside its words for the small drawing

    public PetMenu(Func<Bitmap> face, Func<string> feeling) {
        this.face = face; this.feeling = feeling;
        words = SettingsWindow.Face(14.5f, FontStyle.Regular, s); small = SettingsWindow.Face(13.5f, FontStyle.Regular, s);
        RightToLeft = Tongue.Side; Font = words; BackColor = Look.Paper; ForeColor = Look.Ink;
        ImageScalingSize = new Size((int)(22 * s), (int)(22 * s));
        Renderer = new Painter(this);
        Items.Add(head = new Room(new Size((int)(244 * s), (int)(72 * s))));        // the widest line: all the others take its width
    }

    protected override void Dispose(bool disposing) { if (disposing) { words.Dispose(); small.Dispose(); blank.Dispose(); } base.Dispose(disposing); }

    /// <summary>A line that cannot be chosen and draws nothing: what is seen there is drawn behind it, from edge to edge of the menu.</summary>
    sealed class Room : ToolStripItem {
        readonly Size room;
        public Room(Size room) { this.room = room; AutoSize = false; Size = room; Margin = new Padding(0, 0, 0, 4); }
        public override bool CanSelect { get { return false; } }
        public override Size GetPreferredSize(Size constrainingSize) { return room; }
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Round(Handle); }
    static void Round(IntPtr window) { round = Native.Rounded(window, Edge); }

    /// <summary>One line of the menu, with its small drawing.</summary>
    public ToolStripMenuItem Add(string text, int drawing, EventHandler click) {
        int v = (int)(7 * s);
        var item = new ToolStripMenuItem(text) { Tag = drawing, Padding = new Padding(4, v, 4, v), Image = blank };
        if (click != null) item.Click += click;
        Items.Add(item);
        return item;
    }

    /// <summary>
    /// A line that opens one of several lists side by side. On the way from it to a far line of its list the pointer crosses
    /// its neighbours, and Windows Forms would open the neighbour's list 0.4 seconds later, wherever the pointer is by then:
    /// the list the user was reaching for was gone before they arrived. So a neighbour takes over only when the pointer
    /// comes to rest on it (or it is clicked), not while it is on its way across.
    /// </summary>
    public sealed class Opener : ToolStripMenuItem {
        const int LookMs = 110, Still = 3;          // at rest: two looks in a row no more than three pixels apart
        readonly Timer look = new Timer { Interval = LookMs };
        Point before; int calm;
        public Opener(string text) : base(text) { look.Tick += delegate { Settle(); }; }
        protected override void Dispose(bool disposing) { if (disposing) look.Dispose(); base.Dispose(disposing); }

        ToolStripMenuItem Open() {
            if (Owner == null) return null;
            foreach (ToolStripItem item in Owner.Items) {
                var other = item as ToolStripMenuItem;
                if (other != null && other != this && other.HasDropDownItems && other.DropDown.Visible) return other;
            }
            return null;
        }

        // While another list is open this line cannot be the chosen one: Windows Forms opens the list of whatever line is
        // chosen when its own clock runs out, and that clock was started by a line the pointer left long ago.
        public override bool CanSelect { get { return base.CanSelect && Open() == null; } }

        protected override void OnMouseEnter(EventArgs e) {
            if (Open() == null) { base.OnMouseEnter(e); return; }       // nothing to take away from anybody: as usual
            before = Cursor.Position; calm = 0; look.Start();
        }

        void Settle() {
            ToolStripMenuItem open = Open();
            Point at = Cursor.Position;
            if (Owner == null || !Owner.Visible || open == null) { look.Stop(); return; }
            if (!Bounds.Contains(Owner.PointToClient(at))) { look.Stop(); open.Select(); return; }       // only passed over: the line whose list is open stays the lit one
            calm = Math.Abs(at.X - before.X) <= Still && Math.Abs(at.Y - before.Y) <= Still ? calm + 1 : 0;
            before = at;
            if (calm < 2) return;
            look.Stop(); open.HideDropDown(); Select(); ShowDropDown();
        }
    }

    /// <summary>A list that opens beside a line gets the same paper and the same corners, in smaller letters: there are many lines in it.</summary>
    public void Dress(ToolStripMenuItem opener) {
        var list = (ToolStripDropDownMenu)opener.DropDown;
        list.Renderer = Renderer; list.ShowImageMargin = false; list.BackColor = Look.Paper; list.ForeColor = Look.Ink; list.Font = small;
        list.Padding = new Padding(1, (int)(6 * s), 1, (int)(6 * s));
        list.HandleCreated += delegate { Round(list.Handle); };
        int v = (int)(1.5f * s), side = (int)(12 * s);
        foreach (ToolStripItem item in list.Items) item.Padding = new Padding(side, v, side, v);
    }

    /// <summary>Her face, her name and how she feels now, as at the top of the settings window.</summary>
    void Head(Graphics g) {
        bool arabic = RightToLeft == RightToLeft.Yes;
        float wide = Width, tall = head.Bounds.Bottom, d = 44 * s, edge = 14 * s;
        var band = new RectangleF(0, 0, wide, tall);
        using (var night = new LinearGradientBrush(new RectangleF(0, -1, wide, tall + 2), Color.FromArgb(48, 38, 58), Look.Night, 90f)) g.FillRectangle(night, band);
        var circle = new RectangleF(arabic ? wide - edge - d : edge, (tall - d) / 2, d, d);
        var halo = circle; halo.Inflate(4 * s, 4 * s);
        using (var glow = new SolidBrush(Color.FromArgb(34, Look.Rose))) g.FillEllipse(glow, halo);
        using (var back = new SolidBrush(SettingsWindow.Blush)) g.FillEllipse(back, circle);
        Bitmap art = face != null ? face() : null;
        if (art != null)
            using (var clipTo = new GraphicsPath()) {
                clipTo.AddEllipse(circle);
                GraphicsState before = g.Save();
                g.SetClip(clipTo, CombineMode.Intersect);
                g.DrawImage(art, circle);
                g.Restore(before);
            }
        using (var ring = new Pen(Look.Rose, 2 * s)) g.DrawEllipse(ring, circle);

        float gap = 12 * s, room = wide - edge * 2 - d - gap, left = arabic ? edge : circle.Right + gap;
        string mood = feeling != null ? feeling() : null;
        bool both = !string.IsNullOrEmpty(mood);
        using (var one = new StringFormat(Tongue.Flow | StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter })
        using (var mid = new StringFormat(Tongue.Flow | StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
        using (var name = SettingsWindow.Face(16, FontStyle.Bold, s)) using (var white = new SolidBrush(Color.White))
        using (var tiny = SettingsWindow.Face(12, FontStyle.Bold, s)) {
            float top = (tall - (both ? 50 : 24) * s) / 2;
            g.DrawString(Tongue.Name, name, white, new RectangleF(left, top, room, 24 * s), one);
            if (!both) return;
            float pillWide = Math.Min(room, g.MeasureString(mood, tiny).Width + 20 * s);
            var pill = new RectangleF(arabic ? left + room - pillWide : left, top + 29 * s, pillWide, 21 * s);
            using (var fill = new SolidBrush(Color.FromArgb(60, Look.Rose))) using (var shape = Look.Rounded(pill, 10.5f * s)) g.FillPath(fill, shape);
            using (var rose = new SolidBrush(Color.FromArgb(255, 214, 224))) g.DrawString(mood, tiny, rose, new RectangleF(pill.X + 4 * s, pill.Y + 2.5f * s, pill.Width - 8 * s, 17 * s), mid);
        }
    }

    /// <summary>The small drawings, in the thin round line of the ones in the settings window.</summary>
    void Draw(Graphics g, int kind, RectangleF r, Color colour) {
        float x = r.X, y = r.Y, w = r.Width, h = r.Height, cx = x + w / 2, cy = y + h / 2;
        using (var pen = new Pen(colour, 1.7f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) using (var fill = new SolidBrush(colour))
        using (var path = new GraphicsPath()) {
            switch (kind) {
                case Heart:
                    path.AddBezier(cx, y + h * .30f, cx - w * .10f, y - h * .02f, x - w * .12f, y + h * .22f, x + w * .08f, y + h * .52f);
                    path.AddLine(x + w * .08f, y + h * .52f, cx, y + h * .94f);
                    path.AddLine(cx, y + h * .94f, x + w * .92f, y + h * .52f);
                    path.AddBezier(x + w * .92f, y + h * .52f, x + w * 1.12f, y + h * .22f, cx + w * .10f, y - h * .02f, cx, y + h * .30f);
                    g.DrawPath(pen, path);
                    break;
                case Star: {
                    var points = new PointF[10];
                    for (int k = 0; k < 10; k++) {
                        double a = -Math.PI / 2 + k * Math.PI / 5, reach = k % 2 == 0 ? .52 : .22;
                        points[k] = new PointF(cx + (float)(Math.Cos(a) * reach * w), cy + h * .04f + (float)(Math.Sin(a) * reach * h));
                    }
                    g.DrawPolygon(pen, points);
                    break;
                }
                case Gear:
                    g.DrawEllipse(pen, cx - w * .24f, cy - h * .24f, w * .48f, h * .48f);
                    for (int k = 0; k < 8; k++) {
                        double a = k * Math.PI / 4;
                        g.DrawLine(pen, cx + (float)Math.Cos(a) * w * .36f, cy + (float)Math.Sin(a) * h * .36f, cx + (float)Math.Cos(a) * w * .50f, cy + (float)Math.Sin(a) * h * .50f);
                    }
                    break;
                case Globe:
                    g.DrawEllipse(pen, x + 1, y + 1, w - 2, h - 2);
                    g.DrawEllipse(pen, cx - w * .20f, y + 1, w * .40f, h - 2);
                    g.DrawLine(pen, x + 1, cy, x + w - 1, cy);
                    break;
                case Pause:
                    using (var bar = Look.Rounded(new RectangleF(cx - w * .30f, y + h * .12f, w * .20f, h * .76f), w * .08f)) g.DrawPath(pen, bar);
                    using (var bar = Look.Rounded(new RectangleF(cx + w * .10f, y + h * .12f, w * .20f, h * .76f), w * .08f)) g.DrawPath(pen, bar);
                    break;
                case Leave:
                    g.DrawArc(pen, x + w * .08f, y + h * .12f, w * .84f, h * .84f, -55, 290);
                    g.DrawLine(pen, cx, y, cx, cy - h * .02f);
                    break;
            }
        }
    }

    sealed class Painter : ToolStripRenderer {
        readonly PetMenu menu;
        public Painter(PetMenu menu) { this.menu = menu; }

        static void Fine(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit; g.InterpolationMode = InterpolationMode.HighQualityBicubic; }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) {
            using (var paper = new SolidBrush(Look.Paper)) e.Graphics.FillRectangle(paper, e.AffectedBounds);
            if (e.ToolStrip != menu) return;
            Fine(e.Graphics);
            menu.Head(e.Graphics);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) {
            if (round) return;
            using (var pen = new Pen(Edge)) e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }

        // No grey strip beside the words, and no tick: the pause is a switch and the open panel a dot (see below).
        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) { }

        // Where the picture of a line would be, its small drawing is.
        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e) {
            int kind = e.Item.Tag is int ? (int)e.Item.Tag : Plain;
            if (kind == Plain) return;
            Fine(e.Graphics);
            bool lit = Lit(e.Item);
            float size = 18 * menu.s; RectangleF at = e.ImageRectangle;
            menu.Draw(e.Graphics, kind, new RectangleF(at.X + (at.Width - size) / 2 + In(e.Item, true), (e.Item.Height - size) / 2, size, size),
                kind == Leave ? (lit ? SettingsWindow.Deep : SettingsWindow.Soft) : lit ? SettingsWindow.Deep : Look.Rose);
        }

        static bool Lit(ToolStripItem item) { return item.Enabled && (item.Selected || item.Pressed); }
        // The lines of the menu itself stand a little in from its edges, so that the drawing and the arrow do not touch them.
        int In(ToolStripItem item, bool leading) { return item.Owner != menu ? 0 : (int)(8 * menu.s) * ((item.RightToLeft == RightToLeft.Yes) == leading ? -1 : 1); }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) {
            Graphics g = e.Graphics; ToolStripItem item = e.Item; float s = menu.s;
            Fine(g);
            bool lit = Lit(item), arabic = item.RightToLeft == RightToLeft.Yes;
            // What is seen of the line: a line can be laid out a little wider than the menu.
            float from = Math.Max(0, -item.Bounds.X), to = Math.Min(item.Width, e.ToolStrip.Width - item.Bounds.X);
            if (lit) using (var blush = new SolidBrush(SettingsWindow.Blush)) using (var shape = Look.Rounded(new RectangleF(from + 6 * s, s, to - from - 12 * s, item.Height - 2 * s), 9 * s)) g.FillPath(blush, shape);
            var line = item as ToolStripMenuItem;
            if (line == null || line.HasDropDownItems) return;
            if (line.CheckOnClick) {            // a switch, as in the settings window
                float wide = 30 * s, tall = 16 * s, x = arabic ? from + 16 * s : to - 16 * s - wide, y = (item.Height - tall) / 2, knob = tall - 4 * s;
                bool on = line.Checked;
                using (var fill = new SolidBrush(on ? Look.Rose : SettingsWindow.Off)) using (var shape = Look.Rounded(new RectangleF(x, y, wide, tall), tall / 2)) g.FillPath(fill, shape);
                using (var white = new SolidBrush(Color.White)) g.FillEllipse(white, (on != arabic ? x + wide - knob - 2 * s : x + 2 * s), y + 2 * s, knob, knob);
            }
            else if (line.Checked) {            // it is open: a small dot
                float dot = 7 * s, x = arabic ? from + 20 * s : to - 20 * s - dot;
                using (var rose = new SolidBrush(Look.Rose)) g.FillEllipse(rose, x, (item.Height - dot) / 2, dot, dot);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
            int kind = e.Item.Tag is int ? (int)e.Item.Tag : Plain;
            e.TextColor = kind == Leave && !Lit(e.Item) ? SettingsWindow.Soft : Look.Ink;
            Rectangle at = e.TextRectangle;
            e.TextRectangle = new Rectangle(at.X + In(e.Item, true), 0, at.Width, e.Item.Height);       // in the middle of its line, like the drawing beside it
            e.TextFormat |= TextFormatFlags.VerticalCenter;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) {
            Graphics g = e.Graphics; float s = menu.s;
            Fine(g);
            RectangleF r = e.ArrowRectangle;
            float cx = r.X + r.Width / 2 + In(e.Item, false), cy = e.Item.Height / 2f, reach = 4 * s, way = e.Direction == ArrowDirection.Left ? -1 : 1;
            using (var pen = new Pen(Lit(e.Item) ? SettingsWindow.Deep : SettingsWindow.Soft, 1.6f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, new[] { new PointF(cx - way * reach / 2, cy - reach), new PointF(cx + way * reach / 2, cy), new PointF(cx - way * reach / 2, cy + reach) });
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e) {
            float s = menu.s, y = e.Item.Height / 2;
            using (var pen = new Pen(SettingsWindow.Line)) e.Graphics.DrawLine(pen, 16 * s, y, e.Item.Width - 16 * s, y);
        }
    }
}
