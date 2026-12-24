"""Walls of rough stone in low layers, with long beams between them. The ends of the cross beams stand out in rows.

The holes, the plaster of the rooms and the thin walls come from the kit. The stones, the beams and the frames are Aksumite.
"""

import math

from kit import walls as kit
from mathutils import Vector

from . import palette as p

THICK = 0.42
BEAM = 0.15  # the height of a long beam in the wall
rectangle = kit.rectangle


def door(u, w=1.1, h=2.05, z=0.14, **style):
    return kit.Opening(u, w, h, z, "gap", False, dict(style, form=_door))


def window(u, w=0.62, h=0.74, z=1.28, **style):
    return kit.Opening(u, w, h, z, "gap", False, dict(style, form=_window))


def gap(u, w, h, z=0.0):
    return kit.Opening(u, w, h, z)


def grown(corners, out):
    """The same outline, `out` metres larger on each side. Corners turn left, seen from above."""
    result = []
    for i, b in enumerate(corners):
        a, c = corners[i - 1], corners[(i + 1) % len(corners)]
        one, two = (Vector(b) - Vector(a)).normalized(), (Vector(c) - Vector(b)).normalized()
        ways = Vector((one.y, -one.x)), Vector((two.y, -two.x))
        move = (ways[0] + ways[1]) / (1 + ways[0].dot(ways[1])) * out
        result.append((b[0] + move.x, b[1] + move.y))
    return result


def enclosure(part, corners, height, holes, stones=p.SANDSTONE, beams=(1.0, 2.1), heads=0.9, inside=None, thick=THICK, course=0.27, stone=0.66, low=0.0, corner=p.CORNER):
    """Outer walls around a room. holes has a list for each side. beams are the heights of the long beams.

    heads is the distance between the beam ends, or 0 for none. low is where the wall starts, on a stepped foot.
    inside holds the bands of the room, or False when nobody sees it.
    """
    count, rows = len(corners), _rows(part, height, holes, beams, course, low)
    for i in range(count):
        a, b, before, after = corners[i], corners[(i + 1) % count], corners[i - 1], corners[(i + 2) % count]
        length, own = math.dist(a, b), holes[i] if i < len(holes) else []
        ends = kit._miter(before, a, b), kit._miter(a, b, after)
        with part.along(a, b):
            stone_face(part, length, rows, own, ends, stones, stone, heads, corner)
            with part.indoors():
                start, end = ends[0] * thick, ends[1] * thick
                if inside is not False:
                    kit._side(part, thick, start, length - end, height, own, inside or [(0.6, p.MUD), (9, p.LIME)], 2.8, False)
                out = rows[-1][2]  # the top reaches the face of the highest layer
                part.face([(-out * ends[0], -out, height), (length + out * ends[1], -out, height), (length - end, thick, height), (start, thick, height)], part.pick(p.CUT, 0.03))
            for o in own:
                kit._reveal(part, o, thick, p.MUD)
            dress(part, own, thick)


def dress(part, holes, thick):
    for o in holes:
        style = dict(o.style)
        form = style.pop("form", None)
        if form:
            form(part, o, thick, **style)
        if form is _window:
            middle = part.frame @ Vector((o.u, thick * 0.7, o.z + o.h / 2))
            part.windows.append((middle, part.frame.to_3x3() @ Vector((0, -1, 0)), o.w, o.h))


def _rows(part, height, holes, beams, course, low):
    """The layers of a wall: from, to, how far the layer stands out, and whether it is a beam.

    All sides of a house share them, so the layers meet at the corners. A hole starts and ends between two layers.
    """
    marks = {low, height} | {v for side in holes for o in side for v in (o.z, o.z + o.h) if low < v < height}
    woods = [(z, z + BEAM) for z in beams]
    marks = {v for v in marks if not any(a - 0.03 < v < b + 0.03 for a, b in woods)} | {v for wood in woods for v in wood}
    marks, rows = sorted(marks), []
    for a, b in zip(marks, marks[1:]):
        if (a, b) in woods:
            rows.append((a, b, 0.035, True))
            continue
        count = max(1, round((b - a) / course))
        cuts = [a + (b - a) * (k + (part.rng.uniform(-0.16, 0.16) if 0 < k < count else 0)) / count for k in range(count + 1)]
        rows += [(c, d, part.rng.choice((0.0, 0.012, 0.024)), False) for c, d in zip(cuts, cuts[1:])]
    return rows


def _spans(length, holes, middle):
    """The pieces of a layer beside the holes."""
    spans, at = [], 0.0
    for o in sorted((o for o in holes if o.z < middle < o.z + o.h), key=lambda o: o.low):
        spans.append((at, o.low))
        at = o.high
    return [(a, b) for a, b in [*spans, (at, length)] if b - a > 0.01]


def stone_face(part, length, rows, holes, ends, stones, stone=0.66, heads=0.9, corner=p.CORNER):
    """The outside of one wall in its own frame. The first and the last stone of a layer are large and pale."""
    before = None
    for n, (low, high, out, wood) in enumerate(rows):
        spans = _spans(length, holes, (low + high) / 2)
        for a, b in spans:
            left = a - out * ends[0] if a == 0 else a
            right = b + out * ends[1] if b == length else b
            if wood:
                part.face([(left, -out, low), (right, -out, low), (right, -out, high), (left, -out, high)], part.pick(p.BEAM))
            else:
                _stones(part, left, right, out, low, high, a == 0, b == length, n % 2, stones, stone, corner)
        if before and abs(before[2] - out) > 0.001:
            near, far = max(before[2], out), min(before[2], out)
            shade = part.pick(p.BEAM if wood or before[3] else stones)
            for a, b in spans:  # the small step between two layers
                i, j = (ends[0] if a == 0 else 0), (ends[1] if b == length else 0)
                step = [(a - near * i, -near, low), (b + near * j, -near, low), (b + far * j, -far, low), (a - far * i, -far, low)]
                part.face(step if before[2] > out else step[::-1], shade)
        before = (low, high, out, wood)
        if wood and heads:
            count = max(1, round((length - 0.5) / heads))
            for k in range(count + 1):
                u = 0.25 + (length - 0.5) * k / count
                if not any(o.low - 0.42 < u < o.high + 0.42 and o.z - 0.3 < low < o.z + o.h + 0.35 for o in holes):
                    head(part, u, (low + high) / 2)


def _stones(part, left, right, out, low, high, first, last, odd, stones, stone, corner):
    marks = [left]
    if first and right - left > 1.4:
        marks.append(left + (0.5 if odd else 0.3))
    end = right - (0.3 if odd else 0.5) if last and right - left > 1.4 else right
    count = max(1, round((end - marks[-1]) / stone))
    start = marks[-1]
    marks += [start + (end - start) * (k + part.rng.uniform(-0.28, 0.28)) / count for k in range(1, count)] + [end]
    if end < right:
        marks.append(right)
    for k, (a, b) in enumerate(zip(marks, marks[1:])):
        edge = (first and k == 0) or (last and k == len(marks) - 2)
        part.face([(a, -out, low), (b, -out, low), (b, -out, high), (a, -out, high)], part.pick(corner if edge else stones, 0.035))


def head(part, u, z, size=0.17, out=0.21, back=0.05):
    """The square end of a cross beam. Its cut face is paler than its sides."""
    shade, s = part.pick(p.BEAM), size / 2
    front = [(u - s, -out, z - s), (u + s, -out, z - s), (u + s, -out, z + s), (u - s, -out, z + s)]
    with part.solid():
        part.face(front, part.pick(p.BEAM_END, 0.06))
        for k in range(4):
            (ax, _, az), (bx, _, bz) = front[k], front[(k + 1) % 4]
            part.face([(ax, -out, az), (ax, back, az), (bx, back, bz), (bx, -out, bz)], shade)


def frame(part, o, thick, wide=0.15, size=0.23, out=0.2, sill=True):
    """The frame of this people: four beams, and a square block where they cross."""
    for x in (o.low - wide / 2 + 0.03, o.high + wide / 2 - 0.03):
        part.box(x, thick / 2 - 0.02, o.z, wide, thick + 0.12, o.h, p.BEAM, bevel=0.0)
    full = o.w + wide * 2 + 0.24
    for z, tall in ((o.z + o.h - 0.02, 0.19), (o.z - 0.12, 0.125))[: 2 if sill else 1]:
        part.box(o.u, thick / 2 - 0.02, z, full, thick + 0.15, tall, p.BEAM, bevel=0.0, bottom=True)
        for x in (o.low - wide / 2, o.high + wide / 2):
            head(part, x, z + tall / 2, size, out)


def _door(part, o, thick, leaf=p.WOOD, open=84, right=False, leaves=1):
    """A door of boards that stands open. Its hinge is on the left, or on the right."""
    frame(part, o, thick, wide=0.17, size=0.26, out=0.24, sill=False)
    for x in (o.low - 0.085, o.high + 0.085):  # the lower blocks stand beside the way, not on it
        head(part, x - 0.03 if x < o.u else x + 0.03, o.z + 0.13, 0.25, 0.24)
    for n in ((1,) if right else range(leaves)) if leaf else ():
        w, way = o.w / leaves - 0.03, -1 if n else 1
        with part.placed(o.high - 0.04 if n else o.low + 0.04, thick * 0.62, o.z + 0.015, turn=open * way):
            for k in range(3):
                part.box(way * w * (k + 0.5) / 3, 0, 0, w / 3 - 0.012, 0.055, o.h - 0.05, leaf, bevel=0.0, bottom=True)
            for level in (0.2, 0.76):
                part.box(way * w / 2, 0, o.h * level, w * 0.96, 0.11, 0.09, p.BEAM, bevel=0.0, bottom=True)


def _window(part, o, thick, bars=True, shutter=None):
    """A cross of wood in a deep frame, or a shutter that hangs open."""
    frame(part, o, thick, wide=0.12, size=0.19, out=0.17)
    y = thick * 0.4
    if bars:
        part.beam((o.u, y, o.z), (o.u, y, o.z + o.h), 0.07, 0.07, p.BEAM, ends=False, up=(0, 1, 0))
        part.beam((o.low, y, o.z + o.h / 2), (o.high, y, o.z + o.h / 2), 0.062, 0.062, p.BEAM, ends=False)
    if shutter:
        with part.placed(o.high + 0.03, -0.1, o.z + 0.02, turn=18):
            part.box(o.w / 2, 0, 0, o.w, 0.05, o.h - 0.05, shutter, bevel=0.0, bottom=True)
            part.box(o.w / 2, -0.03, o.h * 0.4, o.w * 0.9, 0.05, 0.08, p.BEAM, bevel=0.0, bottom=True)


def partition(part, a, b, height, holes=(), thick=0.26, bands=None):
    """A wall between two rooms. Its ends hide inside other walls."""
    kit.partition(part, a, b, height, list(holes), bands or [(0.6, p.MUD), (9, p.LIME)], thick=thick, step=1.8, cut=p.CUT)
    with part.along(a, b), part.placed(0, -thick / 2, 0), part.indoors():
        dress(part, holes, thick)


def foot(part, corners, steps, stones=p.GRAY, top=p.PALE_GRAY, stone=0.8, corner=p.PALE_GRAY, open=False, doors=()):
    """A stepped foot under a wall. steps holds (how far it stands out, its height), from the lowest one.

    open also draws the inner side, for a building site with no walls and no floor on the foot yet.
    doors holds (side, from, to): there the foot leaves the way free.
    """
    low = 0.0
    for k, (out, high) in enumerate(steps):
        line, near = grown(corners, out), steps[k + 1][0] if k + 1 < len(steps) else -0.03
        inner = grown(corners, near)
        for i in range(len(line)):
            a, b = line[i], line[(i + 1) % len(line)]
            c, d = inner[i], inner[(i + 1) % len(line)]
            count, length = max(1, round((high - low) / 0.26)), math.dist(a, b)
            cuts = [(low + (high - low) * n / count, low + (high - low) * (n + 1) / count, 0.0, False) for n in range(count)]
            holes = [kit.Opening((start + end) / 2 + out, end - start, high + 1, -0.5) for side, start, end in doors if side == i]
            with part.along(a, b):
                stone_face(part, length, cuts, holes, (0, 0), stones, stone, 0, corner)
            if open and k == len(steps) - 1:
                part.face([(*d, 0), (*c, 0), (*c, high), (*d, high)], part.pick(stones, 0.03))
            for start, end in _spans(length, holes, high):
                pieces = max(1, round((end - start) / 1.1))
                for n in range(pieces):
                    s, t = ((start + (end - start) * v / pieces) / length for v in (n, n + 1))
                    at = [Vector(u).lerp(Vector(v), q) for u, v, q in ((a, b, s), (a, b, t), (c, d, t), (c, d, s))]
                    part.face([(q.x, q.y, high) for q in at], part.pick(top, 0.03))
                for at, flip in ((start, -1), (end, 1)):
                    if 0 < at < length:  # the end of the foot beside a door
                        e, f = Vector(a).lerp(Vector(b), at / length), Vector(c).lerp(Vector(d), at / length)
                        part.face([(*e, low), (*f, low), (*f, high), (*e, high)][::flip], part.pick(stones, 0.03))
        low = high
