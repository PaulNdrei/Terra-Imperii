"""White walls with posts of sandstone, small windows with a grille of cedar, and blue doors.

The holes and the flat faces of the ground floor come from the kit. An upper floor belongs to the roof that the game
hides, so it has no rooms: its windows have a dark back.
"""

import math

from kit import walls as kit
from mathutils import Vector

from . import palette as p, signs
from .line import slab

THICK = 0.34
UPPER = 2.6  # the height of an upper floor
rectangle = kit.rectangle


def door(u, w=1.1, h=2.05, z=0.1, **style):
    return kit.Opening(u, w, h, z, "gap", False, dict(style, form=_door))


def window(u, w=0.55, h=0.7, z=1.45, **style):
    """Small, so that the sun stays out."""
    return kit.Opening(u, w, h, z, "gap", False, dict(style, form=_window))


def gap(u, w, h, z=0.0):
    return kit.Opening(u, w, h, z)


def _dress(part, holes, thick):
    for o in holes:
        style = dict(o.style)
        form = style.pop("form", None)
        if form:
            form(part, o, thick, **style)


def enclosure(part, corners, height, holes, outside=p.LIME, inside=None, thick=THICK, step=1.3, foot=1.15, posts=(0, 1, 2, 3), skip=()):
    """The ground floor. holes has a list for each side, skip holds (side, from, to) of the doors, and foot is the size of a stone."""
    inside = inside or [(0.75, p.RED_FLOOR[2]), (0.84, p.CHIP), (9, p.LIME)]
    kit.enclosure(part, corners, height, holes, [(9, outside)], inside, thick=thick, step=step, cut=p.CUT)
    for i, own in enumerate(holes):
        with part.along(corners[i], corners[(i + 1) % len(corners)]):
            _dress(part, own, thick)
            for o in own:
                if o.style.get("form") is _window:
                    middle = part.frame @ Vector((o.u, thick * 0.7, o.z + o.h / 2))
                    part.windows.append((middle, part.frame.to_3x3() @ Vector((0, -1, 0)), o.w, o.h))
    if foot:
        doors = [(i, o.low - 0.2, o.high + 0.2) for i, own in enumerate(holes) for o in own if o.z < 0.4]
        kit.plinth(part, corners, 0.34, out=0.05, stone=foot, color=p.RUBBLE, skip=[*doors, *skip])
    corner_posts(part, corners, height, posts)


def corner_posts(part, corners, height, which=(0, 1, 2, 3), base=0.34, rise=0.62):
    kit.quoins(part, corners, height, which, color=p.SANDSTONE, size=0.5, out=0.03, rise=rise, base=base, bevel=0.0)


def post(part, a, b, u, height, z=0.3, wide=0.72):
    """A post of the wall that the plaster leaves free: long stones that stand and lie in turn."""
    with part.along(a, b, z):
        at, row = 0.0, 0
        while at < height - 0.1:
            tall = min(0.34 if row % 2 else 0.72, height - at)
            part.box(u, 0.02, at, wide if row % 2 else 0.3, 0.1, tall - 0.012, p.SANDSTONE, bevel=0.0)
            at, row = at + tall, row + 1


def partition(part, a, b, height, holes=(), thick=0.2, step=1.6, bands=None):
    """A wall between two rooms. Its ends hide inside other walls."""
    kit.partition(part, a, b, height, list(holes), bands or [(0.75, p.RED_FLOOR[2]), (0.84, p.CHIP), (9, p.LIME)], thick=thick, step=step, cut=p.CUT)
    with part.along(a, b), part.placed(0, -thick / 2, 0), part.indoors():
        _dress(part, holes, thick)


def upper(part, corners, low, height, holes=(), color=p.LIME, step=2.4, posts=(0, 1, 2, 3)):
    """The outside of an upper floor, from the height `low`. A line of stone shows where it begins."""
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
    band = [Vector(c) for c in corners]
    for a, b in zip(band, band[1:] + band[:1]):
        with part.along(a, b, low - 0.06):
            part.box((b - a).length / 2, 0.02, 0, (b - a).length + 0.16, 0.2, 0.13, p.SANDSTONE[0], bevel=0.0, bottom=True)
    if posts:
        with part.placed(0, 0, low):
            corner_posts(part, corners, height, posts, base=0.08)


def _marks(low, high, fixed, step):
    marks = sorted({round(v, 4) for v in (low, high, *fixed)})
    result = [marks[0]]
    for a, b in zip(marks, marks[1:]):
        count = max(1, round((b - a) / step))
        result += [a + (b - a) * i / count for i in range(1, count + 1)]
    return result


def _niche(part, o, deep, color):
    """The sides and the dark back of a window without a room."""
    a, b, c, d = o.low, o.high, o.z, o.z + o.h
    part.face([(a, deep, c), (b, deep, c), (b, deep, d), (a, deep, d)], p.PITCH)
    for points in ([(a, 0, c), (b, 0, c), (b, deep, c), (a, deep, c)], [(a, 0, c), (a, deep, c), (a, deep, d), (a, 0, d)], [(b, deep, c), (b, 0, c), (b, 0, d), (b, deep, d)], [(a, 0, d), (a, deep, d), (b, deep, d), (b, 0, d)]):
        part.face(points, color)


def _door(part, o, thick, leaf=p.BLUE, trim=p.SANDSTONE, sign=p.PURPLE, open=84, step=True, leaves=1):
    """Two posts and a lintel, each one long stone. A store or a temple has a sign over the door."""
    wide = 0.2
    for x in (o.low - wide / 2 + 0.03, o.high + wide / 2 - 0.03):
        part.box(x, thick / 2 - 0.02, o.z, wide, thick + 0.12, o.h - 0.02, trim, bevel=0.0)
    full = o.w + wide * 2 + 0.16
    part.box(o.u, thick / 2 - 0.03, o.z + o.h - 0.03, full, thick + 0.18, 0.3, trim, bevel=0.024, bottom=True)
    part.box(o.u, 0.0, o.z + o.h + 0.265, full + 0.14, 0.34, 0.09, p.LIME, bevel=0.024, bottom=True)
    if sign:
        signs.disc(part, o.u, -0.1, o.z + o.h + 0.12, 0.09, sign, 0.03, sides=8)
        for side in (-1, 1):
            slab(part, [(o.u + side * 0.3 - 0.13, o.z + o.h + 0.09), (o.u + side * 0.3 + 0.13, o.z + o.h + 0.09), (o.u + side * 0.3 + 0.13, o.z + o.h + 0.145), (o.u + side * 0.3 - 0.13, o.z + o.h + 0.145)], -0.13, -0.09, sign)
    for n in range(leaves if leaf else 0):
        w, turn, x = o.w / leaves - 0.03, open if n == 0 else -open, o.low + 0.03 if n == 0 else o.high - 0.03
        with part.placed(x, thick * 0.62, o.z + 0.015, turn=turn):
            way = 1 if n == 0 else -1
            for k in range(3):
                part.box(way * w * (k + 0.5) / 3, 0, 0, w / 3 - 0.012, 0.055, o.h - 0.06, leaf, bevel=0.0, bottom=True)
            for level in (0.22, 0.74):
                part.box(way * w / 2, 0, o.h * level, w * 0.96, 0.12, 0.08, p.BRONZE, bevel=0.0, bottom=True)
    if step:
        part.box(o.u, -0.2, 0, o.w + 0.5, 0.52, max(0.08, o.z), p.SANDSTONE, bevel=0.035)


def _window(part, o, thick, bars=2, shutter=None, trim=p.SANDSTONE):
    """A lintel and a sill of stone, with a grille of cedar or with blue shutters."""
    part.box(o.u, 0.02, o.z + o.h - 0.01, o.w + 0.3, 0.15, 0.13, trim, bevel=0.0, bottom=True)
    part.box(o.u, 0.0, o.z - 0.09, o.w + 0.24, 0.2, 0.1, trim, bevel=0.0, bottom=True)
    y = min(thick * 0.45, 0.1)
    for k in range(bars):
        x = o.low + o.w * (k + 0.5) / bars
        part.beam((x, y, o.z), (x, y, o.z + o.h), 0.05, 0.05, p.CEDAR, ends=False, up=(0, 1, 0))
    if bars:
        part.beam((o.low, y, o.z + o.h * 0.52), (o.high, y, o.z + o.h * 0.52), 0.062, 0.05, p.CEDAR, ends=False)
    for side in (-1, 1) if shutter else ():
        with part.placed(o.low if side < 0 else o.high, -0.03, o.z + 0.02, turn=-side * part.rng.uniform(8, 24)):
            part.box(side * o.w / 4, 0, 0, o.w / 2, 0.045, o.h - 0.05, shutter, bevel=0.0, bottom=True)
