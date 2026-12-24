"""Walls of mud, brick and lime, doors of two leaves, and windows with a pointed arch."""

import math

from mathutils import Vector

from kit import joinery, walls as kit

from . import palette as p
from .shapes import ogee, strip

gap, rectangle, Opening = kit.gap, kit.rectangle, kit.Opening
THICK = 0.26
MUD_ROOM = [(9, p.MUD_ROOM)]
LIME_ROOM = [(9, p.LIME_ROOM)]


def mud(height=2.4, foot=0.36):
    """Mud on woven bamboo. The foot takes the rain, so it is darker."""
    return [(foot, p.MUD_FOOT), (height * 0.62, p.MUD), (99, tuple(v * 1.03 for v in p.MUD))]


def lime(foot=0.5):
    """Lime over brick, with a red line that keeps the dirt away from the white."""
    return [(foot, p.BRICK[0]), (foot + 0.13, p.RED[0]), (99, p.LIME)]


def brick(height=2.6, step=0.26):
    """Burnt brick in courses of two tones."""
    return [*((step * (k + 1), p.BRICK[k % 2]) for k in range(math.ceil(height / step))), (99, p.BRICK[0])]


def door(u, w=1.2, h=2.05, z=0.0, color=None, open=82, lintel=True):
    return Opening(u, w, h, z, "leaf door", False, dict(color=color, open=open, lintel=lintel))


def arch(u, w=0.8, h=1.0, z=1.0, color=None, bars=2):
    """A window with a pointed arch of wood, two bars and a low railing."""
    return Opening(u, w, h, z, "arch window", True, dict(color=color, bars=bars))


def grille(u, w=0.7, h=0.5, z=1.5, color=None):
    """A square hole with a net of wood, for the air of a store."""
    return Opening(u, w, h, z, "grille", False, dict(color=color))


def house(part, corners, height, holes, outside=None, inside=None, thick=THICK, step=1.3):
    holes = [list(one) for one in holes]
    kit.enclosure(part, corners, height, holes, outside or mud(height), inside or MUD_ROOM, thick, step, p.CUT)
    for n, (a, b) in enumerate(zip(corners, corners[1:] + corners[:1])):
        with part.along(a, b):
            for o in holes[n] if n < len(holes) else []:
                dress(part, o, thick)


def open_house(part, line, height, holes=(), outside=None, inside=None, thick=THICK, step=1.4):
    """Walls along a line that leaves one side open. The line turns left. holes has a list for each wall."""
    outside, inside, last = outside or mud(height), inside or MUD_ROOM, len(line) - 2
    for n, (a, b) in enumerate(zip(line, line[1:])):
        length, mine = math.dist(a, b), holes[n] if n < len(holes) else []
        start, end = (thick if n else 0.0), (thick if n < last else 0.0)
        with part.along(a, b):
            kit._side(part, 0, 0, length, height, mine, outside, step, True)
            with part.indoors():
                kit._side(part, thick, start, length - end, height, mine, inside, step * 1.3, False)
                part.face([(0, 0, height), (length, 0, height), (length - end, thick, height), (start, thick, height)], p.CUT)
            for o in mine:
                kit._reveal(part, o, thick, outside[-1][1])
                dress(part, o, thick)
            for x, flip, wanted in ((0, 1, n == 0), (length, -1, n == last)):
                if wanted:
                    part.face([(x, thick, 0), (x, 0, 0), (x, 0, height), (x, thick, height)][::flip], part.pick(outside[-1][1]))


def inner(part, a, b, height, openings=(), bands=None, thick=0.18):
    kit.partition(part, a, b, height, list(openings), bands or MUD_ROOM, thick, 1.5, p.CUT)
    with part.along(a, b), part.placed(0, -thick / 2, 0), part.indoors():
        for o in openings:
            dress(part, o, thick)


def dress(part, o, thick):
    """The wood of an opening, in the frame of its wall."""
    if o.kind == "leaf door":
        _leaves(part, o, thick)
    elif o.kind == "arch window":
        color = o.style["color"] or p.TIMBER
        half, rise = o.w / 2, min(o.w / 2, o.h * 0.5)
        line = [(o.u + x, o.z + z) for x, z in ogee(half, rise, o.w > 1, o.h - rise)]
        strip(part, line, 0.1, -0.09, 0.05, color)
        part.box(o.u, -0.03, o.z - 0.09, o.w + 0.36, 0.24, 0.1, color, bevel=0.0, bottom=True)
        for k in range(o.style["bars"]):
            part.box(o.low + o.w * (k + 1) / (o.style["bars"] + 1), thick * 0.4, o.z, 0.05, 0.05, o.h * 0.97, color, bevel=0.0)
        part.box(o.u, thick * 0.4, o.z + o.h * 0.34, o.w, 0.07, 0.07, color, bevel=0.0, bottom=True)
        _light(part, o, thick)
    elif o.kind == "grille":
        color = o.style["color"] or p.TIMBER
        for x in (o.low - 0.03, o.high + 0.03):
            part.box(x, 0.03, o.z - 0.05, 0.1, 0.17, o.h + 0.1, color, bevel=0.0, bottom=True)
        for z in (o.z - 0.09, o.z + o.h - 0.01):
            part.box(o.u, 0.03, z, o.w + 0.24, 0.2, 0.1, color, bevel=0.0, bottom=True)
        for k in range(3):
            part.box(o.low + o.w * (k + 1) / 4, thick * 0.35, o.z, 0.045, 0.045, o.h, color, bevel=0.0)
        part.box(o.u, thick * 0.35, o.z + o.h * 0.5 - 0.02, o.w, 0.06, 0.045, color, bevel=0.0, bottom=True)
        _light(part, o, thick)


def _light(part, o, thick):
    middle = part.frame @ Vector((o.u, thick * 0.75, o.z + o.h / 2))
    part.windows.append((middle, part.frame.to_3x3() @ Vector((0, -1, 0)), o.w, o.h))


def _leaves(part, o, thick):
    """Two leaves that stand open, so that the room shows. The beam over them is longer than the hole."""
    color = o.style["color"] or p.TIMBER
    for x in (o.low - 0.04, o.high + 0.04):
        part.box(x, thick / 2, o.z, 0.14, thick + 0.12, o.h, p.DARK_TIMBER, bevel=0.0)
    if o.style["lintel"]:
        part.box(o.u, thick / 2, o.z + o.h - 0.02, o.w + 0.6, thick + 0.16, 0.16, p.DARK_TIMBER, bevel=0.0, bottom=True)
    wide = o.w / 2 - 0.05
    for side in (1, -1):
        x = o.low + 0.03 if side > 0 else o.high - 0.03
        with part.placed(x, thick + 0.03, o.z + 0.02, turn=side * o.style["open"]):
            low, high = (0, wide) if side > 0 else (-wide, 0)
            joinery.planks(part, low, high, 0, o.h - 0.05, 0, 0.055, color, count=2, bar_color=p.DARK_TIMBER)


def yard(part, points, height=1.1, thick=0.24, bands=None, step=1.6, cap=None):
    """A low free wall with a round top."""
    bands, cap = bands or mud(height, 0.3), cap or p.MUD
    for n, (a, b) in enumerate(zip(points, points[1:])):
        way = [(q - m) / math.dist(a, b) for m, q in zip(a, b)]
        # Two walls that meet overlap, so the corner has no gap.
        more = [thick / 2 - 0.02 if joined else 0.0 for joined in (n > 0, n < len(points) - 2)]
        a, b = [m - w * more[0] for m, w in zip(a, way)], [m + w * more[1] for m, w in zip(b, way)]
        length = math.dist(a, b)
        with part.along(a, b), part.placed(0, -thick / 2, 0):
            kit._side(part, 0, 0, length, height, [], bands, step, True)
            kit._side(part, thick, 0, length, height, [], bands, step, False)
            for x, flip in ((0, 1), (length, -1)):
                part.face([(x, thick, 0), (x, 0, 0), (x, 0, height), (x, thick, height)][::flip], part.pick(bands[-1][1]))
            w, m = thick / 2 + 0.05, thick / 2
            ring = [(-w, -0.05), (w, -0.05), (w, 0.02), (w * 0.5, 0.1), (-w * 0.5, 0.1), (-w, 0.02)]
            shade = part.pick(cap, 0.03)
            part.loft([[(x, m + u, height + z) for u, z in ring] for x in (-0.05, length + 0.05)], lambda *_, shade=shade: shade, smooth=False, bottom=True)
