#!/usr/bin/env python3
"""Arte original de Cobre para el icono y la pantalla de carga.

python3 scripts/art/make_release_art.py [directorio_de_salida]
Genera icon-1024.png y launch-screen.png en Assets/SquashClash/Art/Release si no se indica otra carpeta.
PNG RGB de 8 bits, sin transparencia ni recorte. Utiliza solo la biblioteca estándar de Python 3.
Una misma versión de Python y zlib produce los mismos bytes y el mismo SHA-256.
"""
import hashlib
import math
import struct
import sys
import zlib
from pathlib import Path

INK = (33, 28, 38)
NIGHT = (24, 19, 32)
CLAY = (180, 63, 45)
CORAL = (255, 123, 86)
CHALK = (255, 243, 220)
CITRON = (234, 250, 82)


def clamp01(v):
    return 0.0 if v < 0 else 1.0 if v > 1 else v


def mix(a, b, t):
    return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t)


class Canvas:
    def __init__(self, width, height):
        self.w, self.h = width, height
        self.rows = [bytearray(3 * width) for _ in range(height)]

    def vertical_gradient(self, top, bottom):
        for y in range(self.h):
            c = mix(top, bottom, y / (self.h - 1))
            self.rows[y][:] = bytes((int(c[0] + .5), int(c[1] + .5), int(c[2] + .5))) * self.w

    def paint(self, box, cover, color):
        """Blend `color` (tuple or f(x, y)) where cover(x, y) in 0..1, inside the pixel box (x0, y0, x1, y1)."""
        x0, y0 = max(0, int(math.floor(box[0]))), max(0, int(math.floor(box[1])))
        x1, y1 = min(self.w, int(math.ceil(box[2]))), min(self.h, int(math.ceil(box[3])))
        constant = not callable(color)
        for y in range(y0, y1):
            row, py = self.rows[y], y + .5
            for x in range(x0, x1):
                a = cover(x + .5, py)
                if a <= 0:
                    continue
                c = color if constant else color(x + .5, py)
                i = 3 * x
                if a >= 1:
                    row[i], row[i + 1], row[i + 2] = int(c[0] + .5), int(c[1] + .5), int(c[2] + .5)
                else:
                    row[i] = int(row[i] + (c[0] - row[i]) * a + .5)
                    row[i + 1] = int(row[i + 1] + (c[1] - row[i + 1]) * a + .5)
                    row[i + 2] = int(row[i + 2] + (c[2] - row[i + 2]) * a + .5)

    def png(self):
        raw = b''.join(b'\x00' + bytes(row) for row in self.rows)

        def chunk(kind, data):
            return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data) & 0xffffffff)
        header = struct.pack('>IIBBBBB', self.w, self.h, 8, 2, 0, 0, 0)  # 8-bit RGB: no alpha channel
        return b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', header) + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b'')


def disc(cx, cy, radius):
    return lambda x, y: clamp01(.5 - (math.hypot(x - cx, y - cy) - radius))


def band(y0, y1):
    return lambda x, y: clamp01(y - y0 + .5) * clamp01(y1 - y + .5)


def emblem(canvas, extent):
    """An Andean sunset crossed by a rising drive. The wordmark lives in the game only."""
    scale = extent / 1024
    left, top = (canvas.w - extent) / 2, (canvas.h - extent) / 2

    def point(x, y):
        return left + x * scale, top + y * scale

    def dot(x, y, radius, color):
        cx, cy = point(x, y)
        r = radius * scale
        canvas.paint((cx-r-1, cy-r-1, cx+r+1, cy+r+1), disc(cx, cy, r), color)

    def streak(a, b, start, end, color):
        ax, ay = point(*a)
        bx, by = point(*b)
        dx, dy = bx-ax, by-ay
        length2 = dx*dx + dy*dy

        def cover(x, y):
            t = clamp01(((x-ax)*dx + (y-ay)*dy) / length2)
            distance = math.hypot(x-ax-dx*t, y-ay-dy*t)
            return clamp01(.5 + (start + (end-start)*t) * scale - distance)

        r = max(start, end) * scale + 1
        canvas.paint((min(ax,bx)-r, min(ay,by)-r, max(ax,bx)+r, max(ay,by)+r), cover, color)

    # Broken rays. The service lines at the foot of the sun leave plenty of contrast
    # for the ink outline of the ball even when the icon is reduced to 40 pixels.
    for i in range(24):
        if i in (9, 10, 19, 20, 21, 22, 23):  # Clearance for the ball and the outgoing streak.
            continue
        angle = math.pi * i / 12
        dx, dy = math.cos(angle), math.sin(angle)
        length = 432 if i % 3 else 457
        streak((496 + dx * 394, 530 + dy * 394), (496 + dx * length, 530 + dy * length),
               11, 11, CORAL if i % 3 == 0 else CLAY)
    dot(496, 530, 350, lambda x, y: mix(CORAL, CLAY, clamp01((y - top) / extent - .2)))
    solar_disk = disc(*point(496, 530), 351 * scale)
    for i in range(5):
        y0 = top + scale * (483 + i * 80)
        y1 = y0 + scale * (15 + i * 6)
        cut = band(y0, y1)
        canvas.paint((left + 120*scale, y0-1, left + 880*scale, y1+1),
                     lambda x, y: cut(x, y) * solar_disk(x, y), INK)

    # Two tapers beyond the bounce and a third glint of chalk under the impact.
    cx, cy = 685, 334
    streak((119, 807), (cx, cy), 9, 174, INK)
    streak((119, 807), (cx, cy), 4, 132, CITRON)
    streak((166, 588), (590, 303), 3, 48, INK)
    streak((190, 579), (570, 319), 2, 25, CHALK)
    streak((423, 785), (746, 404), 6, 59, INK)
    streak((450, 766), (736, 420), 2, 22, CHALK)
    dot(cx, cy, 221, INK)
    dot(cx, cy, 190, CITRON)
    dot(cx+12, cy-51, 34, INK)
    dot(cx+93, cy+30, 34, INK)


def icon():
    canvas = Canvas(1024, 1024)
    canvas.vertical_gradient(INK, INK)
    emblem(canvas, 1024)
    return canvas


def launch_screen():
    canvas = Canvas(1290, 2796)
    canvas.vertical_gradient(NIGHT, INK)
    emblem(canvas, 752)
    return canvas


def main():
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[2] / 'Assets/SquashClash/Art/Release'
    out.mkdir(parents=True, exist_ok=True)
    for name, build in (('icon-1024.png', icon), ('launch-screen.png', launch_screen)):
        canvas = build()
        data = canvas.png()
        (out / name).write_bytes(data)
        print(f'{name} {canvas.w}x{canvas.h} RGB8 {len(data)} bytes sha256={hashlib.sha256(data).hexdigest()}')


if __name__ == '__main__':
    main()
