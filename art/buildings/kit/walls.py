"""Walls with openings. Every wall face is a grid, so that the baked shadow has points to live in."""

import math
from dataclasses import dataclass, field

from mathutils import Vector

from . import joinery, palette as c


@dataclass
class Opening:
    """A hole in a wall. u is the distance of its center from the start of the wall."""

    u: float
    w: float
    h: float
    z: float = 0.0
    kind: str = "gap"  # gap, door, window or slit
    arch: bool = False
    style: dict = field(default_factory=dict)

    @property
    def low(self):
        return self.u - self.w / 2

    @property
    def high(self):
        return self.u + self.w / 2


def door(u, w=1.1, h=2.05, z=0.12, **style):
    return Opening(u, w, h, z, "door", style.pop("arch", False), style)


def window(u, w=0.8, h=0.95, z=1.25, **style):
    return Opening(u, w, h, z, "window", style.pop("arch", False), style)


def slit(u, w=0.3, h=0.7, z=2.3):
    return Opening(u, w, h, z, "slit")


def gap(u, w, h, z=0.0, arch=False):
    return Opening(u, w, h, z, "gap", arch)


def _breaks(low, high, fixed, step):
    marks = sorted({round(v, 4) for v in [low, high, *fixed] if low - 1e-6 <= v <= high + 1e-6})
    result = [marks[0]]
    for a, b in zip(marks, marks[1:]):
        pieces = max(1, round((b - a) / step))
        result += [a + (b - a) * i / pieces for i in range(1, pieces + 1)]
    return result


def _side(part, y, low, high, height, openings, bands, step, out, base=0.0):
    """One face of a wall in its own frame. bands is a list of (up to this height, color)."""
    fixed = [v for o in openings for v in (o.low, o.high)]
    us = _breaks(low, high, fixed, step)
    zs = _breaks(base, height, [v for o in openings for v in (o.z, o.z + o.h)] + [b[0] for b in bands], step)
    rng = part.rng
    bend = {}
    for i in range(len(us)):
        for j in range(len(zs)):
            free = 0 < i < len(us) - 1 and 0 < j < len(zs) - 1
            free = free and not any(o.low - 0.01 <= us[i] <= o.high + 0.01 for o in openings)
            bend[i, j] = rng.uniform(-0.01, 0.01) if free else 0.0
    for i in range(len(us) - 1):
        for j in range(len(zs) - 1):
            u, v = (us[i] + us[i + 1]) / 2, (zs[j] + zs[j + 1]) / 2
            if any(o.low < u < o.high and o.z < v < o.z + o.h for o in openings):
                continue
            color = part.pick(next((b[1] for b in bands if v < b[0]), bands[-1][1]), 0.022)
            quad = [(us[m], y + bend[m, n], zs[n]) for m, n in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]
            part.face(quad if out else quad[::-1], color)


def _reveal(part, o, thick, color):
    """The faces inside the hole: two sides, a sill and a top, or an arch."""
    a, b, low, high = o.low, o.high, o.z, o.z + o.h
    shade = part.pick(color, 0.02)
    if o.z > 0:
        with part.solid():  # it often meets the floor of the room
            part.face([(a, 0, low), (b, 0, low), (b, thick, low), (a, thick, low)], shade)
    part.face([(a, 0, low), (a, thick, low), (a, thick, high), (a, 0, high)], shade)
    part.face([(b, thick, low), (b, 0, low), (b, 0, high), (b, thick, high)], shade)
    if not o.arch:
        with part.solid():  # two walls can share a door
            part.face([(a, 0, high), (a, thick, high), (b, thick, high), (b, 0, high)], shade)
        return
    radius, steps = o.w / 2, 8
    rise = min(radius, o.h * 0.5)
    curve = [
        (o.u - math.cos(math.pi * i / steps) * radius, high - rise + math.sin(math.pi * i / steps) * rise * 0.995)
        for i in range(steps + 1)
    ]
    for i, (p, q) in enumerate(zip(curve, curve[1:])):
        corner = (a, high) if i < steps // 2 else (b, high)
        part.face([(p[0], 0, p[1]), (q[0], 0, q[1]), (corner[0], 0, corner[1])], shade)
        part.face([(q[0], thick, q[1]), (p[0], thick, p[1]), (corner[0], thick, corner[1])], shade)
        part.face([(p[0], 0, p[1]), (p[0], thick, p[1]), (q[0], thick, q[1]), (q[0], 0, q[1])], shade)
    top = curve[steps // 2]
    for y, flip in ((0, 1), (thick, -1)):
        part.face([(a, y, high), (top[0], y, top[1]), (b, y, high)][::flip], shade)


def _dress(part, o, thick):
    if o.kind == "door":
        joinery.door(part, o, thick, **o.style)
    elif o.kind == "window":
        joinery.window(part, o, thick, **o.style)
        middle = part.frame @ Vector((o.u, thick * 0.75, o.z + o.h / 2))
        part.windows.append((middle, part.frame.to_3x3() @ Vector((0, -1, 0)), o.w, o.h))
    elif o.kind == "slit":
        joinery.slit(part, o, thick)


def enclosure(part, corners, height, openings, outside, inside, thick=0.3, step=1.1, cut=c.CUT):
    """Outer walls around a room. corners turn left, seen from above. openings has a list for each side."""
    count = len(corners)
    for i in range(count):
        a, b, before, after = corners[i], corners[(i + 1) % count], corners[i - 1], corners[(i + 2) % count]
        length = math.dist(a, b)
        start, end = _miter(before, a, b) * thick, _miter(a, b, after) * thick
        holes = openings[i] if i < len(openings) else []
        with part.along(a, b):
            _side(part, 0, 0, length, height, holes, outside, step, True)
            with part.indoors():
                _side(part, thick, start, length - end, height, holes, inside, step * 1.3, False)
                shade = part.pick(cut, 0.03)
                part.face([(0, 0, height), (length, 0, height), (length - end, thick, height), (start, thick, height)], shade)
            for o in holes:
                _reveal(part, o, thick, outside[-1][1])
                _dress(part, o, thick)


def _miter(a, b, c_):
    """How far the inner face starts from the corner b, for a wall one metre thick."""
    one = math.atan2(b[1] - a[1], b[0] - a[0])
    two = math.atan2(c_[1] - b[1], c_[0] - b[0])
    return math.tan((two - one + math.pi) % math.tau / 2 - math.pi / 2)


def partition(part, a, b, height, openings, bands, thick=0.18, step=1.3, cut=c.CUT):
    """A thin wall between two rooms. Its ends hide inside other walls."""
    length = math.dist(a, b)
    with part.along(a, b), part.placed(0, -thick / 2, 0), part.indoors():
        _side(part, 0, 0, length, height, openings, bands, step, True)
        _side(part, thick, 0, length, height, openings, bands, step, False)
        shade = part.pick(cut, 0.03)
        with part.solid():  # it meets the top of the outer walls
            part.face([(0, 0, height), (length, 0, height), (length, thick, height), (0, thick, height)], shade)
        for x, flip in ((0, 1), (length, -1)):
            part.face([(x, thick, 0), (x, 0, 0), (x, 0, height), (x, thick, height)][::flip], part.pick(bands[-1][1]))
        for o in openings:
            _reveal(part, o, thick, bands[-1][1])
            _dress(part, o, thick)


def rectangle(x0, y0, x1, y1):
    """The corners for `enclosure`. The sides come in this order: front, right, back, left."""
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def plinth(part, corners, height=0.28, out=0.09, stone=0.95, color=None, skip=()):
    """A foot of uneven stones around the walls. skip holds (side, from, to) for the doors."""
    for i in range(len(corners)):
        a, b = corners[i], corners[(i + 1) % len(corners)]
        length = math.dist(a, b)
        count = max(2, round(length / stone))
        marks = [length * (n + (part.rng.uniform(-0.18, 0.18) if 0 < n < count else 0)) / count for n in range(count + 1)]
        marks[0], marks[-1] = marks[0] - out, marks[-1] + out
        with part.along(a, b):
            for low, high in zip(marks, marks[1:]):
                for side, start, stop in skip:
                    if side == i and high > start and low < stop:
                        low, high = (low, start) if start - low > high - stop else (stop, high)
                if high - low < 0.12:
                    continue
                tall = height * part.rng.uniform(0.85, 1.12)
                deep = out + part.rng.uniform(-0.015, 0.02)
                _block(part, low + 0.008, high - 0.008, deep, tall, color or c.STONE)


def _block(part, low, high, out, tall, color):
    """A stone against a wall: only the faces that show."""
    shade, cut = part.pick(color), min(0.05, tall * 0.3)
    front = [(low, -out, 0), (high, -out, 0), (high, -out, tall - cut), (low, -out, tall - cut)]
    slope = [(low, -out, tall - cut), (high, -out, tall - cut), (high - cut * 0.4, -out + cut, tall), (low + cut * 0.4, -out + cut, tall)]
    roof = [slope[3], slope[2], (high - cut * 0.4, 0.02, tall), (low + cut * 0.4, 0.02, tall)]
    left = [(low, 0.02, 0), (low, -out, 0), (low, -out, tall - cut), slope[3], roof[3]]
    right = [(high, -out, 0), (high, 0.02, 0), roof[2], slope[2], (high, -out, tall - cut)]
    with part.solid():
        for points in (front, slope, roof, left, right):
            part.face(points, shade)


def bricks(part, a, b, u, z, rows=4, wide=3, out=0.022, color=None):
    """Bricks that show where the plaster fell off."""
    with part.along(a, b):
        for row in range(rows):
            count = max(1, wide - abs(row - rows // 2) + part.rng.randint(-1, 0))
            shift = part.rng.uniform(-0.1, 0.1) + (0.14 if row % 2 else 0)
            for i in range(count):
                x = u + shift + (i - count / 2) * 0.29
                part.box(x, 0.02, z + row * 0.125, 0.27, 0.04 + out * 2, 0.11, color or c.BRICK, bevel=0.0)


def quoins(part, corners, height, which, color=None, size=0.42, out=0.035, rise=0.36, base=0.25, bevel=0.024):
    """Strong stones or bricks on the corners. The long side changes at each row."""
    for i in which:
        x, y = corners[i]
        before, after = corners[i - 1], corners[(i + 1) % len(corners)]
        one, two = math.dist(before, (x, y)), math.dist(after, (x, y))
        da = ((before[0] - x) / one, (before[1] - y) / one)
        db = ((after[0] - x) / two, (after[1] - y) / two)
        count = round((height - base) / rise)
        for row in range(count):
            long, short = (size, size * 0.6) if row % 2 else (size * 0.6, size)
            cx = x + da[0] * (long / 2 - out) + db[0] * (short / 2 - out)
            cy = y + da[1] * (long / 2 - out) + db[1] * (short / 2 - out)
            sx, sy = abs(da[0]) * long + abs(db[0]) * short, abs(da[1]) * long + abs(db[1]) * short
            tall = (height - base) / count
            part.box(cx, cy, base + row * tall, sx, sy, tall - 0.012, color or c.STONE, bevel=bevel)
