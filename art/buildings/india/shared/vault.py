"""The curved roof of thick thatch that the reliefs of Bharhut show: half a barrel with a soft point, or a dome of the same form.

The ridge lies along x. `Section` holds the curve, so the straw, the timber arches and the wall of the gable all follow it.
"""

import math

from mathutils import Vector

from . import palette as p
from .shapes import ogee, prism, strip

THICK = 0.2  # of the straw
# From the foot of the roof to its crest: the distance from the middle and the height, for a roof with half = rise = 1.
CURVE = ((1.0, 0.03), (1.0, 0.25), (0.93, 0.48), (0.78, 0.69), (0.55, 0.85), (0.3, 0.94), (0.11, 1.03), (0.0, 1.16))
TOP = CURVE[-1][1]  # the crest, as a share of the rise


class Section:
    def __init__(self, half, rise, eave=0.45, drop=0.3):
        self.half, self.rise = half, rise
        line = [(half + eave, -drop), (half + eave * 0.45, -drop * 0.42), *((u * half, v * rise) for u, v in CURVE)]
        smooth = []
        ends = [_beyond(line[1], line[0]), *line, _beyond(line[-2], line[-1])]
        for a, b, c, d in zip(ends, ends[1:], ends[2:], ends[3:]):
            for k in range(6):
                t = k / 6
                smooth.append(tuple(0.5 * (2 * j + (m - i) * t + (2 * i - 5 * j + 4 * m - n) * t**2 + (3 * j - i - 3 * m + n) * t**3) for i, j, m, n in zip(a, b, c, d)))
        smooth.append(line[-1])
        self.marks, total = [(0.0, smooth[0])], 0.0
        for a, b in zip(smooth, smooth[1:]):
            total += math.dist(a, b)
            self.marks.append((total, b))
        self.length = total

    def at(self, t):
        """The point (u, z) at the share t of the way from the eave to the crest, and the direction out of the roof."""
        far = min(1.0, max(0.0, t)) * self.length
        for (d0, a), (d1, b) in zip(self.marks, self.marks[1:]):
            if far <= d1 + 1e-9:
                k = (far - d0) / (d1 - d0)
                way = math.dist(a, b)
                return tuple(m + (n - m) * k for m, n in zip(a, b)), ((b[1] - a[1]) / way, (a[0] - b[0]) / way)
        raise ValueError(t)

    def height(self, u):
        """The height of the curve over a point of the wall of the gable."""
        u = abs(u)
        for (_, a), (_, b) in zip(self.marks, self.marks[1:]):
            if b[0] <= u <= a[0]:
                return a[1] + (b[1] - a[1]) * ((a[0] - u) / max(1e-6, a[0] - b[0]))
        return 0.0

    def ring(self, layers, lift=0.0):
        """The whole curve as (y, z), from the right foot over the crest to the left foot."""
        side = []
        for k in range(layers + 1):
            (u, z), (nu, nz) = self.at(k / layers)
            side.append((u + nu * lift, z + nz * lift) if k < layers else (0.0, z + lift * 1.1))
        return side + [(-u, z) for u, z in side[-2::-1]]


class Slope:
    """A straight roof with the same questions as a `Section`. u is the distance from its high line, z its height over it."""

    rise = 1.0

    def __init__(self, low, high):
        self.low, self.high = low, high
        length = math.dist(low, high)
        self.out = ((high[1] - low[1]) / length, (low[0] - high[0]) / length)

    def at(self, t):
        return tuple(a + (b - a) * t for a, b in zip(self.low, self.high)), self.out


def _beyond(a, b):
    return (2 * b[0] - a[0], 2 * b[1] - a[1])


def _reach(section, half, prow, z):
    """Half of the length of the roof at the height z. The crest leans out over the gable, as the bow of a ship."""
    return half + prow * max(0.0, z / section.rise) ** 1.4


def barrel(part, x0, y0, x1, y1, z, rise, eave=0.45, side=0.4, prow=0.3, drop=0.3, layers=7, cell=0.7, wall=p.MUD, finials=3, windows=(0.0, 0.0), ends=(True, True), crest=0.13, thick=THICK, wall_thick=0.26, tips=3, roll=1.1):
    """A roof over the outer lines of the walls. The walls of the gables belong to it.

    windows holds the size of the arch in the left and in the right gable. ends says which gable is free: another one
    hides inside a larger roof. finials is the number of clay pots on the ridge. tips is the number of long poles whose
    ends show on each side of a gable, and roll is the length of one piece of the ridge.
    """
    section = Section((y1 - y0) / 2, rise, eave, drop)
    middle, half = (y0 + y1) / 2, (x1 - x0) / 2 + side
    with part.placed((x0 + x1) / 2, middle, z):
        for sign in (-1, 1):
            _straw(part, section, half, prow, sign, layers, cell, thick)
        _deck(part, section, half, prow, layers)
        wide = _reach(section, half, prow, rise * TOP)
        _crest(part, section, wide, crest, thick, roll)
        for s, free, window in zip((-1, 1), ends, windows):
            if not free:
                continue
            _arch(part, section, half, prow, s, layers)
            for k in range(tips):
                (u, h), _ = section.at(0.3 + 0.52 * k / max(1, tips - 1))
                far = _reach(section, half, prow, h) + 0.02
                for t in (-1, 1):
                    part.box(s * ((x1 - x0) / 2 - 0.05 + far) / 2, t * (u - 0.07), h - 0.13, far - (x1 - x0) / 2 + 0.05, 0.1, 0.1, p.TIMBER, bevel=0.0)
            if wall:
                with part.placed(s * (x1 - x0) / 2, 0, 0, turn=90 * s):
                    _gable(part, section, wall, wall_thick, layers)
                    if window:
                        gable_window(part, window, rise)
        for k in range(finials):
            u = 0.0 if finials == 1 else (k / (finials - 1) * 2 - 1) * (wide - 0.32)
            kalasha(part, u, 0, rise * TOP + thick + crest * 0.55, 0.42)
    return section


def _straw(part, section, half, prow, sign, layers, cell, thick, upto=99):
    """Layers of straw. The lower edge of each one is thick and uneven, and it lies on the layer under it."""
    r, count = part.rng, max(3, round(half * 2 / cell))
    flip = 1 if sign < 0 else -1

    def spot(s, t, lift):
        (u, z), (nu, nz) = section.at(t)
        return (s * _reach(section, half, prow, z), sign * (u + nu * lift), z + nz * lift)

    def way(t):
        nu, nz = section.at(t)[1]
        return Vector((0, sign * nu, nz))

    for n in range(min(layers, upto)):
        t0, t1 = n / layers, min(1.0, (n + 1.16) / layers)
        tones = p.OLD_THATCH + p.THATCH[:1] if n == 0 else p.THATCH
        rough = [r.uniform(-0.014, 0.014) if 0 < k < count else 0.0 for k in range(count + 1)]
        marks = [-1 + 2 * k / count + (r.uniform(-0.25, 0.25) / count if 0 < k < count else 0) for k in range(count + 1)]
        foot = 0.0 if n == 0 else thick * 0.3
        # At the gable the steps are small, so that the edge is one smooth curve.
        lips = [thick + (0.05 if 0 < k < count else 0.012) for k in range(count + 1)]
        with part.solid():
            for k in range(count):
                a, b, low, high = marks[k], marks[k + 1], max(0.0, t0 + rough[k]), max(0.0, t0 + rough[k + 1])
                shade = part.pick(tones, 0.03)
                lip = [spot(a, low, lips[k]), spot(b, high, lips[k + 1])]
                part.face([*lip, spot(b, t1, thick - 0.02), spot(a, t1, thick - 0.02)][::flip], shade, [way(low), way(high), way(t1), way(t1)][::flip])
                part.face([spot(a, low, foot), spot(b, high, foot), lip[1], lip[0]][::flip], tuple(v * 0.74 for v in shade))
            for s in (-1, 1):
                # The edge goes a little under the mats, so that no light comes in over the bent beam. The roof bends
                # sharply over the eave, so the edges of the first two rows follow it in three pieces.
                pieces, shade = 3 if n < 2 else 1, tuple(v * 0.86 for v in part.pick(p.OLD_THATCH, 0.04))
                rows = [(t0 + (t1 - t0) * k / pieces, lips[0] + (thick - 0.02 - lips[0]) * k / pieces) for k in range(pieces + 1)]
                for (a, low), (b, high) in zip(rows, rows[1:]):
                    points = [spot(s, a, -0.05), spot(s, a, low), spot(s, b, high), spot(s, b, -0.05)]
                    part.face(points[:: s * -flip], shade)


def _deck(part, section, half, prow, layers):
    """The mats under the straw, seen from below. A second skin looks up, so that no light comes through."""
    line = section.ring(layers)
    pieces = max(1, round(half / 1.6))
    for (a, h), (b, k) in zip(line, line[1:]):
        for i in range(pieces):
            s, e = -1 + 2 * i / pieces, -1 + 2 * (i + 1) / pieces
            m, n = _reach(section, half, prow, h), _reach(section, half, prow, k)
            points = [(s * m, a, h), (e * m, a, h), (e * n, b, k), (s * n, b, k)]
            part.face(points, p.OLD_THATCH[2])
            part.face(points[::-1], p.OLD_THATCH[0])


def _arch(part, section, half, prow, s, layers):
    """The bent beam under the edge of the straw. It draws the form of the roof from far away."""
    line, far = section.ring(layers), section.ring(layers, -0.17)
    shade = part.pick(p.TIMBER, 0.02)
    dark = tuple(v * 0.8 for v in shade)

    def spot(point, back):
        return (s * (_reach(section, half, prow, point[1]) - 0.05 - back), point[0], point[1] - 0.004)

    with part.solid():
        for a, b, c, d in zip(line, line[1:], far, far[1:]):
            for points, tone in (([spot(a, 0), spot(b, 0), spot(d, 0), spot(c, 0)], shade), ([spot(a, 0.12), spot(c, 0.12), spot(d, 0.12), spot(b, 0.12)], dark), ([spot(c, 0), spot(d, 0), spot(d, 0.12), spot(c, 0.12)], dark)):
                part.face(points[::s], tone)
        for a, c, flip in ((line[0], far[0], 1), (line[-1], far[-1], -1)):
            part.face([spot(a, 0), spot(c, 0), spot(c, 0.12), spot(a, 0.12)][:: flip * s], shade)


def _crest(part, section, wide, size, thick, roll):
    """A roll of straw on the ridge, with bands that hold it."""
    z = section.rise * TOP + thick
    ring = [(size * 1.7, -size * 1.5), (size * 1.35, -size * 0.1), (size * 0.6, size * 0.6), (-size * 0.6, size * 0.6), (-size * 1.35, -size * 0.1), (-size * 1.7, -size * 1.5)]
    pieces = max(2, round(wide * 2 / roll))
    for k in range(pieces):
        a, b = (-wide - 0.03 + (wide * 2 + 0.06) * m / pieces for m in (k, k + 1))
        shade = part.pick(p.THATCH, 0.04)
        part.loft([[(x, u, z + h) for u, h in ring] for x in (a, b)], lambda *_, shade=shade: shade, smooth=False, bottom=True)
        if k:
            band = [(u * 1.12, h * 1.12 + 0.004) for u, h in ring]
            part.loft([[(x, u, z + h) for u, h in band] for x in (a - 0.05, a + 0.05)], lambda *_: p.OLD_THATCH[2], smooth=False, bottom=True)


def _gable(part, section, color, thick, layers):
    """The wall under the arch, seen from outside and from the room. In this frame the outside looks to -y."""
    marks = sorted({u for u, z in section.ring(layers) if abs(u) < section.half - 0.02} | {-section.half, section.half})
    for y, flip in ((0.0, 1), (thick, -1)):
        for a, b in zip(marks, marks[1:]):
            points = [(a, y, 0), (b, y, 0), (b, y, section.height(b)), (a, y, section.height(a))]
            part.face(points[::flip], part.pick(color, 0.015))
    # A tie beam lies between the wall and the gable.
    part.box(0, 0.0, -0.09, section.half * 2 + 0.16, 0.16, 0.17, p.TIMBER, bevel=0.0, bottom=True)


def gable_window(part, size, rise, z=None, color=p.DARK_TIMBER):
    """A pointed arch with bars and a small railing. It looks to -y. It is a dark field, not a hole."""
    foot = rise * 0.22 if z is None else z
    half, arch, low = size / 2, size * 0.62, size * 0.2
    line = [(x, h + foot) for x, h in ogee(half, arch, size > 1.0, low)]
    prism(part, line, -0.03, 0.05, p.SOOT)
    strip(part, line, 0.11, -0.12, 0.05, p.TIMBER)
    for k in range(-1, 2):
        part.box(k * half * 0.5, -0.045, foot, 0.05, 0.05, low + arch * (1.02 if k == 0 else 0.86), color, bevel=0.0)
    part.box(0, -0.06, foot - 0.09, size + 0.34, 0.2, 0.1, p.TIMBER, bevel=0.0, bottom=True)
    part.box(0, -0.055, foot + low, size, 0.06, 0.06, color, bevel=0.0, bottom=True)


def gable_door(part, size, tall):
    """A door under a pointed arch, with two leaves that stand open to the front (-y). The room behind it is a dark field."""
    half, arch = size / 2, size * 0.62
    line = ogee(half, arch, foot=tall - arch)
    prism(part, line, -0.03, 0.05, p.SOOT)
    strip(part, line, 0.11, -0.12, 0.05, p.TIMBER)
    for s in (-1, 1):
        with part.placed(s * half, -0.09, 0.03, turn=s * 105):
            part.box(-s * half / 2, 0, 0, half, 0.05, tall - arch, p.RED, bevel=0.0, bottom=True)
            for z in (0.2, tall - arch - 0.3):
                part.box(-s * half / 2, 0, z, half - 0.04, 0.08, 0.09, p.DARK_TIMBER, bevel=0.0, bottom=True)


def kalasha(part, x, y, z, size=0.4, color=None):
    """The pot with a point that stands on a ridge."""
    s, shade = size, part.pick(color or p.CLAY, 0.03)
    part.lathe(x, y, z - 0.05 * s, [(0.16 * s, 0), (0.12 * s, 0.14 * s), (0.36 * s, 0.38 * s), (0.34 * s, 0.6 * s), (0.12 * s, 0.76 * s), (0.17 * s, 0.86 * s), (0.02 * s, 1.35 * s)], lambda *_: shade, sides=7, top=False)


def pent(part, x0, x1, y, z, deep, fall, layers=4, cell=0.8, thick=0.16):
    """One slope of straw that falls to the front (-y), such as over a veranda. (y, z) is its high line against a wall."""
    slope, half = Slope((deep, z - fall), (0.0, z)), (x1 - x0) / 2
    with part.placed((x0 + x1) / 2, y, 0):
        _straw(part, slope, half, 0.0, -1, layers, cell, thick)
        points = [(-half, -deep, z - fall), (half, -deep, z - fall), (half, 0, z), (-half, 0, z)]
        part.face(points[::-1], p.OLD_THATCH[2])
        part.face(points, p.OLD_THATCH[0])
        for k in range(max(2, round(half * 2 / 1.1)) + 1):
            x = -half + 0.1 + (half * 2 - 0.2) * k / max(2, round(half * 2 / 1.1))
            part.beam((x, -deep + 0.05, z - fall - 0.05), (x, 0, z - 0.05), 0.09, 0.1, p.TIMBER)


def ribs(part, w, d, rise, eave=0.45, side=0.4, prow=0.3, drop=0.3, step=1.1, straw=0, **_):
    """The roof on the way up, over a room around the middle: bent beams, long poles on them, and the first straw at the front."""
    section, half = Section(d / 2, rise, eave, drop), w / 2 + side
    count = max(2, round(w / step))
    line = section.ring(6, -0.13)
    for k in range(count + 1):
        with part.placed(-w / 2 + 0.06 + (w - 0.12) * k / count, 0, 0, turn=90):
            strip(part, line, 0.12, -0.05, 0.05, p.PALE_TIMBER)
    for k, (u, z) in enumerate(section.ring(6, 0.022)):
        far = _reach(section, half, prow, z) - 0.1
        z -= 0.0 if u else 0.03  # the pole on the crest lies in the point of the beams
        part.rod((-far, u, z), (far, u, z), 0.04, p.BAMBOO, sides=5)
    if straw:
        _straw(part, section, half, prow, -1, 7, 1.0, 0.16, straw)


def dome(part, x, y, z, radius, rise, eave=0.55, drop=0.32, sides=8, spin=22.5, layers=6, thick=0.22, split=3, finial=True):
    """The same curve turned around a point, over a room with many equal sides. radius goes to its corners."""
    section, r = Section(radius, rise, eave, drop), part.rng

    def corner(k, t, lift):
        """k counts the points along the sides, and split of them make one side."""
        (u, h), (nu, nh) = section.at(t)
        d, side, rest = u + nu * lift, k // split, (k % split) / split
        a, b = (math.radians(spin) + math.tau * (side + m) / sides for m in (0, 1))
        return Vector(((math.cos(a) * (1 - rest) + math.cos(b) * rest) * d, (math.sin(a) * (1 - rest) + math.sin(b) * rest) * d, h + nh * lift))

    def way(k, t):
        nu, nh = section.at(t)[1]
        flat = corner(k, t, 0.0)
        flat.z = 0
        flat = flat.normalized() if flat.length > 1e-4 else Vector((0, 0, 1))
        return Vector((flat.x * nu, flat.y * nu, nh))

    count = sides * split
    with part.placed(x, y, z):
        for n in range(layers):
            t0, t1 = n / layers, min(0.999, (n + 1.16) / layers)
            rough = [r.uniform(-0.012, 0.012) for _ in range(count)]
            tones = p.OLD_THATCH + p.THATCH[:1] if n == 0 else p.THATCH
            foot = 0.0 if n == 0 else thick * 0.3
            with part.solid():
                for k in range(count):
                    e = (k + 1) % count
                    low, high, shade = max(0.0, t0 + rough[k]), max(0.0, t0 + rough[e]), part.pick(tones, 0.03)
                    part.face([corner(k, low, thick + 0.05), corner(k + 1, high, thick + 0.05), corner(k + 1, t1, thick - 0.02), corner(k, t1, thick - 0.02)], shade, [way(k, low), way(k + 1, high), way(k + 1, t1), way(k, t1)])
                    part.face([corner(k, low, foot), corner(k + 1, high, foot), corner(k + 1, high, thick + 0.05), corner(k, low, thick + 0.05)], tuple(v * 0.74 for v in shade))
            for k in range(0, count, split):
                a, b, c, d = corner(k, n / layers, 0), corner(k + split, n / layers, 0), corner(k + split, min(0.999, (n + 1) / layers), 0), corner(k, min(0.999, (n + 1) / layers), 0)
                part.face([a, b, c, d], p.OLD_THATCH[2])
                part.face([d, c, b, a], p.OLD_THATCH[0])
        top = rise * TOP + thick - 0.04
        part.lathe(0, 0, top - 0.24, [(0.5, 0), (0.42, 0.2), (0.24, 0.32)], p.THATCH, sides=8, smooth=False)
        if finial:
            part.lathe(0, 0, top + 0.04, [(0.2, 0), (0.16, 0.12), (0.34, 0.36), (0.32, 0.56), (0.12, 0.72), (0.2, 0.84), (0.09, 0.96), (0.02, 1.35)], lambda *_: p.GOLD, sides=9)
    return section


def dormer(part, x, y, z, wide=1.1, tall=0.75, long=1.4, turn=0.0, wall=p.MUD):
    """A small arch that looks out of a large roof. y is its front, and its back hides in the straw."""
    with part.placed(x, y, z, turn=turn), part.placed(0, long / 2, 0, turn=-90):
        barrel(part, -long / 2, -wide / 2, long / 2, wide / 2, 0, tall, eave=0.16, side=0.14, prow=0.1, drop=0.1, layers=4, cell=0.8, wall=None, finials=0, ends=(False, True), crest=0.07, thick=0.11, tips=0, roll=2.0)
        with part.placed(long / 2, 0, 0, turn=90):
            section = Section(wide / 2, tall, 0.16, 0.1)
            _gable(part, section, wall, 0.1, 4)
            gable_window(part, wide * 0.62, tall, z=0.06)
