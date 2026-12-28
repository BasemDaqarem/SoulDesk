using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

/// <summary>
/// Decodes frames on a background thread, a few frames ahead of the playhead, and keeps recent
/// ones in memory so loops (standing, working, sleeping) stop costing CPU after the first pass.
/// The window thread never decodes: it only copies a ready frame.
/// </summary>
sealed class Player : IDisposable {
    readonly Clip[] clips;
    readonly object gate = new object();
    readonly Dictionary<int, Packed> cache = new Dictionary<int, Packed>();       // packed: more than twice as many frames fit
    readonly HashSet<int> failed = new HashSet<int>();
    readonly Thread worker;
    readonly Action ready;                 // called (on the worker) when a wanted frame arrives
    readonly long budget;
    int[] wanted = new int[0];
    int width, height, generation;
    long bytes, peak, stamp, decodedAt = long.MinValue / 2;       // peak: the most that was held since the memory was last given back
    readonly FramePool pool = new FramePool();
    const long Most = 320L << 20;          // however long the clip she is in: never more than this
    double decodeMs;                       // recent average time to prepare one frame
    readonly System.Diagnostics.Stopwatch clock;
    bool quit;

    public long CachedBytes { get { lock (gate) return bytes; } }
    public int CachedFrames { get { lock (gate) return cache.Count; } }

    /// <summary>What a frame is kept under: the file it is in. A short movement and the clip it is a piece of share their frames.</summary>
    public static int Key(int clip, int frame) { return Act.Source(clip) << 16 | frame; }

    public Player(Clip[] clips, long budgetBytes, System.Diagnostics.Stopwatch clock, Action ready) {
        this.clips = clips; this.ready = ready; this.clock = clock; budget = budgetBytes;
        worker = new Thread(Work) { IsBackground = true, Name = "decode", Priority = ThreadPriority.BelowNormal };
        worker.Start();
    }

    /// <summary>Sets the window size the frames are prepared for. Frames of another size are dropped.</summary>
    public void Resize(int w, int h) {
        lock (gate) {
            if (w == width && h == height) return;
            width = w; height = h;
            Drop();                         // buffers of the old size fit nothing any more
            Monitor.PulseAll(gate);
        }
    }

    void Drop() { generation++; cache.Clear(); failed.Clear(); bytes = 0; pool.Clear(); }

    /// <summary>
    /// Nobody can see her for a while (a match, a full-screen program, a locked screen): the frames are given back, a hundred
    /// megabytes and more. Nothing is prepared until frames are asked for again.
    /// </summary>
    public void Forget() {
        lock (gate) { wanted = new int[0]; Drop(); peak = 0; }
        GiveBack();         // the one moment at which a full collection disturbs nobody, and without it the memory would stay taken
    }

    const long Worth = 64L << 20;
    /// <summary>Much less is held than before (another size, or a long clip is over), and the difference is still taken from the computer.</summary>
    public bool Slack { get { lock (gate) return peak - bytes > Worth; } }
    /// <summary>Gives that difference back. Everything stands still for about a tenth of a second: only for a moment at which she does, too.</summary>
    public void Tidy() {
        lock (gate) peak = bytes;
        GiveBack();
    }

    static void GiveBack() {
        System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect();
    }

    /// <summary>The frames to have ready, most urgent first. Replaces the previous request.</summary>
    public void Want(int[] keys, int count) {
        lock (gate) {
            bool same = wanted.Length == count;
            for (int i = 0; same && i < count; i++) same = wanted[i] == keys[i];
            if (same) return;
            wanted = new int[count];
            Array.Copy(keys, wanted, count);
            if (FirstMissing() >= 0) Monitor.PulseAll(gate);       // all in memory already: the decoder sleeps on
        }
    }

    /// <summary>Copies a ready frame onto a canvas of the current size. False while it is still decoding.</summary>
    public bool Paint(int key, byte[] canvas, out int top, out int headX) {
        top = 0; headX = 0;
        lock (gate) {
            Packed f;
            if (!cache.TryGetValue(key, out f) || canvas.Length != f.CanvasW * f.CanvasH * 4) return false;
            f.Stamp = ++stamp;
            Array.Clear(canvas, 0, canvas.Length);
            f.Draw(canvas);
            top = f.Top; headX = f.HeadX;
            return true;
        }
    }

    /// <summary>
    /// Paints the newest ready frame of a clip at or just before "frame" (at most "back" frames earlier).
    /// Returns its key, or -1 if none is ready. Nothing is copied when that frame is "already" on the canvas.
    /// This is what keeps playback moving when decoding is slower than real time (on battery, at large sizes).
    /// </summary>
    public int PaintLatest(int clip, int frame, int back, int already, byte[] canvas, ref int top, ref int headX) {
        lock (gate)
            for (int f = frame; f >= frame - back && f >= 0; f--) {
                int key = Key(clip, f);
                if (!cache.ContainsKey(key)) continue;
                if (key != already) Paint(key, canvas, out top, out headX);
                return key;
            }
        return -1;
    }

    /// <summary>
    /// How many frames to advance per decoded frame so that decoding keeps up: 1 normally, more when one
    /// frame takes longer to prepare than it is shown. Falls back to 1 after a quiet spell, to try again.
    /// </summary>
    public int Step(long nowMs) {
        lock (gate) {
            if (nowMs - decodedAt > 3000) return MinStep;
            return Math.Max(MinStep, Math.Min(4, (int)Math.Ceiling(decodeMs * 1.15 * Clip.Fps / 1000)));
        }
    }
    /// <summary>2 while saving power: new frames are prepared at half rate (frames already in memory still play in full).</summary>
    public volatile int MinStep = 1;
    public double DecodeMs { get { lock (gate) return decodeMs; } }

    void Work() {
        using (var scratch = new Scratch { Pool = pool })
            while (true) {
                int key = -1, w, h, gen;
                lock (gate) {
                    while (!quit && (width == 0 || (key = FirstMissing()) < 0)) Monitor.Wait(gate);
                    if (quit) return;
                    w = width; h = height; gen = generation;
                }
                Packed frame = null;
                long started = clock.ElapsedMilliseconds;
                try {
                    Frame plain = clips[key >> 16].Read(key & 0xFFFF, w, h, scratch);
                    frame = Packed.From(plain, pool);
                    pool.Return(plain.Pixels);      // the next frame is cut out into the same buffer
                }
                catch (Exception error) { Log.Write("frame " + (key >> 16) + ":" + (key & 0xFFFF), error); }
                bool awaited;
                lock (gate) {
                    decodedAt = clock.ElapsedMilliseconds;
                    decodeMs = decodeMs == 0 ? decodedAt - started : decodeMs * .8 + (decodedAt - started) * .2;
                    if (gen != generation) continue;
                    if (frame == null) failed.Add(key);
                    else {
                        frame.Stamp = ++stamp;
                        cache[key] = frame; bytes += frame.Length; peak = Math.Max(peak, bytes);
                        Evict();
                    }
                    // Only the frame the window is waiting for is worth an extra step: those prepared ahead are found at their own time.
                    awaited = wanted.Length == 0 || key == wanted[0] || frame == null;
                }
                if (awaited) ready();
            }
    }

    int FirstMissing() {
        foreach (int key in wanted)
            if (!cache.ContainsKey(key) && !failed.Contains(key)) return key;
        return -1;
    }

    /// <summary>
    /// Drops the least recently shown frames that are not part of the current request. Frames of the clip she is in
    /// go last: the long clips (standing, working, watching) run round and round for as long as they are held, and a
    /// loop that does not fit whole is decoded again on every pass, which costs far more than the memory saves.
    /// So the clip in use may take more than the budget, up to "Most"; the other clips make room for it first.
    /// A clip that is larger than even that (the work clip, at the largest sizes) gives up the frames just played: thrown out by
    /// age, each would go just before its turn came round, and every frame would be decoded again on every pass.
    /// </summary>
    void Evict() {
        int current = wanted.Length > 0 ? wanted[0] >> 16 : -1, head = wanted.Length > 0 ? wanted[0] & 0xFFFF : 0, behind = head - 10, from = 0, to = 0;
        if (current < 0 || !Act.Loop(current, clips[current].Count, out from, out to) || head < from) from = 0;
        while (bytes > budget) {
            int oldest = -1, own = -1; long best = long.MaxValue, bestOwn = long.MaxValue;
            foreach (var pair in cache) {
                if (Array.IndexOf(wanted, pair.Key) >= 0) continue;
                if (pair.Key >> 16 != current) { if (pair.Value.Stamp < best) { best = pair.Value.Stamp; oldest = pair.Key; } }
                else {      // the one that is needed last: the way into a loop she is already in, then what was just played, and only then the end of the clip
                    int f = pair.Key & 0xFFFF; long order = f < from ? -200000L - f : f < behind ? -100000L - f : -f;
                    if (order < bestOwn) { bestOwn = order; own = pair.Key; }
                }
            }
            if (oldest < 0 && bytes > Most) oldest = own;
            if (oldest < 0) return;
            Packed gone = cache[oldest];
            bytes -= gone.Length;
            cache.Remove(oldest);
            pool.Return(gone.Data);       // nothing else holds it: frames are only ever copied out of the cache, under the lock
        }
    }

    public void Dispose() {
        lock (gate) { quit = true; Monitor.PulseAll(gate); }
        worker.Join(2000);
    }
}

/// <summary>
/// Wakes the window thread exactly when the next frame is due. A normal UI timer only fires on a
/// ~15.6 ms grid, which makes 24 fps video alternate between 31 and 47 ms per frame.
/// </summary>
sealed class Pacer : IDisposable {
    readonly Thread thread;
    readonly AutoResetEvent changed = new AutoResetEvent(false);
    readonly ManualResetEvent timer = new ManualResetEvent(false);
    readonly System.Diagnostics.Stopwatch clock;
    readonly IntPtr target;
    long due;                // clock milliseconds of the next tick
    int posted;              // 1 while a tick message is waiting in the queue
    volatile bool quit;

    public Pacer(IntPtr window, System.Diagnostics.Stopwatch clock) {
        target = window; this.clock = clock;
        IntPtr handle = Native.CreateWaitableTimerExW(IntPtr.Zero, null, 2 /* high resolution */, 0x1F0003);
        if (handle == IntPtr.Zero) handle = Native.CreateWaitableTimerExW(IntPtr.Zero, null, 0, 0x1F0003);
        timer.SafeWaitHandle = new Microsoft.Win32.SafeHandles.SafeWaitHandle(handle, true);
        thread = new Thread(Run) { IsBackground = true, Name = "pacer", Priority = ThreadPriority.AboveNormal };
        thread.Start();
    }

    /// <summary>The window thread calls this at the end of every tick with the time of the next one.</summary>
    public void Next(long clockMs) {
        Interlocked.Exchange(ref due, clockMs);
        Interlocked.Exchange(ref posted, 0);
        changed.Set();
    }

    /// <summary>Asks for a tick as soon as possible (a frame became ready, the state changed).</summary>
    public void Now() {
        if (quit) return;
        Interlocked.Exchange(ref due, 0);
        try { changed.Set(); } catch (ObjectDisposedException) { }      // a frame finished on another thread while she was closing
    }

    void Run() {
        var handles = new WaitHandle[] { changed, timer };
        while (!quit) {
            long wait = Interlocked.Read(ref due) - clock.ElapsedMilliseconds;
            if (wait > 0) {
                long relative = -wait * 10000;          // 100 ns units, negative = from now
                Native.SetWaitableTimer(timer.SafeWaitHandle.DangerousGetHandle(), ref relative, 0, IntPtr.Zero, IntPtr.Zero, false);
                if (WaitHandle.WaitAny(handles) == 0) continue;     // the due time moved: look again
            }
            if (quit) break;
            if (Interlocked.Exchange(ref posted, 1) == 0) Native.PostMessage(target, Native.WM_TICK, IntPtr.Zero, IntPtr.Zero);
            // Wait until the window thread has handled it and set the next time. If that never comes
            // (a lost message), allow another one to be posted.
            if (!changed.WaitOne(1000)) Interlocked.Exchange(ref posted, 0);
        }
    }

    public void Dispose() { quit = true; changed.Set(); thread.Join(1000); timer.Dispose(); changed.Dispose(); }
}
