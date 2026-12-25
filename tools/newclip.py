"""A film of her standing in front of the green screen becomes a clip that fits the others, in one go.

    python newclip.py film.mp4 out.az calm.az [--narrow 0.945] [--workers 5] [--check check.png]

calm.az is the clip of her standing calmly (33.az): its colours and its build are the measure. --narrow makes her
narrower by that factor, for films in which she was drawn wider than she is. The steps: narrow, cut (greencut),
bring the colours to calm.az, clean the rim and the gaps (degreen), and clear the dark green that is left in the
narrow gaps between her arms and her body. Prints the line for layout.txt that puts her feet and her crown where
those of calm.az are. Needs numpy and opencv-python.
"""
import argparse, struct, sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
import cv2 as cv
import numpy as np
sys.path.insert(0, str(Path(__file__).parent))
import degreen, greencut

W, H = 768, 1152
K3 = np.ones((3, 3), np.uint8)
FACE = 165                                  # above this row are her green eyes: left alone
state = {}


def png(p): return cv.imencode('.png', p, [cv.IMWRITE_PNG_COMPRESSION, 1])[1].tobytes()


def start(key, table=None, gain=None): cv.setNumThreads(1); state.update(key=key, table=table, gain=gain)


def first(film):
    f = cv.imdecode(np.frombuffer(film, np.uint8), 1); c, a = greencut.cut(f, state['key'])
    return png(c), png(a), greencut.tone(c, a)


def lean(f): f = f.astype(np.int32); return f[..., 1] - np.maximum(f[..., 0], f[..., 2])


def gaps(x, a, film):
    """What is green in the film, also where it is dark, is backdrop: transparent, with the colours beside it below."""
    seed = ((lean(x) > 5) & (a > 0) & (film[..., 2] < .8 * film[..., 1])).astype(np.uint8); seed[:FACE] = 0
    can = ((lean(film) > 0) & (a > 0)).astype(np.uint8); can[:FACE] = 0; m = seed
    for _ in range(4): m = cv.dilate(m, K3) & can | seed
    n, label, stats, _ = cv.connectedComponentsWithStats(m, connectivity=8)
    m = np.isin(label, [k for k in range(1, n) if stats[k, 4] >= 20]).astype(np.uint8); tint = (seed > 0) & (m == 0); y = x.copy()
    if m.any():
        hole = cv.morphologyEx(((m > 0) | (a < 30)).astype(np.uint8), cv.MORPH_CLOSE, K3) * cv.dilate(m, K3); hole = ((hole | m) * (a > 0)).astype(np.float32)
        s = np.maximum(hole, cv.GaussianBlur(hole, (0, 0), .7)); solid = ((cv.dilate(m, K3) == 0) & (a > 200)).astype(np.float32)
        w = cv.GaussianBlur(solid, (0, 0), 2.5); fill = cv.GaussianBlur(x * solid[..., None], (0, 0), 2.5) / np.maximum(w, 1e-3)[..., None]
        k = (cv.dilate(m, K3) > 0) & (w > .01) & (lean(x) > -12); y[k] = fill[k].clip(0, 255)
        a = (a * (1 - s) + .5).astype(np.uint8); a[a < 10] = 0
    y[..., 1][tint] = np.maximum(y[..., 0], y[..., 2])[tint]
    return y, a


def second(job):
    film, c, a, i = job; film, c = (cv.imdecode(np.frombuffer(p, np.uint8), 1) for p in (film, c)); a = cv.imdecode(np.frombuffer(a, np.uint8), 0)
    c, a = degreen.clean(c, a, state['table'], state['key'], .25); c, a = gaps(c, a, film)
    c = np.clip(c * state['gain'][i] + .5, 0, 255).astype(np.uint8)
    return cv.imencode('.jpg', c, [cv.IMWRITE_JPEG_QUALITY, 97, cv.IMWRITE_JPEG_SAMPLING_FACTOR, cv.IMWRITE_JPEG_SAMPLING_FACTOR_444])[1].tobytes(), cv.imencode('.png', a, [cv.IMWRITE_PNG_COMPRESSION, 6])[1].tobytes()


def calm(path):
    d = open(path, 'rb').read(200 << 10 << 4); a, b = struct.unpack_from('<ii', d, 4)
    return cv.resize(cv.imdecode(np.frombuffer(d[12:12 + a], np.uint8), 1), (W, H)), cv.resize(cv.imdecode(np.frombuffer(d[12 + a:12 + a + b], np.uint8), 0), (W, H))


def box(a):
    a = a > 128; r = np.where(a.any(1))[0]; t, b = int(r[0]), int(r[-1])
    mid = [np.where(a[int(t + (b - t) * q)])[0] for q in (.12, .36, .4)]; return t, b, float(np.mean([(v[0] + v[-1]) / 2 for v in mid]))


def main():
    p = argparse.ArgumentParser(); p.add_argument('film'); p.add_argument('out'); p.add_argument('calm'); p.add_argument('--narrow', type=float, default=1); p.add_argument('--workers', type=int, default=5); p.add_argument('--check'); o = p.parse_args()
    films = greencut.read(o.film); assert films[0].shape == (H, W, 3), films[0].shape; key = greencut.backdrop(films); n = len(films); ref, refa = calm(o.calm)
    if o.narrow != 1:
        w = round(W * o.narrow / 2) * 2; x = (W - w) // 2
        for i, f in enumerate(films): g = np.empty_like(f); g[:] = key; g[:, x:x + w] = cv.resize(f, (w, H), interpolation=cv.INTER_AREA); films[i] = g
    films = [png(f) for f in films]
    with ProcessPoolExecutor(o.workers, initializer=start, initargs=(key,)) as pool: cuts = list(pool.map(first, films, chunksize=4))
    pairs = [(c, a) for c, a, _ in cuts]; table = degreen.learn(pairs, range(0, n, max(1, n // 40)))
    means = np.array([t for _, _, t in cuts]); width = 8.; k = np.exp(-.5 * (np.arange(-24, 25) / width) ** 2); k /= k.sum(); smooth = np.stack([np.convolve(np.pad(means[:, c], 24, mode='edge'), k, 'valid') for c in range(3)], 1)
    balance = smooth / smooth[:, 1:2]; gain = np.clip(balance[0] / balance, .97, 1.03) * np.clip(greencut.tone(ref, refa) / means[0], .92, 1.08)
    with ProcessPoolExecutor(o.workers, initializer=start, initargs=(key, table, gain)) as pool: done = list(pool.map(second, [(f, c, a, i) for i, (f, (c, a)) in enumerate(zip(films, pairs))], chunksize=4))
    with open(o.out, 'wb') as f:
        f.write(struct.pack('<i', n))
        for j, q in done: f.write(struct.pack('<ii', len(j), len(q))); f.write(j); f.write(q)
    print(f'{n} frames, colour gains BGR {gain.min(0).round(3).tolist()} .. {gain.max(0).round(3).tolist()}')
    t, b, m = box(cv.imdecode(np.frombuffer(done[0][1], np.uint8), 0)); T, B, M = box(refa); s = (B - T) / (b - t)
    print('against the picture of calm.az: X %.2f Y %.2f scale %.4f' % (M - s * m, T - s * t, s), '(put through the line of that clip in layout.txt)')
    if o.check:
        rows = []
        for shade in ((35, 30, 30), (245, 245, 245)):
            r = []
            for i in np.linspace(0, n - 1, 9).astype(int): c, a = (cv.imdecode(np.frombuffer(v, np.uint8), q) for v, q in zip(done[i], (1, 0))); r.append(greencut.over(c, a, np.array(shade))[:, 130:640])
            rows.append(np.hstack(r + [greencut.over(ref, refa, np.array(shade))[:, 130:640]]))
        cv.imwrite(o.check, cv.resize(np.vstack(rows), None, fx=.42, fy=.42, interpolation=cv.INTER_AREA))


if __name__ == '__main__': main()
