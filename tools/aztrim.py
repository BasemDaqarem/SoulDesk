"""Keeps a range of frames of an .az clip, without encoding them again.

    python aztrim.py in.az out.az first last        (last is included)
"""
import struct, sys


def main():
    source, target, first, last = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    kept = []
    with open(source, 'rb') as f:
        count, = struct.unpack('<i', f.read(4))
        for i in range(count):
            a, b = struct.unpack('<ii', f.read(8))
            data = f.read(a + b)
            if first <= i <= last: kept.append((a, b, data))
    with open(target, 'wb') as f:
        f.write(struct.pack('<i', len(kept)))
        for a, b, data in kept:
            f.write(struct.pack('<ii', a, b)); f.write(data)
    print(f'{count} frames -> {len(kept)} ({first}..{last})')


if __name__ == '__main__':
    main()
