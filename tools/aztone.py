"""Bring a clip's colours to those of the clip it continues.

    python aztone.py in.az out.az before.az

The first frame of in.az is matched to the last frame of before.az (same pose expected): one
brightness curve per colour channel, taken from the two pictures' solid pixels, is applied to
every frame. Transparency is copied untouched.
"""
import struct, sys
import numpy as np, cv2 as cv


def frames(path):
    with open(path, 'rb') as f:
        n, = struct.unpack('<i', f.read(4))
        for _ in range(n):
            a, b = struct.unpack('<ii', f.read(8))
            yield f.read(a), f.read(b)


def picture(pair):
    return cv.imdecode(np.frombuffer(pair[0], np.uint8), cv.IMREAD_COLOR), cv.imdecode(np.frombuffer(pair[1], np.uint8), cv.IMREAD_GRAYSCALE)


def curve(source, target):
    """Lookup table that gives source's values the distribution of target's (smoothed, monotonic)."""
    points = np.linspace(2, 98, 25)
    a, b = np.percentile(source, points), np.percentile(target, points)
    shift = np.interp(np.arange(256), a, b - a)
    shift = cv.GaussianBlur(shift.reshape(-1, 1).astype(np.float32), (1, 0), 6).ravel()
    return np.clip(np.arange(256) + shift, 0, 255).astype(np.uint8)


def main():
    source, out, before = sys.argv[1:4]
    last = None
    for last in frames(before): pass
    target, target_alpha = picture(last)
    table = None
    kept = []
    for pair in frames(source):
        colour, alpha = picture(pair)
        if table is None:
            both = (alpha > 250) & (target_alpha > 250)
            table = [curve(colour[..., c][both], target[..., c][both]) for c in range(3)]
            print('shift at 64/128/192:', [[int(t[v]) - v for v in (64, 128, 192)] for t in table])
        fixed = cv.merge([cv.LUT(colour[..., c], table[c]) for c in range(3)])
        ok, jpg = cv.imencode('.jpg', fixed, [cv.IMWRITE_JPEG_QUALITY, 97, cv.IMWRITE_JPEG_SAMPLING_FACTOR, cv.IMWRITE_JPEG_SAMPLING_FACTOR_444])
        kept.append((jpg.tobytes(), pair[1]))
    with open(out, 'wb') as f:
        f.write(struct.pack('<i', len(kept)))
        for jpg, png in kept:
            f.write(struct.pack('<ii', len(jpg), len(png))); f.write(jpg); f.write(png)
    print('%s: %d frames' % (out, len(kept)))


main()
