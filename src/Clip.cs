using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;

/// <summary>
/// One frame ready to show: premultiplied BGRA, already scaled and placed for a window of
/// CanvasW x CanvasH, cropped to the box that is not fully transparent.
/// </summary>
sealed class Frame {
    public byte[] Pixels;
    public int X, Y, W, H;            // the kept box inside the canvas
    public int CanvasW, CanvasH;
    public int Top;                   // first canvas row that crosses the figure (its crown, normally)
    public int HeadX;                 // horizontal centre of the figure just under Top
    public long Stamp;                // last use, for the cache
    public int Bytes { get { return W * H * 4; } }       // what the picture needs; Pixels may be a little longer (a reused buffer)
}

/// <summary>
/// A frame as it is kept in memory: the same pixels, written more tightly, nothing lost. Row by row, the picture is a
/// chain of runs: so many empty pixels (not stored at all), so many pixels stored whole (4 bytes: soft edges), so many
/// solid pixels (3 bytes: their alpha is always 255). A figure fills about half of its box and is solid almost
/// everywhere, so this takes less than half the room, and drawing it back costs no more than copying the box did.
/// </summary>
sealed class Packed {
    public byte[] Data;               // may be longer than Length (a reused buffer)
    public int Length;
    public int X, Y, W, H, CanvasW, CanvasH, Top, HeadX;
    public long Stamp;                // last use, for the cache

    public static unsafe Packed From(Frame f, FramePool pool) {
        var packed = new Packed { X = f.X, Y = f.Y, W = f.W, H = f.H, CanvasW = f.CanvasW, CanvasH = f.CanvasH, Top = f.Top, HeadX = f.HeadX };
        int w = f.W, h = f.H;
        fixed (byte* source = f.Pixels) {
            // First how much room it takes, then the writing: the same walk twice.
            long size = 0;
            for (int y = 0; y < h; y++) {
                uint* row = (uint*)(source + (long)y * w * 4);
                for (int x = 0; x < w;) {
                    int whole = 0, solid = 0;
                    while (x < w && row[x] == 0) x++;
                    while (x < w && row[x] != 0 && row[x] >> 24 != 255) { x++; whole++; }
                    while (x < w && row[x] >> 24 == 255) { x++; solid++; }
                    size += 6 + whole * 4 + solid * 3;
                }
            }
            packed.Length = (int)size;
            packed.Data = pool != null ? pool.Rent(packed.Length) : new byte[packed.Length];
            fixed (byte* data = packed.Data) {
                byte* o = data;
                for (int y = 0; y < h; y++) {
                    uint* row = (uint*)(source + (long)y * w * 4);
                    for (int x = 0; x < w;) {
                        int start = x;
                        while (x < w && row[x] == 0) x++;
                        int wholeFrom = x;
                        while (x < w && row[x] != 0 && row[x] >> 24 != 255) x++;
                        int solidFrom = x;
                        while (x < w && row[x] >> 24 == 255) x++;
                        *(ushort*)o = (ushort)(wholeFrom - start); *(ushort*)(o + 2) = (ushort)(solidFrom - wholeFrom); *(ushort*)(o + 4) = (ushort)(x - solidFrom);
                        o += 6;
                        for (int i = wholeFrom; i < solidFrom; i++, o += 4) *(uint*)o = row[i];
                        for (int i = solidFrom; i < x; i++, o += 3) { uint v = row[i]; o[0] = (byte)v; o[1] = (byte)(v >> 8); o[2] = (byte)(v >> 16); }
                    }
                }
            }
        }
        return packed;
    }

    /// <summary>Draws the frame at its place on a canvas of CanvasW x CanvasH that is already empty.</summary>
    public unsafe void Draw(byte[] canvas) {
        if (canvas.Length != CanvasW * CanvasH * 4) throw new ArgumentException("canvas");
        fixed (byte* data = Data, target = canvas) {
            byte* p = data;
            for (int y = 0; y < H; y++) {
                uint* row = (uint*)(target + ((long)(Y + y) * CanvasW + X) * 4);
                for (int x = 0; x < W;) {
                    int whole = *(ushort*)(p + 2), solid = *(ushort*)(p + 4);
                    x += *(ushort*)p; p += 6;
                    for (int end = x + whole; x < end; x++, p += 4) row[x] = *(uint*)p;
                    for (int end = x + solid; x < end; x++, p += 3) row[x] = 0xFF000000u | (uint)(p[2] << 16 | p[1] << 8 | p[0]);
                }
            }
        }
    }
}

/// <summary>
/// The pixel buffers of frames that left the cache, kept for the next frames. Every frame is a large array, and large
/// arrays that are simply dropped are collected rarely: without this, hundreds of megabytes of dead frames pile up
/// between collections. Sizes go in steps so that a buffer fits the next frame of about the same size.
/// </summary>
sealed class FramePool {
    const int Step = 32 << 10;
    const long Keep = 24L << 20;            // spare buffers kept at most
    readonly System.Collections.Generic.List<byte[]> spare = new System.Collections.Generic.List<byte[]>();
    long kept;

    public byte[] Rent(int bytes) {
        int size = (bytes + Step - 1) / Step * Step;
        lock (spare) {
            int best = -1;
            for (int i = 0; i < spare.Count; i++)
                if (spare[i].Length >= bytes && spare[i].Length <= size + 2 * Step && (best < 0 || spare[i].Length < spare[best].Length)) best = i;
            if (best >= 0) { byte[] found = spare[best]; spare.RemoveAt(best); kept -= found.Length; return found; }
        }
        return new byte[size];
    }

    public void Return(byte[] buffer) {
        if (buffer == null || buffer.Length == 0) return;
        lock (spare) {
            if (kept + buffer.Length > Keep) return;
            spare.Add(buffer); kept += buffer.Length;
        }
    }

    public void Clear() { lock (spare) { spare.Clear(); kept = 0; } }
}

/// <summary>Working memory of one decoding thread, reused for every frame.</summary>
sealed class Scratch : IDisposable {
    public byte[] Colour = new byte[0];   // the decoded JPEG, 3 bytes per pixel
    public byte[] Grey = new byte[0];     // the decoded alpha PNG, 1 byte per pixel
    public byte[] Full = new byte[0];     // the source frame, premultiplied, at its own size
    public byte[] HalfA = new byte[0], HalfB = new byte[0];   // the same, shrunk by two and by four
    public byte[] Canvas = new byte[0];   // the window-sized frame being drawn
    public byte[] FileA = new byte[0], FileB = new byte[0];   // the two packed pictures as read from the clip (they only grow)
    public FramePool Pool;                // where finished frames get their memory from; none: a new array each time
    public byte[] Rows = new byte[0];     // the frame after the horizontal pass of the resampler
    public int[] Sum = new int[0];        // one output row being accumulated
    GCHandle pin; Bitmap wrapper; int fullW, fullH;

    public void Size(int w, int h) {
        if (w == fullW && h == fullH) return;
        Release();
        fullW = w; fullH = h;
        Colour = new byte[w * h * 3]; Grey = new byte[w * h]; Full = new byte[w * h * 4];
    }

    /// <summary>A GDI+ bitmap that draws from <see cref="Full"/> without copying it.</summary>
    public Bitmap Source() {
        if (wrapper == null) {
            pin = GCHandle.Alloc(Full, GCHandleType.Pinned);
            wrapper = new Bitmap(fullW, fullH, fullW * 4, PixelFormat.Format32bppPArgb, pin.AddrOfPinnedObject());
        }
        return wrapper;
    }
    void Release() {
        if (wrapper != null) { wrapper.Dispose(); wrapper = null; }
        if (pin.IsAllocated) pin.Free();
    }
    public void Dispose() { Release(); }
}

/// <summary>
/// Reads one ".az" clip: int32 frame count, then per frame int32 colour size, int32 alpha size,
/// a JPEG with the colours and a grey PNG with the alpha.
/// </summary>
sealed class Clip : IDisposable {
    public const int SourceW = 768, SourceH = 1152, Fps = 24;
    const int Margin = 2;             // transparent border kept around the canvas

    /// <summary>Where a source frame goes on the canvas (from layout.txt, in source pixels).</summary>
    struct Pose { public float X, Y, Scale; public int Ledge; }
    static Dictionary<int, Pose[]> layout;

    readonly FileStream file;
    readonly long[] offset; readonly int[] colourSize, alphaSize;
    readonly Pose[] poses;
    public readonly int Id;
    public int Count { get { return offset.Length; } }

    public Clip(string path, string layoutFile) {
        Id = int.Parse(Path.GetFileNameWithoutExtension(path), CultureInfo.InvariantCulture);
        file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.RandomAccess);
        var reader = new BinaryReader(file);
        int n = reader.ReadInt32();
        if (n < 1 || n > 100000) throw new InvalidDataException(path);
        offset = new long[n]; colourSize = new int[n]; alphaSize = new int[n];
        for (int i = 0; i < n; i++) {
            int a = reader.ReadInt32(), b = reader.ReadInt32();
            if (a < 1 || b < 1) throw new InvalidDataException(path);
            offset[i] = file.Position; colourSize[i] = a; alphaSize[i] = b;
            file.Seek((long)a + b, SeekOrigin.Current);
        }
        if (file.Position != file.Length) throw new InvalidDataException(path);
        lock (typeof(Clip)) if (layout == null) layout = LoadLayout(layoutFile);
        if (!layout.TryGetValue(Id, out poses) || poses.Length < n) throw new InvalidDataException("layout.txt: clip " + Id);
    }

    static Dictionary<int, Pose[]> LoadLayout(string path) {
        var lists = new Dictionary<int, List<Pose>>();
        var inv = CultureInfo.InvariantCulture;
        foreach (string line in File.ReadLines(path)) {
            string[] v = line.Split(' ');
            if (v.Length < 6) continue;
            int clip = int.Parse(v[0], inv), frame = int.Parse(v[1], inv);
            List<Pose> list;
            if (!lists.TryGetValue(clip, out list)) lists[clip] = list = new List<Pose>();
            if (frame != list.Count) throw new InvalidDataException("layout.txt: clip " + clip + " frame " + frame);
            list.Add(new Pose { X = float.Parse(v[2], inv), Y = float.Parse(v[3], inv), Scale = float.Parse(v[4], inv), Ledge = int.Parse(v[5], inv) });
        }
        var map = new Dictionary<int, Pose[]>();
        foreach (var pair in lists) map[pair.Key] = pair.Value.ToArray();
        return map;
    }

    /// <summary>Decodes one frame for a canvas of w x h. Safe to call from several threads, one Scratch each.</summary>
    public unsafe Frame Read(int index, int w, int h, Scratch scratch) {
        int colourBytes = colourSize[index], alphaBytes = alphaSize[index];
        if (scratch.FileA.Length < colourBytes) scratch.FileA = new byte[colourBytes + colourBytes / 4];
        if (scratch.FileB.Length < alphaBytes) scratch.FileB = new byte[alphaBytes + alphaBytes / 4];
        byte[] colour = scratch.FileA, alpha = scratch.FileB;
        lock (file) {
            file.Position = offset[index];
            Fill(colour, colourBytes); Fill(alpha, alphaBytes);
        }
        // The Windows imaging codecs decode these two pictures several times faster than GDI+ does.
        BitmapSource rgb = Decode(new JpegBitmapDecoder(new MemoryStream(colour, 0, colourBytes, false), BitmapCreateOptions.PreservePixelFormat | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None), System.Windows.Media.PixelFormats.Bgr24);
        BitmapSource mask = Decode(new PngBitmapDecoder(new MemoryStream(alpha, 0, alphaBytes, false), BitmapCreateOptions.PreservePixelFormat | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None), System.Windows.Media.PixelFormats.Gray8);
        int sw = rgb.PixelWidth, sh = rgb.PixelHeight;
        if (mask.PixelWidth != sw || mask.PixelHeight != sh) throw new InvalidDataException("clip " + Id + " frame " + index);
        scratch.Size(sw, sh);
        rgb.CopyPixels(scratch.Colour, sw * 3, 0);
        mask.CopyPixels(scratch.Grey, sw, 0);
        Rectangle box = Premultiply(scratch, sw, sh);

        if (scratch.Canvas.Length != w * h * 4) scratch.Canvas = new byte[w * h * 4]; else Array.Clear(scratch.Canvas, 0, scratch.Canvas.Length);
        Pose pose = poses[index];
        float sx = (w - 2 * Margin) / (float)sw, sy = (h - 2 * Margin) / (float)sh;
        float x = Margin + pose.X * sx, y = Margin + pose.Y * sy, kx = pose.Scale * sx, ky = pose.Scale * sy;
        if (box.IsEmpty) { }
        else if (pose.Ledge == 0) Resampler.Shrink(scratch, sw, sh, box, x, y, kx, ky, w, h);
        else fixed (byte* canvas = scratch.Canvas)
            using (var target = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, (IntPtr)canvas))
            using (var g = Graphics.FromImage(target)) {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                Place(g, scratch.Source(), pose, w, h);
            }
        return Crop(scratch.Canvas, w, h, scratch.Pool);
    }

    void Fill(byte[] buffer, int length) {
        for (int done = 0; done < length;) {
            int n = file.Read(buffer, done, length - done);
            if (n <= 0) throw new EndOfStreamException();
            done += n;
        }
    }

    static BitmapSource Decode(BitmapDecoder decoder, System.Windows.Media.PixelFormat format) {
        BitmapSource frame = decoder.Frames[0];
        return frame.Format == format ? frame : new FormatConvertedBitmap(frame, format, null, 0);
    }

    /// <summary>
    /// Multiplies the colours by the alpha BEFORE any scaling, so the backdrop colour that is still in
    /// the JPEG under transparent pixels can never bleed into an edge. Returns the box that has alpha.
    /// </summary>
    static unsafe Rectangle Premultiply(Scratch scratch, int w, int h) {
        int x0 = w, x1 = -1, y0 = h, y1 = -1;
        fixed (byte* colour = scratch.Colour, grey = scratch.Grey, full = scratch.Full)
            for (int y = 0; y < h; y++) {
                byte* cp = colour + (long)y * w * 3, mp = grey + (long)y * w;
                uint* op = (uint*)(full + (long)y * w * 4);
                int first = -1, last = -1;
                for (int x = 0; x < w; x++, cp += 3) {
                    uint a = mp[x];
                    if (a == 0) { op[x] = 0; continue; }
                    if (first < 0) first = x;
                    last = x;
                    if (a == 255) op[x] = 0xFF000000u | (uint)(cp[2] << 16 | cp[1] << 8 | cp[0]);
                    else op[x] = a << 24 | ((cp[2] * a + 127) / 255) << 16 | ((cp[1] * a + 127) / 255) << 8 | (cp[0] * a + 127) / 255;
                }
                if (first >= 0) {
                    if (first < x0) x0 = first;
                    if (last > x1) x1 = last;
                    if (y < y0) y0 = y;
                    y1 = y;
                }
            }
        return x1 < 0 ? Rectangle.Empty : Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1);
    }

    /// <summary>
    /// The clip where the camera pushes in: the figure is scaled per frame while the table edge
    /// (source row Ledge and below) is held at a fixed place on the canvas.
    /// </summary>
    static void Place(Graphics g, Bitmap source, Pose pose, int w, int h) {
        float sx = (w - 2 * Margin) / (float)SourceW, sy = (h - 2 * Margin) / (float)SourceH;
        float x = Margin + pose.X * sx, y = Margin + pose.Y * sy;
        float kx = pose.Scale * sx, ky = pose.Scale * sy;
        float line = Margin + 1050 * sy;
        g.DrawImage(source, new RectangleF(x, y, SourceW * kx, line - y + sy),
            new RectangleF(0, 0, SourceW, pose.Ledge + 1 / pose.Scale), GraphicsUnit.Pixel);
        g.DrawImage(source, new RectangleF(Margin + 119 * sx, line, 530 * sx, 95 * sy),
            new RectangleF(0, pose.Ledge, SourceW, 170), GraphicsUnit.Pixel);
    }

    /// <summary>Keeps only the box that has alpha and notes where the top of the figure is.</summary>
    static unsafe Frame Crop(byte[] canvas, int w, int h, FramePool pool) {
        var frame = new Frame { CanvasW = w, CanvasH = h, Top = -1, HeadX = w / 2, Pixels = new byte[0] };
        int x0 = w, x1 = -1, y0 = h, y1 = -1, wide = Math.Max(4, w / 20), headRows = Math.Max(4, h / 10);
        long sumX = 0, solid = 0;
        fixed (byte* p = canvas)
            for (int y = 0; y < h; y++) {
                uint* row = (uint*)(p + (long)y * w * 4);
                int first = -1, last = -1, count = 0; long rowSum = 0;
                for (int x = 0; x < w; x++) {
                    uint a = row[x] >> 24;
                    if (a == 0) continue;
                    if (first < 0) first = x;
                    last = x;
                    if (a >= 128) { count++; rowSum += x; }
                }
                if (first < 0) continue;
                if (first < x0) x0 = first;
                if (last > x1) x1 = last;
                if (y < y0) y0 = y;
                y1 = y;
                if (frame.Top < 0 && count >= wide) frame.Top = y;
                if (frame.Top >= 0 && y < frame.Top + headRows) { sumX += rowSum; solid += count; }
            }
        if (x1 < 0) return frame;
        if (frame.Top < 0) frame.Top = y0;
        if (solid > 0) frame.HeadX = (int)(sumX / solid);
        frame.X = x0; frame.Y = y0; frame.W = x1 - x0 + 1; frame.H = y1 - y0 + 1;
        frame.Pixels = pool != null ? pool.Rent(frame.W * frame.H * 4) : new byte[frame.W * frame.H * 4];
        for (int y = 0; y < frame.H; y++)
            Buffer.BlockCopy(canvas, ((y0 + y) * w + x0) * 4, frame.Pixels, y * frame.W * 4, frame.W * 4);
        return frame;
    }

    public void Dispose() { file.Dispose(); }
}

/// <summary>
/// Scales the premultiplied source onto the canvas. Large reductions are first done by exact 2x2
/// averaging (cheap, and the ideal filter for halving); the rest is a bicubic (Catmull-Rom) filter
/// that widens when shrinking, so edges stay smooth at any size. Only the box that has alpha is
/// touched, which makes this several times faster than a general-purpose image scaler here.
/// </summary>
static unsafe class Resampler {
    const int Shift = 14, One = 1 << Shift;

    public static void Shrink(Scratch scratch, int sourceWidth, int sourceHeight, Rectangle box, float x, float y, float kx, float ky, int w, int h) {
        byte[] source = scratch.Full;
        // How often the picture is halved first: once at half size or less, twice at a quarter or less.
        int levels = 0;
        while (levels < 2 && Math.Max(kx, ky) * (1 << levels) <= .5f && (sourceWidth | sourceHeight) % (2 << levels) == 0) levels++;
        // The box is widened to a multiple of 2 (or of 4 for two halvings), so that every halving works on whole
        // pairs of pixels. The picture's own size is such a multiple, so the box never leaves it.
        int grid = (1 << levels) - 1;
        box = Rectangle.FromLTRB(box.Left & ~grid, box.Top & ~grid, (box.Right + grid) & ~grid, (box.Bottom + grid) & ~grid);
        for (int level = 0; level < levels; level++) {
            int hw = box.Width / 2, hh = box.Height / 2;
            byte[] half = level == 0 ? scratch.HalfA : scratch.HalfB;
            if (half.Length < hw * hh * 4) { half = new byte[hw * hh * 4]; if (level == 0) scratch.HalfA = half; else scratch.HalfB = half; }
            fixed (byte* from = source, to = half)
                for (int r = 0; r < hh; r++) {
                    byte* a = from + ((long)(box.Top + 2 * r) * sourceWidth + box.Left) * 4, b = a + (long)sourceWidth * 4, o = to + (long)r * hw * 4;
                    for (int i = 0; i < hw * 4; i += 4, a += 8, b += 8) {
                        o[i] = (byte)((a[0] + a[4] + b[0] + b[4] + 2) >> 2); o[i + 1] = (byte)((a[1] + a[5] + b[1] + b[5] + 2) >> 2);
                        o[i + 2] = (byte)((a[2] + a[6] + b[2] + b[6] + 2) >> 2); o[i + 3] = (byte)((a[3] + a[7] + b[3] + b[7] + 2) >> 2);
                    }
                }
            // The half-size picture starts where the box started and is twice as coarse.
            x += box.Left * kx; y += box.Top * ky; kx *= 2; ky *= 2;
            source = half; sourceWidth = hw; box = new Rectangle(0, 0, hw, hh);
        }
        Draw(scratch, source, sourceWidth, box, x, y, kx, ky, w, h);
    }

    /// <summary>For each output position: the first source position and the weights of its neighbours.</summary>
    sealed class Taps {
        public int From, To;            // output range [From, To)
        public int[] First, Weights;    // Weights holds Width entries per output position
        public int Width;
    }

    static float Cubic(float x) {
        x = Math.Abs(x);
        if (x < 1) return (1.5f * x - 2.5f) * x * x + 1;
        return x < 2 ? ((-.5f * x + 2.5f) * x - 4) * x + 2 : 0;
    }

    /// <summary>Output position d has its centre at source position (d + 0.5 - origin) / scale.</summary>
    static Taps Plan(float origin, float scale, int sourceFrom, int sourceTo, int outputSize) {
        float stretch = Math.Max(1, 1 / scale), radius = 2 * stretch;
        int reach = (int)Math.Ceiling(2 * Math.Max(1, scale)) + 1;
        var t = new Taps {
            From = Math.Max(0, (int)Math.Floor(origin + sourceFrom * scale) - reach),
            To = Math.Min(outputSize, (int)Math.Ceiling(origin + sourceTo * scale) + reach),
            Width = (int)Math.Ceiling(2 * radius) + 1
        };
        int n = Math.Max(0, t.To - t.From);
        t.First = new int[n]; t.Weights = new int[n * t.Width];
        var raw = new float[t.Width];
        for (int d = 0; d < n; d++) {
            float centre = (t.From + d + .5f - origin) / scale;
            int first = (int)Math.Ceiling(centre - radius - .5f);
            float sum = 0;
            for (int i = 0; i < t.Width; i++) { raw[i] = Cubic((first + i + .5f - centre) / stretch); sum += raw[i]; }
            // Neighbours outside the box are transparent: they keep their share, so edges fade out correctly.
            // Positions are stored clamped into the box so that a zero weight never reads outside the buffer.
            int skip = Math.Max(0, sourceFrom - first);
            t.First[d] = first + skip;
            for (int i = skip; i < t.Width; i++)
                if (first + i < sourceTo && sum != 0) t.Weights[d * t.Width + i - skip] = (int)Math.Round(raw[i] / sum * One);
            if (t.First[d] + t.Width > sourceTo) {      // shift the window back inside the box
                int shift = Math.Min(t.First[d] + t.Width - sourceTo, t.First[d] - sourceFrom);
                if (shift > 0) {
                    for (int i = t.Width - 1; i >= 0; i--) t.Weights[d * t.Width + i] = i >= shift ? t.Weights[d * t.Width + i - shift] : 0;
                    t.First[d] -= shift;
                }
            }
        }
        return t;
    }

    static byte Clamp(int value) { value = (value + One / 2) >> Shift; return (byte)(value < 0 ? 0 : value > 255 ? 255 : value); }

    static void Draw(Scratch scratch, byte[] picture, int sourceWidth, Rectangle box, float x, float y, float kx, float ky, int w, int h) {
        Taps across = Plan(x, kx, box.Left, box.Right, w), down = Plan(y, ky, box.Top, box.Bottom, h);
        int ow = across.To - across.From, oh = down.To - down.From;
        if (ow <= 0 || oh <= 0 || across.Width > box.Width || down.Width > box.Height) return;
        if (scratch.Rows.Length < box.Height * ow * 4) scratch.Rows = new byte[box.Height * ow * 4];
        if (scratch.Sum.Length < ow * 4) scratch.Sum = new int[ow * 4];
        fixed (byte* source = picture, rows = scratch.Rows, canvas = scratch.Canvas)
        fixed (int* weightsX = across.Weights, weightsY = down.Weights, firstX = across.First, sum = scratch.Sum) {
            // Horizontal pass: every source row of the box becomes one row of the output width.
            int tapsX = across.Width;
            for (int r = 0; r < box.Height; r++) {
                byte* line = source + ((long)(box.Top + r) * sourceWidth) * 4, output = rows + (long)r * ow * 4;
                for (int d = 0; d < ow; d++, output += 4) {
                    int* weight = weightsX + d * tapsX;
                    byte* p = line + (long)firstX[d] * 4;
                    int b = 0, g = 0, red = 0, a = 0;
                    for (int i = 0; i < tapsX; i++, p += 4) {
                        if (p[3] == 0) continue;            // transparent neighbours add nothing
                        int k = weight[i];
                        b += p[0] * k; g += p[1] * k; red += p[2] * k; a += p[3] * k;
                    }
                    if (a == 0) *(uint*)output = 0;
                    else { output[0] = Clamp(b); output[1] = Clamp(g); output[2] = Clamp(red); output[3] = Clamp(a); }
                }
            }
            // Vertical pass, one output row at a time.
            for (int d = 0; d < oh; d++) {
                for (int i = 0; i < ow * 4; i++) sum[i] = 0;
                int* weight = weightsY + d * down.Width;
                for (int i = 0; i < down.Width; i++) {
                    int k = weight[i];
                    if (k == 0) continue;
                    byte* line = rows + (long)(down.First[d] + i - box.Top) * ow * 4;
                    for (int j = 0; j < ow * 4; j++) sum[j] += line[j] * k;
                }
                byte* output = canvas + ((long)(down.From + d) * w + across.From) * 4;
                for (int j = 0; j < ow; j++, output += 4) {
                    byte a = Clamp(sum[j * 4 + 3]);
                    if (a == 0) { *(uint*)output = 0; continue; }
                    // The filter can overshoot slightly; premultiplied colour may never exceed its alpha.
                    output[0] = Math.Min(a, Clamp(sum[j * 4])); output[1] = Math.Min(a, Clamp(sum[j * 4 + 1]));
                    output[2] = Math.Min(a, Clamp(sum[j * 4 + 2])); output[3] = a;
                }
            }
        }
    }
}
