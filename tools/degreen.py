"""Takes the green of the backdrop out of the rim of a cut clip (.az), where greencut left some.

    python degreen.py in.az out.az video.mp4 [first-last ...] [--quality 92] [--gaps 0.25]

Thin hair in front of the green comes out of a video as an olive mix that greencut takes for solid
figure, and small patches of backdrop enclosed by a hand stay in. Here the clip itself says what she
looks like: from deep inside the figure, for every red and blue the most green that occurs there. Near
the outline a pixel that is greener than that is a mix with the backdrop: the share of backdrop is
taken out of the colour and off the opacity. video.mp4 only gives the backdrop's green. With ranges
(frame numbers, inclusive) only those frames are changed; the others are copied as they are.
--gaps also clears green patches a little way inside the figure, below that share of her height
(0 = everywhere; only for a clip in which her green eyes do not show wide open).
Needs numpy and opencv-python.
"""
import struct, sys
import cv2 as cv
import numpy as np

BIN = 8


def read(path):
    d = open(path, 'rb').read(); n, = struct.unpack_from('<i', d, 0); p = 4; out = []
    for _ in range(n):
        a, b = struct.unpack_from('<ii', d, p); p += 8; out.append((d[p:p + a], d[p + a:p + a + b])); p += a + b
    return out


def decode(pair):
    return cv.imdecode(np.frombuffer(pair[0], np.uint8), cv.IMREAD_COLOR), cv.imdecode(np.frombuffer(pair[1], np.uint8), cv.IMREAD_GRAYSCALE)


def depth(alpha):
    """How far inside the solid figure every pixel lies."""
    return cv.distanceTransform((alpha == 255).astype(np.uint8), cv.DIST_L2, 3)


def learn(frames, picks):
    """For every (red, blue): the most green the inside of the figure shows."""
    size = 256 // BIN; seen = [[] for _ in range(size * size)]
    for i in picks:
        c, a = decode(frames[i]); deep = depth(a) > c.shape[0] * .022            # deep enough to be free of the backdrop, near enough to still hold hair
        b, g, r = (c[..., k][deep].astype(np.int32) for k in range(3))
        ok = g <= np.maximum(r, b) + 2                       # her green eyes are no measure for her hair
        cell = (r[ok] // BIN) * size + b[ok] // BIN; g = g[ok]
        order = np.argsort(cell); cell, g = cell[order], g[order]
        for k, part in zip(*np.unique(cell, return_index=True)): seen[k].append(g[part:part + np.searchsorted(cell[part:], k, 'right')])
    table = np.full((size, size), -1, np.float32)
    for k, parts in enumerate(seen):
        if parts:
            v = np.concatenate(parts)
            if v.size >= 40: table[k // size, k % size] = np.percentile(v, 96)
    # Colours never seen inside: no greener than a plain mix of red and blue allows.
    rr, bb = np.meshgrid(np.arange(size) * BIN + BIN / 2, np.arange(size) * BIN + BIN / 2, indexing='ij')
    plain = np.minimum(np.maximum(rr, bb), .62 * rr + .33 * bb + 6)
    table = np.where(table < 0, plain, np.minimum(table, np.maximum(rr, bb)))
    return cv.GaussianBlur(table, (3, 3), 0)


def allowed(table, r, b):
    size = table.shape[0]
    return table[np.clip(r / BIN, 0, size - 1).astype(np.int32), np.clip(b / BIN, 0, size - 1).astype(np.int32)]


def clean(c, a, table, key, gaps=None):
    h = c.shape[0]; reach = h * .016
    d = depth(a); f = c.astype(np.float32)
    band = (a > 0) & (d < reach)
    green = f[..., 1] - np.maximum(f[..., 0], f[..., 2])
    # Backdrop seen through a gap and taken for figure (between an arm and the body, a hand and the hair) is green
    # and lies not far inside. Only below the given share of her height, so that green eyes can be left out.
    if gaps is not None:
        rows = np.where((a > 128).any(1))[0]; low = np.zeros(a.shape, bool); low[int(rows[0] + gaps * (rows[-1] - rows[0])):] = True
        band |= (green > 10) & (d < h * .04) & low
    # A grey that leans a little to green is a thing of hers (a silver laptop in green light), not hair in front of the backdrop.
    grey = (f.max(2) - f.min(2) < 40) & (green < 30)
    band &= (a > 0) & ~grey
    ys, xs = np.where(band)
    if ys.size == 0: return c, a
    px = f[ys, xs]; share = np.full(ys.size, -1, np.float32); best = px.copy()
    for t in np.linspace(0, .94, 48):                         # the least backdrop that explains the green
        fg = np.clip((px - t * key) / (1 - t), 0, 255)
        fits = (share < 0) & (fg[:, 1] <= allowed(table, fg[:, 2], fg[:, 0]) + 1)
        share[fits] = t; best[fits] = fg[fits]
    # Nothing explains it: backdrop if it is plainly green, else her own colour (a white collar), which stays.
    own = px[:, 1] - np.maximum(px[:, 0], px[:, 2])
    share[(share < 0) & (own > 14)] = 1; share[share < 0] = 0
    share[share < .03] = 0
    out, alpha = f.copy(), a.astype(np.float32)
    out[ys, xs] = np.where((share > 0)[:, None], best, px)
    alpha[ys, xs] *= 1 - share
    alpha[alpha < 10] = 0
    # A hole cut into the figure gets a soft edge, and what is hidden takes the colours beside it.
    cut = np.zeros(a.shape, np.float32); cut[ys, xs] = share
    alpha = np.where(cut > 0, np.minimum(alpha, cv.GaussianBlur(alpha, (0, 0), .7) * 1.02), alpha)
    kept = (alpha > 128).astype(np.float32)
    near = cv.GaussianBlur(out * kept[..., None], (0, 0), 3) / np.maximum(cv.GaussianBlur(kept, (0, 0), 3), 1e-3)[..., None]
    hidden = (alpha < 40) & (cv.GaussianBlur(kept, (0, 0), 3) > .02)
    out[hidden] = near[hidden]
    # Whatever green is left at the rim is capped.
    rim = ((d < reach) | (alpha < 255)) & ~grey
    cap = allowed(table, out[..., 2], out[..., 0])
    out[..., 1] = np.where(rim & (out[..., 1] > cap), cap, out[..., 1])
    return np.clip(out, 0, 255).astype(np.uint8), np.clip(alpha + .5, 0, 255).astype(np.uint8)


def backdrop(video):
    cap = cv.VideoCapture(video); n = int(cap.get(cv.CAP_PROP_FRAME_COUNT)); px = []
    for i in np.linspace(0, n - 1, 8).astype(int):
        cap.set(cv.CAP_PROP_POS_FRAMES, int(i)); ok, f = cap.read()
        if ok: px.append(np.concatenate([f[:16].reshape(-1, 3), f[:, :16].reshape(-1, 3), f[:, -16:].reshape(-1, 3)]))
    return np.median(np.concatenate(px), 0).astype(np.float32)


def main():
    args = sys.argv[1:]; quality = 92; gaps = None
    if '--gaps' in args: k = args.index('--gaps'); gaps = float(args[k + 1]); del args[k:k + 2]
    if '--quality' in args: k = args.index('--quality'); quality = int(args[k + 1]); del args[k:k + 2]
    src, dst, video = args[:3]
    frames = read(src); n = len(frames)
    ranges = [tuple(int(v) for v in r.split('-')) for r in args[3:]] or [(0, n - 1)]
    todo = sorted({i for lo, hi in ranges for i in range(lo, min(hi, n - 1) + 1)})
    key = backdrop(video); table = learn(frames, todo[::max(1, len(todo) // 40)])
    print(f'{src}: {n} frames, {len(todo)} to clean, backdrop BGR {key.round().tolist()}')
    changed = 0; todo = set(todo)
    with open(dst, 'wb') as o:
        o.write(struct.pack('<i', n))
        for i, pair in enumerate(frames):
            if i in todo:
                c, a = decode(pair); c2, a2 = clean(c, a, table, key, gaps); changed += int((a2 != a).sum())
                pair = (cv.imencode('.jpg', c2, [cv.IMWRITE_JPEG_QUALITY, quality, cv.IMWRITE_JPEG_SAMPLING_FACTOR, cv.IMWRITE_JPEG_SAMPLING_FACTOR_444])[1].tobytes(),
                        cv.imencode('.png', a2, [cv.IMWRITE_PNG_COMPRESSION, 6])[1].tobytes())
            o.write(struct.pack('<ii', len(pair[0]), len(pair[1]))); o.write(pair[0]); o.write(pair[1])
    print(f'{dst}: opacity changed on {changed // max(1, len(todo))} pixels a frame')


if __name__ == '__main__':
    main()
