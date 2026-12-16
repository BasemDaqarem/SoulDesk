"""Cuts a clip filmed on flat chroma-key green and writes it as an .az clip for Azusa.

    python greencut.py video.mp4 out.az [check.jpg] [--match reference.png]

For every pixel the colour of the figure behind the green is estimated from the solid figure next
to it, the opacity is how far the pixel lies from the green towards that colour, and the green is
taken back out of the colour. check.jpg gets a few frames on black and on white for inspection.
With --match the colours are brought to those of a reference still on the same green (the picture the
clip was generated from): the first frame gets the reference's average colour, and the slow colour
drift of generated video (the balance of red and blue against green) is held at that of the first frame.
Needs numpy and opencv-python.
"""
import struct, sys
from pathlib import Path
import cv2 as cv
import numpy as np


def read(path):
    cap = cv.VideoCapture(str(path)); frames = []
    while True:
        ok, f = cap.read()
        if not ok: break
        frames.append(f)
    if not frames: raise SystemExit(f'cannot read {path}')
    return frames


def backdrop(frames):
    """The green, from the borders of a few frames (the figure never reaches them)."""
    picks = [frames[i] for i in np.linspace(0, len(frames) - 1, 8).astype(int)]
    px = np.concatenate([np.concatenate([f[:24].reshape(-1, 3), f[:, :24].reshape(-1, 3), f[:, -24:].reshape(-1, 3)]) for f in picks])
    return np.median(px, 0).astype(np.float32)


def cut(frame, key):
    c = frame.astype(np.float32)
    b, g, r = c[..., 0], c[..., 1], c[..., 2]
    green = g - np.maximum(r, b)                     # how green a pixel is; about `full` on the backdrop
    full = float(key[1] - max(key[0], key[2]))
    away = np.abs(c - key).sum(2)

    # Certain figure: not green at all, and not at the very rim. Certain backdrop: as green as the key.
    solid = (green < .10 * full).astype(np.uint8)
    solid = cv.morphologyEx(solid, cv.MORPH_OPEN, np.ones((3, 3), np.uint8))
    core = cv.erode(solid, cv.getStructuringElement(cv.MORPH_ELLIPSE, (5, 5)))
    # Anything enclosed by the figure belongs to it (green eyes, a green tint in a fold).
    inside = np.zeros_like(solid)
    contours, _ = cv.findContours(cv.morphologyEx(solid, cv.MORPH_CLOSE, np.ones((5, 5), np.uint8)), cv.RETR_EXTERNAL, cv.CHAIN_APPROX_NONE)
    big = [k for k in contours if cv.contourArea(k) > 400]
    cv.drawContours(inside, big, -1, 1, cv.FILLED)
    # ... but not the backdrop seen through a gap (between an arm and the body, between the legs).
    gap = (green > .45 * full).astype(np.uint8)
    # A small greenish spot that is far from the backdrop's own colour is part of her (green eyes), not a gap.
    count, label, stats, _ = cv.connectedComponentsWithStats(gap, connectivity=8)
    for i in range(1, count):
        if stats[i, cv.CC_STAT_AREA] < 120:
            spot = label == i
            if np.median(away[spot]) > 90 and green[spot].max() < .7 * full: gap[spot] = 0
    inside[cv.dilate(gap, np.ones((3, 3), np.uint8)) > 0] = 0
    deep = cv.erode(inside, cv.getStructuringElement(cv.MORPH_ELLIPSE, (9, 9)))
    back = (green > .80 * full) | (away < 26)

    # The figure's own colour around every pixel: the solid colours, spread outward.
    weight = core.astype(np.float32)
    own = np.zeros_like(c); mass = np.zeros_like(weight)
    for sigma in (1.5, 3, 6, 14):                    # nearest colours first, wider only where nothing is near
        w = cv.GaussianBlur(weight, (0, 0), sigma)
        col = cv.GaussianBlur(c * weight[..., None], (0, 0), sigma)
        take = (mass < 1e-3) & (w > 1e-3)
        own[take] = col[take] / w[take][:, None]
        mass[take] = 1
    own[core > 0] = c[core > 0]

    # Opacity: where the pixel lies on the line from the green to the figure's colour.
    line = own - key
    alpha = np.clip(((c - key) * line).sum(2) / np.maximum((line * line).sum(2), 1), 0, 1)
    # A pixel that is still mostly green cannot be mostly figure (lighter or darker green patches of the backdrop).
    alpha = np.minimum(alpha, np.clip((.80 * full - green) / (.45 * full), 0, 1))
    alpha[back] = 0
    alpha[mass == 0] = 0
    alpha[(core > 0) | (deep > 0)] = 1
    # Lone specks far from the figure are noise in the backdrop.
    near = cv.dilate(inside, cv.getStructuringElement(cv.MORPH_ELLIPSE, (41, 41)))
    alpha[near == 0] = 0
    alpha[alpha < .04] = 0

    # Colour: take the green share back out; where little of the figure is left, trust the neighbours.
    a = alpha[..., None]
    pure = (c - (1 - a) * key) / np.maximum(a, .05)
    trust = np.clip((a - .15) / .5, 0, 1)
    colour = np.where(a >= 1, c, trust * pure + (1 - trust) * own)
    edge = (alpha < 1) | (deep == 0)
    limit = np.maximum(colour[..., 2], colour[..., 0])            # what green is left at the rim is capped
    colour[..., 1] = np.where(edge & (colour[..., 1] > limit), limit, colour[..., 1])
    # Outside the figure the picture continues in the figure's colours, so compression cannot bleed green into the rim.
    colour = np.where(a > 0, colour, own * (mass[..., None] > 0))
    return np.clip(colour, 0, 255).astype(np.uint8), (alpha * 255 + .5).astype(np.uint8)


def over(colour, alpha, shade):
    a = alpha[..., None].astype(np.float32) / 255
    return (colour * a + shade * (1 - a)).astype(np.uint8)


def tone(colour, alpha):
    """Average colour of the solid figure."""
    return colour[alpha > 250].reshape(-1, 3).mean(0)


def gains(cuts, reference):
    """Per frame and channel: what brings the first frame to the reference and keeps the later ones in its balance."""
    means = np.array([tone(c, a) for c, a in cuts])                       # frames x BGR
    width = 8.0; reach = int(3 * width)
    kernel = np.exp(-.5 * (np.arange(-reach, reach + 1) / width) ** 2); kernel /= kernel.sum()
    padded = np.concatenate([means[-reach:], means, means[:reach]]) if np.abs(means[0] - means[-1]).max() < 2 else np.pad(means, ((reach, reach), (0, 0)), mode='edge')
    smooth = np.stack([np.convolve(padded[:, c], kernel, mode='valid') for c in range(3)], 1)
    balance = smooth / smooth[:, 1:2]                                     # against green
    drift = np.clip(balance[0] / balance, .93, 1.07)
    level = np.clip(reference / means[0], .94, 1.08)
    return drift * level, means


def main():
    args = [a for a in sys.argv[1:] if a != '--match']
    match = sys.argv[sys.argv.index('--match') + 1] if '--match' in sys.argv else None
    if match: args.remove(match)
    sys.argv = sys.argv[:1] + args
    video, out = Path(sys.argv[1]), Path(sys.argv[2])
    frames = read(video); n = len(frames); key = backdrop(frames)
    print(f'{n} frames {frames[0].shape[1]}x{frames[0].shape[0]}, green BGR {key.round().tolist()}')
    tmp = out.with_suffix('.tmp'); shown = []; picks = set(np.linspace(0, n - 1, 6).astype(int).tolist())
    cover = []
    with open(tmp, 'wb') as f:
        f.write(struct.pack('<i', n))
        cuts = [cut(frame, key) for frame in frames]
        if match:
            still = cv.imread(match)
            edge = np.concatenate([still[:24].reshape(-1, 3), still[:, :24].reshape(-1, 3), still[:, -24:].reshape(-1, 3)])
            gain, means = gains(cuts, tone(*cut(still, np.median(edge, 0).astype(np.float32))))
            print(f'colour gains BGR: first frame {gain[0].round(3).tolist()}, range {gain.min(0).round(3).tolist()} .. {gain.max(0).round(3).tolist()}')
            cuts = [(np.clip(c * g, 0, 255).astype(np.uint8), a) for (c, a), g in zip(cuts, gain)]
            after = np.array([tone(c, a) for c, a in cuts])
            print(f'figure colour RGB: before {means.mean(0)[::-1].round(1).tolist()} (blue {means[:, 0].min():.0f}-{means[:, 0].max():.0f}), after {after.mean(0)[::-1].round(1).tolist()} (blue {after[:, 0].min():.0f}-{after[:, 0].max():.0f})')
        for i, (colour, alpha) in enumerate(cuts):
            ok1, jpg = cv.imencode('.jpg', colour, [cv.IMWRITE_JPEG_QUALITY, 97, cv.IMWRITE_JPEG_SAMPLING_FACTOR, cv.IMWRITE_JPEG_SAMPLING_FACTOR_444])
            ok2, png = cv.imencode('.png', alpha, [cv.IMWRITE_PNG_COMPRESSION, 1])
            assert ok1 and ok2
            f.write(struct.pack('<ii', jpg.size, png.size)); f.write(jpg); f.write(png)
            cover.append(((alpha > 0).sum(), ((alpha > 0) & (alpha < 255)).sum()))
            if i in picks: shown.append((i, colour, alpha))
    tmp.replace(out)
    cover = np.array(cover)
    print(f'figure pixels per frame: {cover[:, 0].min()}..{cover[:, 0].max()}, soft rim: {cover[:, 1].min()}..{cover[:, 1].max()}')
    if len(sys.argv) > 3:
        rows = [np.hstack([over(c, a, shade) for _, c, a in shown]) for shade in (0, 255, np.array([200, 40, 200]))]
        cv.imwrite(sys.argv[3], cv.resize(np.vstack(rows), None, fx=.5, fy=.5, interpolation=cv.INTER_AREA))
        i, c, a = shown[0]
        ys, xs = np.where(a > 0); top, left = ys.min(), xs.min()
        crops = []
        for (y, x) in ((top - 10, left + (xs.max() - left) // 2 - 150), (top + 480, left - 30), (ys.max() - 200, left + 20)):
            y, x = max(0, y), max(0, x)
            crops.append(np.hstack([over(c, a, s)[y:y + 240, x:x + 300] for s in (0, 255)]))
        cv.imwrite(str(Path(sys.argv[3]).with_name(Path(sys.argv[3]).stem + '_close.png')), cv.resize(np.vstack(crops), None, fx=2, fy=2, interpolation=cv.INTER_NEAREST))


if __name__ == '__main__':
    main()
