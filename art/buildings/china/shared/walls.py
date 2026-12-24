"""Walls of beaten earth and of lime, windows with upright bars, and yard walls with a cap of tiles."""

import math

from mathutils import Vector

from kit import joinery, walls as kit

from . import palette as p

gap, rectangle, Opening = kit.gap, kit.rectangle, kit.Opening
THICK = 0.28
LIME = [(0.42, p.EARTH_FOOT), (9, p.LIME)]
LIME_ROOM = [(9, p.LIME)]
EARTH_ROOM = [(9, p.rgb("DCC19A"))]


def layers(height, base=0.0, step=0.3):
    """Beaten earth goes up in layers. Each one is a little lighter or darker."""
    tones = [p.EARTH_WALL, p.EARTH_LINE, tuple(v * 0.97 for v in p.EARTH_WALL), tuple(v * 1.05 for v in p.EARTH_LINE)]
    return [(base + step, p.EARTH_FOOT), *((base + step * (k + 2), tones[k % 4]) for k in range(math.ceil(height / step))), (99, p.EARTH_WALL)]


def door(u, w=1.2, h=2.05, z=0.0, leaves=2, color=None, open=82, lintel=True):
    return Opening(u, w, h, z, "leaf door", False, dict(leaves=leaves, color=color, open=open, lintel=lintel))


def lattice(u, w=1.1, h=0.85, z=1.05, bars=5, color=None):
    return Opening(u, w, h, z, "lattice", False, dict(bars=bars, color=color))


def house(part, corners, height, holes, outside=None, inside=None, thick=THICK, step=1.2, cut=p.CUT):
    holes = [list(one) for one in holes]
    kit.enclosure(part, corners, height, holes, outside or LIME, inside or LIME_ROOM, thick, step, cut)
    for n, (a, b) in enumerate(zip(corners, corners[1:] + corners[:1])):
        with part.along(a, b):
            for o in holes[n] if n < len(holes) else []:
                _dress(part, o, thick)


def open_house(part, line, height, holes, outside=None, inside=None, thick=THICK, step=1.4):
    """Walls along a line that leaves one side open. The line turns left. holes has a list for each wall."""
    outside, inside = outside or LIME, inside or LIME_ROOM
    last = len(line) - 2
    for n, (a, b) in enumerate(zip(line, line[1:])):
        length = math.dist(a, b)
        start, end = (thick if n else 0.0), (thick if n < last else 0.0)
        with part.along(a, b):
            kit._side(part, 0, 0, length, height, holes[n], outside, step, True)
            with part.indoors():
                kit._side(part, thick, start, length - end, height, holes[n], inside, step * 1.3, False)
                part.face([(0, 0, height), (length, 0, height), (length - end, thick, height), (start, thick, height)], p.CUT)
            for o in holes[n]:
                kit._reveal(part, o, thick, outside[-1][1])
                _dress(part, o, thick)
            for x, flip, wanted in ((0, 1, n == 0), (length, -1, n == last)):
                if wanted:
                    part.face([(x, thick, 0), (x, 0, 0), (x, 0, height), (x, thick, height)][::flip], part.pick(outside[-1][1]))


def inner(part, a, b, height, openings=(), bands=None, thick=0.18):
    kit.partition(part, a, b, height, list(openings), bands or LIME_ROOM, thick, 1.5, p.CUT)
    with part.along(a, b), part.placed(0, -thick / 2, 0), part.indoors():
        for o in openings:
            _dress(part, o, thick)


def _dress(part, o, thick):
    if o.kind == "lattice":
        color = o.style["color"] or p.RED
        for x in (o.low, o.high):
            part.box(x, 0.03, o.z - 0.02, 0.1, 0.16, o.h + 0.04, color, bevel=0.0, bottom=True)
        for z in (o.z - 0.09, o.z + o.h - 0.01):
            part.box(o.u, 0.03, z, o.w + 0.24, 0.19, 0.1, color, bevel=0.0, bottom=True)
        count = o.style["bars"]
        for k in range(count):
            part.box(o.low + o.w * (k + 1) / (count + 1), thick * 0.35, o.z, 0.055, 0.055, o.h, color, bevel=0.0)
        middle = part.frame @ Vector((o.u, thick * 0.75, o.z + o.h / 2))
        part.windows.append((middle, part.frame.to_3x3() @ Vector((0, -1, 0)), o.w, o.h))
    elif o.kind == "leaf door":
        color, leaves = o.style["color"] or p.WOOD, o.style["leaves"]
        for x in (o.low - 0.04, o.high + 0.04):
            part.box(x, thick / 2, o.z, 0.13, thick + 0.12, o.h, p.DARK_WOOD, bevel=0.0)
        if o.style["lintel"]:
            part.box(o.u, thick / 2, o.z + o.h - 0.02, o.w + 0.42, thick + 0.16, 0.17, p.DARK_WOOD, bevel=0.0, bottom=True)
        wide = o.w / max(1, leaves) - 0.05
        for leaf in range(leaves):
            side = 1 if leaf == 0 else -1
            x = o.low + 0.03 if leaf == 0 else o.high - 0.03
            with part.placed(x, thick + 0.03, o.z + 0.02, turn=side * o.style["open"]):
                low, high = (0, wide) if side > 0 else (-wide, 0)
                joinery.planks(part, low, high, 0, o.h - 0.05, 0, 0.055, color, count=2, bar_color=p.DARK_WOOD)
                part.lathe((low + high) / 2 + side * wide * 0.28, -0.055, o.h * 0.5, [(0.05, 0), (0.05, 0.08)], p.BRONZE, sides=6, bottom=True)


def yard(part, points, height=1.7, thick=0.3, bands=None, step=1.3, caps=(True, True), fine=True, straw=False):
    """A free wall along a line, with a small roof of tiles or straw on it. caps says which free ends get a face."""
    bands = bands or layers(height)
    for n, (a, b) in enumerate(zip(points, points[1:])):
        way = [(q - m) / math.dist(a, b) for m, q in zip(a, b)]
        # Two walls that meet overlap, so the corner has no gap.
        more = [thick / 2 - 0.03 if joined else 0.0 for joined in (n > 0, n < len(points) - 2)]
        a, b = [m - w * more[0] for m, w in zip(a, way)], [m + w * more[1] for m, w in zip(b, way)]
        length = math.dist(a, b)
        with part.along(a, b), part.placed(0, -thick / 2, 0):
            kit._side(part, 0, 0, length, height, [], bands, step, True)
            kit._side(part, thick, 0, length, height, [], bands, step, False)
            for wanted, x, flip in ((n > 0 or caps[0], 0, 1), (n < len(points) - 2 or caps[1], length, -1)):
                if wanted:
                    part.face([(x, thick, 0), (x, 0, 0), (x, 0, height), (x, thick, height)][::flip], part.pick(bands[-1][1]))
            (_straw if straw else _cap)(part, length, thick / 2, height, fine)
    for x, y in points[1:-1] if straw else ():
        # One bundle lies over the place where the straw of two walls meets.
        rings = [(0.37, -0.13), (0.36, 0.06), (0.1, 0.32)]
        part.loft([[(x + s * w, y + t * w, height + up) for s, t in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for w, up in rings], lambda *_: p.THATCH[0], smooth=False, bottom=True)


def _cap(part, length, middle, z, fine):
    """Two short slopes of tiles and a round ridge."""
    out, rise = middle + 0.26, 0.2
    count = max(1, round(length / 0.72))
    ends = [(-0.02, 0), (length + 0.02, 0)]
    with part.solid():
        for side in (-1, 1):
            for k in range(max(1, count // 2)):
                x0, x1 = (ends[0][0] + (ends[1][0] - ends[0][0]) * m / max(1, count // 2) for m in (k, k + 1))
                shade = part.pick(p.PANS, 0.05)
                low, high = middle + side * out, middle
                part.face([(x0, low, z), (x1, low, z), (x1, high, z + rise), (x0, high, z + rise)][:: -side], shade)
                part.face([(x0, low, z - 0.06), (x1, low, z - 0.06), (x1, low, z), (x0, low, z)][:: -side], shade)
        for x, flip in ((ends[0][0], 1), (ends[1][0], -1)):
            part.face([(x, middle + out, z - 0.06), (x, middle - out, z - 0.06), (x, middle - out, z), (x, middle, z + rise), (x, middle + out, z)][::flip], p.PANS[0])
        part.face([(ends[0][0], middle - out, z - 0.06), (ends[0][0], middle + out, z - 0.06), (ends[1][0], middle + out, z - 0.06), (ends[1][0], middle - out, z - 0.06)], p.PANS[1])
    if fine:
        for k in range(count):
            x = length * (k + 0.5) / count
            for side in (-1, 1):
                a, b = (x, middle + side * (out + 0.03)), (x, middle)
                shade = part.pick(p.TILES, 0.05)
                with part.solid():
                    f = [(x - 0.11, a[1], z - 0.01), (x, a[1], z + 0.1), (x + 0.11, a[1], z - 0.01)]
                    g = [(x - 0.11, b[1], z + rise), (x, b[1], z + rise + 0.09), (x + 0.11, b[1], z + rise)]
                    part.face([f[0], f[1], g[1], g[0]][::side], shade)
                    part.face([f[1], f[2], g[2], g[1]][::side], tuple(v * 0.93 for v in shade))
                    part.face(f[::side], tuple(v * 1.12 for v in shade))
    part.beam((ends[0][0] - 0.03, middle, z + rise + 0.07), (ends[1][0] + 0.03, middle, z + rise + 0.07), 0.17, 0.15, p.RIDGE)


def _straw(part, length, middle, z, _fine):
    """A round cap of straw against the rain."""
    pieces, rng = max(1, round(length / 0.95)), part.rng
    for i in range(pieces):
        a, b = -0.06 + (length + 0.12) * i / pieces, -0.06 + (length + 0.12) * (i + 1.03) / pieces
        w = 0.33 + rng.uniform(-0.025, 0.03)
        ring = [(w, -0.1), (w * 0.96, 0.04), (0.0, 0.27), (-w * 0.96, 0.04), (-w, -0.1)]
        shade = part.pick(p.THATCH, 0.04)
        part.loft([[(x, middle + s, z + t) for s, t in ring] for x in (a, b)], lambda *_, shade=shade: shade, smooth=False, bottom=True)
