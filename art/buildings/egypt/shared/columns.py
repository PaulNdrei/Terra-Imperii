"""Painted columns in the form of plants, painted signs, and the sun with wings."""

import math

from . import palette as e


def papyrus(part, x, y, z, h=2.6, r=0.17, stalk=e.GREEN, open_top=False, sides=10, base=e.LIMESTONE):
    """A bundle of papyrus stalks. Its head is a closed bud, or an open flower with open_top."""
    part.lathe(x, y, z, [(r * 1.55, 0), (r * 1.5, 0.1), (r * 1.3, 0.13)], base, sides=sides, smooth=False)
    pale = tuple(min(1, v * 1.16 + 0.05) for v in stalk)
    head = r * (2.5 if open_top else 3.1)
    neck = h - head - r * 0.7
    tones = [part.pick(stalk, 0.02), part.pick(pale, 0.02)]
    band = [e.YELLOW, e.BLUE, e.RED]
    # The stalks swell over the base, as in the real plant, and five bands tie them under the head.
    body = [(r * 0.86, 0.13), (r * 1.08, 0.13 + r * 1.6), (r * 0.82, neck - r * 0.9)]
    part.lathe(x, y, z, body, lambda _r, s: tones[s % 2], sides=sides, top=False)
    ties = [(r * 0.86, neck - r * 0.9), (r * 0.86, neck - r * 0.6), (r * 0.86, neck - r * 0.3), (r * 0.86, neck)]
    part.lathe(x, y, z, ties, lambda i, _s: band[i % 3], sides=sides, top=False, smooth=False)
    if open_top:
        shape = [(r * 0.8, neck), (r * 0.95, neck + head * 0.4), (r * 1.35, neck + head * 0.8), (r * 1.95, neck + head)]
        paint = [e.GREEN, e.YELLOW, e.BLUE, e.YELLOW]
        part.lathe(x, y, z, shape, lambda i, s: paint[s % 4] if i else e.GREEN, sides=sides + 2)
    else:
        shape = [(r * 0.84, neck), (r * 1.28, neck + head * 0.28), (r * 1.2, neck + head * 0.6), (r * 0.86, neck + head)]
        paint = [e.GREEN, e.WHITE, e.BLUE, e.WHITE]
        part.lathe(x, y, z, shape, lambda i, s: paint[s % 4] if i == 0 else tones[s % 2], sides=sides)
    part.box(x, y, z + neck + head - 0.01, r * 1.9, r * 1.9, r * 0.7 + 0.01, e.LIME, bevel=0.0, bottom=True)


def palm_column(part, x, y, z, h=2.6, r=0.17, color=e.RED, sides=8):
    """A smooth column whose head is a ring of palm leaves."""
    part.lathe(x, y, z, [(r * 1.5, 0), (r * 1.45, 0.1)], e.LIMESTONE, sides=sides, smooth=False)
    head = r * 3.0
    neck = h - head - r * 0.5
    part.lathe(x, y, z, [(r, 0.1), (r * 0.84, neck - r)], part.pick(color, 0.02), sides=sides, top=False)
    band = [e.YELLOW, e.BLUE, e.YELLOW]
    part.lathe(x, y, z, [(r * 0.89, neck - r), (r * 0.89, neck - r * 0.66), (r * 0.89, neck - r * 0.33), (r * 0.89, neck)], lambda i, _s: band[i % 3], sides=sides, top=False, smooth=False)
    paint = [e.GREEN, tuple(v * 0.84 for v in e.GREEN)]
    part.lathe(x, y, z, [(r * 0.8, neck), (r * 0.98, neck + head * 0.45), (r * 1.3, neck + head * 0.85), (r * 1.62, neck + head)], lambda _i, s: paint[s % 2], sides=sides * 2, smooth=False)
    part.box(x, y, z + neck + head - 0.01, r * 1.9, r * 1.9, r * 0.5 + 0.01, e.LIME, bevel=0.0, bottom=True)


# --- painted signs -------------------------------------------------------------------------------------


PAINT = 0.014  # metres: paint lies so far in front of its wall, so that the two never flicker


def sign(part, kind, x, z, size, color, y=0.0):
    """One large painted sign, drawn in the frame of the wall: -y looks out. x and z are its lower middle."""
    s, shade = size, part.pick(color, 0.02)

    def bar(cx, cz, w, h):
        plate(part, [(cx - w / 2, cz), (cx + w / 2, cz), (cx + w / 2, cz + h), (cx - w / 2, cz + h)], x, y, z, s, shade)

    if kind == "ankh":
        bar(0, 0, 0.13, 0.43)
        bar(0, 0.43, 0.56, 0.12)
        _ring(part, x, y, z + 0.75 * s, 0.13 * s, 0.24 * s, shade)
    elif kind == "sun":
        disc(part, x, y, z + 0.5 * s, 0.34 * s, shade)
    elif kind == "water":
        for row in range(3):
            points = [(-0.45 + 0.18 * i, 0.18 + row * 0.27 + (0.1 if i % 2 else 0)) for i in range(6)]
            for a, b in zip(points, points[1:]):
                plate(part, [a, b, (b[0], b[1] + 0.1), (a[0], a[1] + 0.1)], x, y, z, s, shade)
    elif kind == "reed":
        bar(0.0, 0, 0.09, 0.95)
        plate(part, [(0.045, 0.35), (0.3, 0.55), (0.26, 0.9), (0.045, 0.95)], x, y, z, s, shade)
    elif kind == "pillar":  # the djed
        bar(0, 0, 0.42, 0.12)
        bar(0, 0.12, 0.2, 0.43)
        for row in range(3):
            bar(0, 0.55 + row * 0.15, 0.5, 0.08)
            bar(0, 0.63 + row * 0.15, 0.2, 0.07)
    elif kind == "bird":
        for points in ([(-0.42, 0.35), (-0.05, 0.22), (0.2, 0.42), (0.02, 0.7)], [(0.2, 0.42), (0.22, 0.72), (0.02, 0.85), (0.02, 0.7)], [(0.22, 0.72), (0.42, 0.74), (0.2, 0.92), (0.02, 0.85)]):
            plate(part, points, x, y, z, s, shade)
        bar(0.02, 0.06, 0.07, 0.2)
        bar(0.08, 0, 0.24, 0.06)
    elif kind == "eye":
        plate(part, [(-0.5, 0.5), (0, 0.3), (0.5, 0.5), (0, 0.72)], x, y, z, s, shade)
        disc(part, x, y - 0.007, z + 0.51 * s, 0.13 * s, e.WHITE, 8)
        bar(-0.05, 0.05, 0.08, 0.26)
    else:  # bread
        plate(part, [(-0.4, 0.2), (0.4, 0.2), (0.3, 0.5), (0, 0.62), (-0.3, 0.5)], x, y, z, s, shade)


def plate(part, points, x, y, z, s, color):
    """A flat form of paint. Its points turn left, seen from the front, and it has no hollow side."""
    with part.solid():
        part.face([(x + px * s, y - PAINT, z + pz * s) for px, pz in points], color)


def disc(part, x, y, z, r, color, sides=12):
    plate(part, [(math.cos(math.tau * i / sides), math.sin(math.tau * i / sides)) for i in range(sides)], x, y, z, r, color)


def _ring(part, x, y, z, inner, outer, color, sides=8):
    for i in range(sides):
        a, b = math.tau * i / sides, math.tau * (i + 1) / sides
        plate(part, [(math.cos(t) * r * 0.85, math.sin(t) * r) for t, r in ((a, inner), (a, outer), (b, outer), (b, inner))], x, y, z, 1, color)


SIGNS = ("bird", "reed", "ankh", "water", "sun", "pillar", "eye", "bread")
TONES = (e.BLUE, e.RED, e.GREEN, e.DEEP_BLUE, e.RED, e.BLUE, e.GREEN, e.YELLOW)


def text(part, x0, x1, z, size, first=0, y=0.0, down=False, count=None):
    """A row of signs from x0 to x1, or a column that goes down from z."""
    n = count or max(1, round((x1 - x0) / (size * 1.15)))
    for i in range(n):
        k = (first + i * 3) % len(SIGNS)
        if down:
            sign(part, SIGNS[k], (x0 + x1) / 2, z - (i + 1) * size * 1.2, size, TONES[k], y)
        else:
            sign(part, SIGNS[k], x0 + (x1 - x0) * (i + 0.5) / n, z, size, TONES[k], y)


def winged_sun(part, x, y, z, wide=2.2, size=0.24):
    """The sun with two wings of three rows of feathers. It looks to -y."""
    disc(part, x, y - 0.007, z, size, e.RED, 12)
    disc(part, x, y - 0.014, z, size * 0.66, e.GOLD, 12)
    rows = [(0.55, e.BLUE), (0.0, e.GREEN), (-0.5, e.RED)]
    half = wide / 2
    for side in (-1, 1):
        for n, (level, color) in enumerate(rows):
            tip = half * (1.0 - n * 0.16)
            top0, low0 = z + size * (level + 0.5), z + size * (level - 0.02)
            points = [(x + side * size * 0.8, low0), (x + side * tip * 0.96, low0 + size * 0.34), (x + side * tip, top0 + size * 0.2), (x + side * size * 0.8, top0)]
            plate(part, points[::side], 0, y, 0, 1, part.pick(color, 0.02))
