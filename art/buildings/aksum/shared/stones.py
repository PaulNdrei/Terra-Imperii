"""The stones under the sky: plain standing stones, their base plates, and the throne of a victory with its texts."""

import math

from . import palette as p


def stela(part, x, y, z, h, w=0.8, d=0.45, turn=0.0, lean=0.0, smooth=True, bands=0, sign=False, color=None):
    """A standing stone with a round head. The smooth one is cut, and the rough one keeps the form of its rock.

    bands is the number of low rows of round beam ends, and sign puts a disc and a crescent on it. Both look to -y.
    """
    r, shade = part.rng, part.pick(color or p.GRAY, 0.02)
    marks = [(0.0, 1.0), (0.3, 0.95), (0.62, 0.9), (0.84, 0.84), (0.92, 0.7), (0.97, 0.46), (1.0, 0.16)]
    rough = 0.0 if smooth else 0.06
    with part.placed(x, y, z, turn=turn, roll=lean):
        rings = []
        for t, k in marks:
            a, b = w / 2 * k, d / 2 * (0.75 + 0.25 * k)
            soft = 0.12 if smooth else 0.25
            ring = [(-a + a * soft, -b), (a - a * soft, -b), (a, -b + b * soft), (a, b - b * soft), (a - a * soft, b), (-a + a * soft, b), (-a, b - b * soft), (-a, -b + b * soft)]
            rings.append([(u + r.uniform(-rough, rough), v + r.uniform(-rough, rough), h * t + (r.uniform(-rough, rough) if t else 0)) for u, v in ring])
        part.loft(rings, lambda _r, _s: part.pick(shade, 0.018 if smooth else 0.05), smooth=False, bottom=True)
        for n in range(bands):
            up = h * (0.24 + 0.2 * n)
            wide, front = w * (1 - 0.055 * (0.24 + 0.2 * n) / 0.3), d / 2 * (1 - 0.012 * (0.24 + 0.2 * n) / 0.3)
            part.box(0, -front + 0.02, up - 0.13, wide * 0.98, 0.09, 0.05, p.GRAY[2], bevel=0.0, bottom=True)
            part.box(0, -front + 0.02, up + 0.09, wide * 0.98, 0.09, 0.05, p.GRAY[2], bevel=0.0, bottom=True)
            for k in range(4):  # copies of beam ends, round as on the famous ones
                u = (k - 1.5) * wide * 0.23
                part.rod((u, -front + 0.04, up), (u, -front - 0.055, up), 0.065, p.GRAY[2], sides=8)
        if sign:
            _sign(part, h * 0.77, d / 2 * 0.965, w * 0.27)


def _sign(part, z, front, size):
    """The disc over the crescent, the old sign of the kings."""
    part.rod((0, -front + 0.05, z + size * 0.55), (0, -front - 0.05, z + size * 0.55), size * 0.5, p.GOLD, sides=12)
    shade, inner, outer = part.pick(p.GOLD), [], []
    for k in range(9):
        a = math.radians(-172 + 164 * k / 8)
        thin = 0.38 * math.sin(math.pi * k / 8)
        outer.append((math.cos(a) * size, z + size * 0.42 + math.sin(a) * size))
        inner.append((math.cos(a) * size * (0.99 - thin), z + size * 0.42 + math.sin(a) * size * (0.99 - thin)))
    with part.solid():
        for k in range(8):
            q = [outer[k], outer[k + 1], inner[k + 1], inner[k]]
            part.face([(u, -front - 0.045, v) for u, v in q], shade)
            for i, j in ((0, 1), (2, 3)):
                part.face([(q[i][0], -front - 0.045, q[i][1]), (q[i][0], -front + 0.05, q[i][1]), (q[j][0], -front + 0.05, q[j][1]), (q[j][0], -front - 0.045, q[j][1])], tuple(v * 0.8 for v in shade))


def plate(part, x, y, z, w=1.5, d=1.2, cups=2, turn=0.0, high=0.16):
    """The flat stone at the foot of a stela. The round hollows hold the gifts for the dead."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, w, d, high, p.PALE_GRAY, bevel=0.03)
        for k in range(cups):
            u = (k - (cups - 1) / 2) * 0.42
            part.lathe(u, -d * 0.3, high - 0.01, [(0.17, 0), (0.165, 0.035), (0.12, 0.035), (0.1, 0.015)], p.GRAY, sides=10, smooth=False, top=False)
            part.lathe(u, -d * 0.3, high, [(0.11, 0.008), (0.02, 0.012)], p.CLAY[1] if k % 2 else p.GRAIN[0], sides=10)


def throne(part, x, y, z, turn=0.0):
    """The seat of a victory, with side stones and a high back full of texts. Nobody sits on it: it is for a god."""
    with part.placed(x, y, z, turn=turn):
        for k, (w, d, h) in enumerate(((2.7, 2.3, 0.24), (2.2, 1.86, 0.24))):
            part.box(0, 0, k * 0.238, w, d, h, p.GRAY if k else p.PALE_GRAY, bevel=0.03)
        part.box(0, 0.06, 0.475, 1.2, 0.95, 0.46, p.PALE_GRAY, bevel=0.03)
        for s in (-1, 1):
            part.box(s * 0.68, 0.06, 0.475, 0.18, 1.05, 0.86, p.GRAY, bevel=0.03)
        part.box(0, 0.62, 0.475, 1.56, 0.2, 1.75, p.GRAY, bevel=0.04)
        text(part, 0, 0.512, 1.12, 1.24, 0.95, 6)
        for s in (-1, 1):  # the four posts carry the canopy
            for t in (-1, 1):
                part.box(s * 0.98, t * 0.79, 0.475, 0.2, 0.2, 1.75, p.PALE_GRAY, bevel=0.03)
        part.box(0, 0.0, 0.935, 0.86, 0.6, 0.07, p.RED, bevel=0.024)


def text(part, x, y, z, w, h, lines, color=p.SLATE[2]):
    """Rows of cut signs on a stone that looks to -y. (x, z) is the middle of the lowest row."""
    for n in range(lines):
        at, up = -w / 2, z + h * n / lines
        while at < w / 2 - 0.08:
            wide = min(part.rng.uniform(0.07, 0.24), w / 2 - at)
            with part.solid():
                part.face([(x + at, y - 0.007, up), (x + at + wide, y - 0.007, up), (x + at + wide, y - 0.007, up + h / lines * 0.52), (x + at, y - 0.007, up + h / lines * 0.52)], color)
            at += wide + 0.05


def slab(part, x, y, z, w=1.2, h=1.9, d=0.24, turn=0.0, lines=7):
    """A stone with a royal text. It stands in a socket."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, w + 0.36, d + 0.4, 0.2, p.GRAY, bevel=0.03)
        part.box(0, 0, 0.19, w, d, h - 0.19, p.PALE_GRAY, bevel=0.04)
        text(part, 0, -d / 2, 0.55, w - 0.2, h - 0.75, lines)
