"""Walls of mud brick with openings. The outer face leans in, the corners are round, and the inner face is upright."""

import math
from dataclasses import dataclass, field

from mathutils import Vector

from . import palette as e
from .outline import arc, corner

LEAN = 0.04  # metres to the inside for each metre of height
THICK = 0.36
RADIUS = 0.2


@dataclass
class Hole:
    """A hole in a wall. u is the distance of its middle from the start of the wall."""

    u: float
    w: float
    h: float
    z: float = 0.0
    kind: str = "gap"  # gap, door or window
    style: dict = field(default_factory=dict)

    @property
    def low(self):
        return self.u - self.w / 2

    @property
    def high(self):
        return self.u + self.w / 2


def door(u, w=1.1, h=2.05, z=0.1, **style):
    return Hole(u, w, h, z, "door", style)


def window(u, w=0.6, h=0.5, z=1.95, **style):
    """High and small: it lets the hot air out and keeps the sun away."""
    return Hole(u, w, h, z, "window", style)


def gap(u, w, h, z=0.0):
    return Hole(u, w, h, z)


def _breaks(low, high, fixed, step):
    marks = sorted({round(v, 4) for v in [low, high, *fixed] if low - 1e-6 <= v <= high + 1e-6})
    result = [marks[0]]
    for a, b in zip(marks, marks[1:]):
        count = max(1, round((b - a) / step))
        result += [a + (b - a) * i / count for i in range(1, count + 1)]
    return result


def _side(part, low, high, height, holes, bands, step, place, out):
    """One face as a grid. place(u, z) gives the point, so the face can lean."""
    us = _breaks(low, high, [v for o in holes for v in (o.low, o.high)], step)
    zs = _breaks(0, height, [v for o in holes for v in (o.z, o.z + o.h)] + [b[0] for b in bands], step)
    for a, b in zip(us, us[1:]):
        for c, d in zip(zs, zs[1:]):
            u, v = (a + b) / 2, (c + d) / 2
            if any(o.low < u < o.high and o.z < v < o.z + o.h for o in holes):
                continue
            color = part.pick(next((band[1] for band in bands if v < band[0]), bands[-1][1]), 0.022)
            quad = [place(a, c), place(b, c), place(b, d), place(a, d)]
            part.face(quad if out else quad[::-1], color)


def enclosure(part, corners, height, holes, outside, inside, thick=THICK, lean=LEAN, step=1.1, radius=RADIUS, cut=e.CUT):
    """Outer walls around a room. corners turn left, seen from above. holes has a list for each side."""
    count = len(corners)
    for i in range(count):
        a, b = Vector(corners[i]), Vector(corners[(i + 1) % count])
        length = (b - a).length
        own = holes[i] if i < len(holes) else []
        with part.along(a, b):
            back = part.frame.inverted()
            start, end = [back @ Vector((*corner(corners, n % count, 1.0), 0)) for n in (i, i + 1)]
            left, right = start.x, length - end.x  # how far the ends move for each metre to the inside

            def outer(u, z, left=left, right=right, length=length):
                u += left * lean * z if u < radius + 0.001 else -right * lean * z if u > length - radius - 0.001 else 0
                return (u, lean * z, z)

            _side(part, radius, length - radius, height, own, outside, step, outer, True)
            with part.indoors():
                _side(part, left * thick, length - right * thick, height, own, inside, step * 1.3, lambda u, z: (u, thick, z), False)
                shade, top = part.pick(cut, 0.03), lean * height
                part.face([outer(radius, height), outer(length - radius, height), (length - right * thick, thick, height), (left * thick, thick, height)], shade)
            for hole in own:
                reveal(part, hole, thick, outside[-1][1], lean)
                dress(part, hole, thick, lean)
        _corner(part, corners, i, height, outside, step, radius, lean)
        with part.indoors():
            inner = (*corner(corners, i, thick), height)
            tips = [(*p, height) for p, _ in arc(corners, i, top, radius)]
            for p, q in zip(tips, tips[1:]):
                part.face([p, q, inner], shade)


def _corner(part, corners, i, height, bands, step, radius, lean):
    zs = _breaks(0, height, [b[0] for b in bands], step)
    for low, high in zip(zs, zs[1:]):
        color = part.pick(next((b[1] for b in bands if (low + high) / 2 < b[0]), bands[-1][1]), 0.022)
        one, two = arc(corners, i, lean * low, radius), arc(corners, i, lean * high, radius)
        for k in range(len(one) - 1):
            points = [(*one[k][0], low), (*one[k + 1][0], low), (*two[k + 1][0], high), (*two[k][0], high)]
            normals = [Vector((*way, lean)) for way in (one[k][1], one[k + 1][1], two[k + 1][1], two[k][1])]
            part.face(points, color, normals)


def reveal(part, o, thick, color, lean=0.0):
    """The faces inside the hole."""
    a, b, low, high = o.low, o.high, o.z, o.z + o.h
    y0, y1 = lean * low, lean * high
    shade = part.pick(color, 0.02)
    if low > 0:
        with part.solid():
            part.face([(a, y0, low), (b, y0, low), (b, thick, low), (a, thick, low)], shade)
    part.face([(a, y0, low), (a, thick, low), (a, thick, high), (a, y1, high)], shade)
    part.face([(b, thick, low), (b, y0, low), (b, y1, high), (b, thick, high)], shade)
    with part.solid():
        part.face([(a, y1, high), (a, thick, high), (b, thick, high), (b, y1, high)], shade)


def dress(part, o, thick, lean=0.0):
    if o.kind == "door":
        _door(part, o, thick, lean, **o.style)
    elif o.kind == "window":
        _window(part, o, lean, **o.style)
        middle = part.frame @ Vector((o.u, thick * 0.7, o.z + o.h / 2))
        part.windows.append((middle, part.frame.to_3x3() @ Vector((0, -1, 0)), o.w, o.h))


def _door(part, o, thick, lean, frame=e.PALE_STONE, leaf=e.ACACIA, paint=e.HEMATITE, trim=e.OCHRE, open=82, step=True):
    """A painted field with diamonds around a frame of stone, and a door of boards that stands open. Its hinge is on the left."""
    wide = 0.17
    with part.placed(0, 0, 0, tilt=-math.degrees(math.atan(lean))):
        for x in (o.low - wide / 2 + 0.02, o.high + wide / 2 - 0.02):
            part.box(x, 0.02, o.z, wide, 0.18, o.h - 0.02, frame, bevel=0.0)
        full = o.w + wide * 2 + 0.1
        part.box(o.u, 0.01, o.z + o.h - 0.03, full, 0.24, 0.22, frame, bevel=0.025, bottom=True)
        if paint:
            # The field over the lintel has steps, as on a gate, and diamonds of the cotton cloth on it.
            for k, (w, h) in enumerate(((full + 0.5, 0.34), (full * 0.6, 0.16))):
                part.box(o.u, 0.0, o.z + o.h + 0.19 + k * 0.34, w, 0.07, h, paint, bevel=0.0, bottom=True)
            for i in range(4):
                diamond(part, o.u + (i - 1.5) * 0.4, o.z + o.h + 0.36, 0.13, trim if i % 2 else e.WHITE, -0.036)
    if leaf:
        with part.placed(o.low + 0.03, thick * 0.7, o.z + 0.015, turn=open):
            for i in range(3):
                part.box((o.w - 0.04) * (i + 0.5) / 3, 0, 0, (o.w - 0.04) / 3 - 0.012, 0.055, o.h - 0.05, leaf, bevel=0.0, bottom=True)
            for level in (0.2, 0.75):
                part.box((o.w - 0.04) / 2, -0.045, o.h * level, (o.w - 0.04) * 0.94, 0.045, 0.1, e.WOOD, bevel=0.0, bottom=True)
    if step:
        part.box(o.u, -0.2, 0, o.w + 0.5, 0.52, max(0.08, o.z), e.SANDSTONE, bevel=0.035)


def diamond(part, x, z, size, color, y=0.0):
    """A flat diamond of paint in the frame of a wall."""
    with part.solid():
        part.face([(x, y - 0.014, z - size), (x + size, y - 0.014, z), (x, y - 0.014, z + size), (x - size, y - 0.014, z)], color)


def _window(part, o, lean, frame=e.HEMATITE):
    """A small window with a painted edge and a grille of crossed sticks."""
    y = lean * (o.z + o.h / 2)
    with part.placed(0, y, 0):
        part.box(o.u, 0.0, o.z + o.h - 0.01, o.w + 0.2, 0.1, 0.1, frame, bevel=0.0, bottom=True)
        part.box(o.u, -0.01, o.z - 0.09, o.w + 0.2, 0.14, 0.1, frame, bevel=0.0, bottom=True)
        for x in (o.low - 0.04, o.high + 0.04):
            part.box(x, 0.01, o.z - 0.01, 0.1, 0.1, o.h + 0.02, frame, bevel=0.0)
        for side in (-1, 1):
            part.beam((o.u - side * o.w / 2, 0.1, o.z), (o.u + side * o.w / 2, 0.1, o.z + o.h), 0.045, 0.045, e.WOOD, ends=False, up=(0, 1, 0))
        part.box(o.u, 0.1, o.z, 0.045, 0.045, o.h, e.WOOD, bevel=0.0)


def partition(part, a, b, height, holes, bands, thick=0.24, step=1.5, cut=e.CUT):
    """A thin upright wall between two rooms. Its ends hide inside other walls."""
    length = math.dist(a, b)
    with part.along(a, b), part.placed(0, -thick / 2, 0), part.indoors():
        _side(part, 0, length, height, holes, bands, step, lambda u, z: (u, 0, z), True)
        _side(part, 0, length, height, holes, bands, step, lambda u, z: (u, thick, z), False)
        shade = part.pick(cut, 0.03)
        with part.solid():
            part.face([(0, 0, height), (length, 0, height), (length, thick, height), (0, thick, height)], shade)
        for x, flip in ((0, 1), (length, -1)):
            part.face([(x, thick, 0), (x, 0, 0), (x, 0, height), (x, thick, height)][::flip], part.pick(bands[-1][1]))
        for o in holes:
            reveal(part, o, thick, bands[-1][1])
            dress(part, o, thick)


def rectangle(x0, y0, x1, y1):
    """The corners of a rectangle. The sides come in this order: front, right, back, left."""
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def worn(part, a, b, u, z, rows=4, wide=3, lean=LEAN, colors=e.MUD_BRICKS):
    """Bricks that show where the plaster fell off."""
    with part.along(a, b):
        for row in range(rows):
            count = max(1, wide - abs(row - rows // 2))
            for i in range(count):
                x = u + (i - count / 2) * 0.32 + (0.16 if row % 2 else 0) + part.rng.uniform(-0.02, 0.02)
                height = z + row * 0.13
                part.box(x, lean * height + 0.03, height, 0.3, 0.1, 0.115, colors, bevel=0.0)
