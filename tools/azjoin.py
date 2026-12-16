"""Joins .az clips end to end, without encoding their frames again.

    python azjoin.py out.az first.az second.az [...]
"""
import struct, sys


def main():
    target, sources = sys.argv[1], sys.argv[2:]
    frames = []
    for source in sources:
        with open(source, 'rb') as f:
            count, = struct.unpack('<i', f.read(4))
            for _ in range(count):
                a, b = struct.unpack('<ii', f.read(8))
                frames.append((a, b, f.read(a + b)))
            print(f'{source}: {count} frames')
    with open(target, 'wb') as f:
        f.write(struct.pack('<i', len(frames)))
        for a, b, data in frames:
            f.write(struct.pack('<ii', a, b)); f.write(data)
    print(f'{target}: {len(frames)} frames')


if __name__ == '__main__':
    main()
