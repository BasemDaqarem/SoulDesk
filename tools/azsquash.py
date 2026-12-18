"""Writes an .az clip again with its colour pictures at a lower JPEG quality. Transparency is copied untouched.

    python azsquash.py in.az out.az [quality=92]

Prints how far the colours of the figure moved (PSNR over the pixels that are not fully transparent).
Needs numpy and opencv-python.
"""
import struct, sys
import cv2 as cv
import numpy as np


def main():
    source, target = sys.argv[1], sys.argv[2]
    quality = int(sys.argv[3]) if len(sys.argv) > 3 else 92
    before = after = 0; worst = 99.0; total = 0.0
    with open(source, 'rb') as f, open(target, 'wb') as o:
        count, = struct.unpack('<i', f.read(4)); o.write(struct.pack('<i', count))
        for i in range(count):
            a, b = struct.unpack('<ii', f.read(8)); jpg, png = f.read(a), f.read(b)
            colour = cv.imdecode(np.frombuffer(jpg, np.uint8), cv.IMREAD_COLOR)
            ok, small = cv.imencode('.jpg', colour, [cv.IMWRITE_JPEG_QUALITY, quality, cv.IMWRITE_JPEG_SAMPLING_FACTOR, cv.IMWRITE_JPEG_SAMPLING_FACTOR_444])
            assert ok
            if small.size >= a: small = np.frombuffer(jpg, np.uint8)        # already as small: kept as it is
            else:
                seen = cv.imdecode(np.frombuffer(png, np.uint8), cv.IMREAD_GRAYSCALE) > 0
                if seen.any():
                    error = (cv.imdecode(small, cv.IMREAD_COLOR).astype(np.float32) - colour)[seen]
                    psnr = 10 * np.log10(255 ** 2 / max(1e-9, float((error ** 2).mean()))); worst = min(worst, psnr); total += psnr
            o.write(struct.pack('<ii', small.size, b)); o.write(small.tobytes()); o.write(png)
            before += a; after += small.size
    print(f'{source}: {count} frames, colour {before >> 20} MB -> {after >> 20} MB, PSNR mean {total / max(1, count):.1f} dB, worst {worst:.1f} dB')


if __name__ == '__main__':
    main()
