"""Thick upright walls of mud brick. Flat posts of the same mud stand before them, so the sun draws deep lines.

The holes and the flat faces come from the kit. The doors, the narrow windows and the blind windows are Persian.
"""

import math

from kit import walls as kit
from mathutils import Vector

from . import paint, palette as p

THICK = 0.4
rectangle = kit.rectangle


def door(u, w=1.1, h=2.05, z=0.14, **style):
    return kit.Opening(u, w, h, z, "gap", False, dict(style, form=_door))


def window(u, w=0.42, h=0.95, z=1.35, **style):
    """High and narrow, because the summer is hot."""
    return kit.Opening(u, w, h, z, "gap", False, dict(style, form=_window))


def gap(u, w, h, z=0.0):
    return kit.Opening(u, w, h, z)


def _dress(part, holes, thick):
    for o in holes:
        style = dict(o.style)
        form = style.pop("form", None)
        if form:
            form(part, o, thick, **style)


def enclosure(part, corners, height, holes, outside=p.MUD, inside=None, thick=THICK, step=1.6, foot=p.MUD_DARK, posts=0.0, blinds=()):
    """Outer walls around a room. holes has a list for each side. posts is the distance between the flat posts, or 0 for none.

    blinds holds (side, place) of each blind window, so that no post stands before it.
    """
    inside = inside or [(0.7, p.MUD), (9, p.PLASTER)]
    kit.enclosure(part, corners, height, holes, [(0.4, foot), (9, outside)], inside, thick=thick, step=step, cut=p.CUT)
    for i in range(len(corners)):
        a, b = corners[i], corners[(i + 1) % len(corners)]
        own = holes[i] if i < len(holes) else []
        with part.along(a, b):
            _dress(part, own, thick)
            for o in own:
                if o.style.get("form") is _window:
                    middle = part.frame @ Vector((o.u, thick * 0.7, o.z + o.h / 2))
                    part.windows.append((middle, part.frame.to_3x3() @ Vector((0, -1, 0)), o.w, o.h))
        if posts:
            _posts(part, a, b, height, [(o.u, o.w) for o in own] + [(u, 0.7) for side, u in blinds if side == i], posts, outside)


def _posts(part, a, b, height, taken, step, color):
    length = math.dist(a, b)
    count = max(1, round(length / step))
    for k in range(count + 1):
        u = 0.32 + (length - 0.64) * k / count
        if all(abs(u - at) > wide / 2 + 0.5 for at, wide in taken):
            post(part, a, b, u, height, color)


def post(part, a, b, u, height, color=p.MUD, wide=0.62, out=0.13, z=0.0):
    """A flat post in two steps. It never stands higher than its wall."""
    with part.along(a, b, z):
        part.box(u, 0.0, 0, wide, out * 2, height - 0.012, color, bevel=0.024)
        part.box(u, -out, 0, wide * 0.5, 0.12, height - 0.2, color, bevel=0.024)


def blind(part, a, b, u, z, w=0.5, h=1.0, frame=p.PLASTER, deep=p.MUD_DARK):
    """A window that is closed: two frames, one in the other, around a dark field."""
    with part.along(a, b, z):
        for x in (-1, 1):
            part.box(u + x * (w / 2 + 0.07), 0, 0, 0.14, 0.16, h, frame, bevel=0.0, bottom=True)
            part.box(u + x * (w / 2 - 0.05), 0, 0, 0.1, 0.09, h, frame, bevel=0.0, bottom=True)
        part.box(u, 0, h - 0.012, w + 0.42, 0.2, 0.13, frame, bevel=0.0, bottom=True)
        part.box(u, 0, -0.09, w + 0.36, 0.2, 0.1, frame, bevel=0.0, bottom=True)
        part.box(u, 0, 0.01, w - 0.18, 0.036, h - 0.03, deep, bevel=0.0, bottom=True)


def partition(part, a, b, height, holes=(), thick=0.28, step=1.8, bands=None):
    """A wall between two rooms. Its ends hide inside other walls."""
    kit.partition(part, a, b, height, list(holes), bands or [(0.7, p.MUD), (9, p.PLASTER)], thick=thick, step=step, cut=p.CUT)
    with part.along(a, b), part.placed(0, -thick / 2, 0), part.indoors():
        _dress(part, holes, thick)


def _door(part, o, thick, leaf=p.CEDAR, trim=p.CEDAR, sign=0, field=p.BLUE, open=84, step=True, leaves=1, right=False):
    """A frame of cedar in two steps and a long lintel. A rich door has a row of rosettes on it: `sign` is their number.

    The hinge of a single leaf is on the left, or on the right.
    """
    wide = 0.17
    for x in (o.low - wide / 2 + 0.03, o.high + wide / 2 - 0.03):
        part.box(x, thick / 2 - 0.03, o.z, wide, thick + 0.16, o.h - 0.02, trim, bevel=0.0)
    full = o.w + wide * 2 + 0.36
    tall = 0.34 if sign else 0.2
    part.box(o.u, thick / 2 - 0.04, o.z + o.h - 0.03, full, thick + 0.22, tall, trim, bevel=0.024, bottom=True)
    if sign:
        paint.band(part, o.u - full / 2 + 0.05, o.u + full / 2 - 0.05, -0.15, o.z + o.h + 0.01, 0.27, sign, field)
    for n in ((1,) if right else range(leaves)) if leaf else ():
        w, turn, x = o.w / leaves - 0.03, open if n == 0 else -open, o.low + 0.04 if n == 0 else o.high - 0.04
        way = 1 if n == 0 else -1
        with part.placed(x, thick * 0.62, o.z + 0.015, turn=turn):
            for k in range(3):
                part.box(way * w * (k + 0.5) / 3, 0, 0, w / 3 - 0.012, 0.055, o.h - 0.07, leaf, bevel=0.0, bottom=True)
            for level in (0.2, 0.5, 0.8):
                part.box(way * w / 2, 0, o.h * level, w * 0.96, 0.1, 0.07, p.BRONZE, bevel=0.0, bottom=True)
    if step:
        part.box(o.u, -0.2, 0, o.w + 0.6, 0.55, max(0.08, o.z), p.STONE, bevel=0.03)


def _window(part, o, thick, trim=p.PLASTER, bars=2):
    """A frame of plaster, and a grille of cedar."""
    part.box(o.u, 0.02, o.z + o.h - 0.01, o.w + 0.36, 0.17, 0.12, trim, bevel=0.0, bottom=True)
    part.box(o.u, 0.0, o.z - 0.09, o.w + 0.3, 0.2, 0.1, trim, bevel=0.0, bottom=True)
    for x in (o.low - 0.05, o.high + 0.05):
        part.box(x, 0.02, o.z, 0.12, 0.14, o.h, trim, bevel=0.0)
    y = thick * 0.4
    part.beam((o.u, y, o.z), (o.u, y, o.z + o.h), 0.055, 0.055, p.CEDAR, ends=False, up=(0, 1, 0))
    for k in range(bars):
        z = o.z + o.h * (k + 1) / (bars + 1)
        part.beam((o.low, y, z), (o.high, y, z), 0.045, 0.045, p.CEDAR, ends=False)


def yard_wall(part, points, height, color=p.MUD, thick=0.34, step=1.8, cap=p.MUD_PALE):
    """The wall of a yard along open points. Its top is round, as rain and hands make it. Its ends are the posts of a gate."""
    line = [Vector(points[0])]
    for a, b in zip(points, points[1:]):
        count = max(1, round(math.dist(a, b) / step))
        line += [Vector(a).lerp(Vector(b), k / count) for k in range(1, count + 1)]
    half, soft = thick / 2, 0.09
    shape = [(half + 0.03, 0), (half, 0.4), (half, height - soft), (half - soft, height), (soft - half, height), (-half, height - soft), (-half, 0.4), (-half - 0.03, 0)]
    rings = []
    for n, here in enumerate(line):
        before = (here - line[n - 1]).normalized() if n else (line[1] - here).normalized()
        after = (line[n + 1] - here).normalized() if n < len(line) - 1 else before
        a, b = Vector((-before.y, before.x)), Vector((-after.y, after.x))
        side = (a + b) / (1 + a.dot(b))
        wave = part.rng.uniform(-0.025, 0.025)
        rings.append([(*(here + side * s), z + (wave if z > 1 else 0)) for s, z in shape])
    tone, top, low = part.pick(color, 0.012), part.pick(cap, 0.012), part.pick(p.MUD_DARK, 0.012)
    part.loft(rings, lambda _r, s: top if 2 <= s <= 4 else low if s in (0, 6) else tone, smooth=False, bottom=True)


def upper(part, corners, low, height, holes=(), color=p.MUD, step=2.2):
    """The outside of a part that stands higher. It belongs to the roof that the game hides, so its windows have a dark back."""
    deep = 0.16
    for i in range(len(corners)):
        a, b = corners[i], corners[(i + 1) % len(corners)]
        length = math.dist(a, b)
        own = holes[i] if i < len(holes) else []
        with part.along(a, b, low):
            us = _marks(0, length, [v for o in own for v in (o.low, o.high)], step)
            zs = _marks(0, height, [v for o in own for v in (o.z, o.z + o.h)], step)
            for c, d in zip(us, us[1:]):
                for e, f in zip(zs, zs[1:]):
                    if not any(o.low < (c + d) / 2 < o.high and o.z < (e + f) / 2 < o.z + o.h for o in own):
                        part.face([(c, 0, e), (d, 0, e), (d, 0, f), (c, 0, f)], part.pick(color, 0.02))
            for o in own:
                _niche(part, o, deep, color)
                _dress(part, [o], deep)


def _marks(low, high, fixed, step):
    marks = sorted({round(v, 4) for v in (low, high, *fixed)})
    result = [marks[0]]
    for a, b in zip(marks, marks[1:]):
        count = max(1, round((b - a) / step))
        result += [a + (b - a) * i / count for i in range(1, count + 1)]
    return result


def _niche(part, o, deep, color):
    a, b, c, d = o.low, o.high, o.z, o.z + o.h
    part.face([(a, deep, c), (b, deep, c), (b, deep, d), (a, deep, d)], p.SOOT)
    for points in ([(a, 0, c), (b, 0, c), (b, deep, c), (a, deep, c)], [(a, 0, c), (a, deep, c), (a, deep, d), (a, 0, d)], [(b, deep, c), (b, 0, c), (b, 0, d), (b, deep, d)], [(a, 0, d), (a, deep, d), (b, deep, d), (b, 0, d)]):
        part.face(points, color)
