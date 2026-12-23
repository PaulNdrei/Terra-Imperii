"""Walls of mud brick on a base of limestone. They follow any line, so a house can have rooms around an open court."""

import math

from mathutils import Vector

from kit import joinery
from kit.walls import _block, _miter, _reveal, _side, gap, partition, rectangle  # noqa: F401  the scripts use some of them

from . import palette as g

THICK = 0.36
BASE = 0.62  # the height of the stone under the brick

STREET = [(BASE, g.LIMESTONE[0]), (9, g.MUD)]
COURT = [(0.75, g.LIMESTONE[1]), (9, g.MUD_PALE)]
PLAIN = [(9, g.PLASTER)]
RED_ROOM = [(0.22, g.BLACK), (0.34, g.YELLOW), (9, g.RED)]
YELLOW_ROOM = [(0.3, g.PLASTER), (0.42, g.RED), (9, g.YELLOW)]


def door(u, w=1.1, h=2.05, z=0.1, leaves=1, color=None, trim=None, step=True, open=86):
    """A gap that `run` and `inner` fill with a door. leaves=0 leaves only the frame."""
    hole = gap(u, w, h, z)
    hole.kind = "greek door"
    hole.style = dict(leaves=leaves, color=color or g.WOOD, trim=trim or g.DARK_WOOD, step=step, open=open)
    return hole


def window(u, w=0.62, h=0.55, z=1.75, shutter=None):
    """Small and high, because the street must not look into a Greek house."""
    hole = gap(u, w, h, z)
    hole.kind = "greek window"
    hole.style = dict(shutter=shutter)
    return hole


def run(part, points, height, openings, outside=STREET, inside=PLAIN, thick=THICK, step=2.3, closed=False, cut=g.CUT, base=True, cap=(True, True)):
    """A wall along the points. They turn left, seen from above, so the outside is on the right of the way.

    openings has a list for each side. cap says which free end needs a face. A cap that another wall hides costs nothing.
    """
    sides = len(points) if closed else len(points) - 1
    for i in range(sides):
        a, b = points[i], points[(i + 1) % len(points)]
        length = math.dist(a, b)
        start = _miter(points[i - 1], a, b) * thick if closed or i > 0 else 0.0
        end = _miter(a, b, points[(i + 2) % len(points)]) * thick if closed or i < sides - 1 else 0.0
        holes = openings[i] if i < len(openings) else []
        with part.along(a, b):
            _side(part, 0, 0, length, height, holes, outside, step, True)
            with part.indoors():
                _side(part, thick, start, length - end, height, holes, inside, step * 1.2, False)
                part.face([(0, 0, height), (length, 0, height), (length - end, thick, height), (start, thick, height)], part.pick(cut, 0.03))
            for o in holes:
                _reveal(part, o, thick, outside[-1][1])
                _dress(part, o, thick)
            if not closed:
                for x, flip, wanted in ((0, 1, i == 0 and cap[0]), (length, -1, i == sides - 1 and cap[1])):
                    if wanted:
                        part.face([(x, thick, 0), (x, 0, 0), (x, 0, height), (x, thick, height)][::flip], part.pick(outside[-1][1], 0.02))
            if base:
                _base(part, length, holes, not closed and i == 0, not closed and i == sides - 1)


def _base(part, length, holes, first, last, tall=BASE, out=0.05):
    """Large blocks in one row, with a flat line of stone on them. The brick above stays dry."""
    marks = [-out if not first else 0.0, *(v for o in sorted(holes, key=lambda o: o.u) if o.z < tall for v in (o.low - 0.1, o.high + 0.1)), length + (out if not last else 0.0)]
    for low, high in zip(marks[::2], marks[1::2]):
        if high - low < 0.2:
            continue
        count = max(1, round((high - low) / 1.5))
        cuts = [low + (high - low) * (k + (part.rng.uniform(-0.12, 0.12) if 0 < k < count else 0)) / count for k in range(count + 1)]
        for p, q in zip(cuts, cuts[1:]):
            _block(part, p + 0.006, q - 0.006, out + part.rng.uniform(-0.008, 0.012), tall * part.rng.uniform(0.96, 1.03), g.LIMESTONE)


def _dress(part, o, thick):
    if o.kind == "greek door":
        style = dict(o.style)
        leaves = style.pop("leaves")
        if leaves:
            joinery.door(part, o, thick, leaves=leaves, **{**style, "step": False})
        else:
            joinery.frame(part, o, thick, style["trim"], wide=0.16, out=0.07)
        if style["step"]:
            part.box(o.u, -0.2, 0, o.w + 0.5, 0.5, max(0.1, o.z), g.LIMESTONE, bevel=0.04)
    elif o.kind == "greek window":
        part.box(o.u, 0.03, o.z + o.h, o.w + 0.3, 0.16, 0.11, g.DARK_WOOD, bevel=0.0, bottom=True)
        part.box(o.u, 0.02, o.z - 0.08, o.w + 0.24, 0.2, 0.09, g.LIMESTONE, bevel=0.0, bottom=True)
        for k in (-1, 1):
            part.box(o.u + k * o.w / 6, thick * 0.4, o.z, 0.05, 0.05, o.h, g.DARK_WOOD, bevel=0.0)
        if o.style["shutter"]:
            with part.placed(o.low, -0.035, o.z, turn=16):
                part.box(-o.w / 2, 0, 0, o.w, 0.045, o.h, o.style["shutter"], bevel=0.0, bottom=True)
                part.box(-o.w / 2, -0.04, o.h * 0.42, o.w * 0.9, 0.04, 0.08, g.DARK_WOOD, bevel=0.0, bottom=True)
        middle = part.frame @ Vector((o.u, thick * 0.75, o.z + o.h / 2))
        part.windows.append((middle, part.frame.to_3x3() @ Vector((0, -1, 0)), o.w, o.h))


def inner(part, a, b, height, openings=(), bands=PLAIN, thick=0.24, step=2.2):
    """A wall between two rooms, or between a room and the court."""
    partition(part, a, b, height, list(openings), bands, thick, step, g.CUT)
    length = math.dist(a, b)
    with part.along(a, b), part.placed(0, -thick / 2, 0), part.indoors():
        for o in openings:
            if o.kind == "greek door":
                _dress(part, o, thick)
    return length


def coping(part, points, height, thick=THICK, color=None):
    """Flat stones or tiles on a low wall."""
    for a, b in zip(points, points[1:]):
        length = math.dist(a, b)
        count = max(1, round(length / 1.0))
        with part.along(a, b):
            for k in range(count):
                part.box(length * (k + 0.5) / count, thick / 2, height - 0.01, length / count - 0.015, thick + 0.16, 0.09 + part.rng.uniform(0, 0.015), color or g.COVERS, bevel=0.0, bottom=True)


def worn(part, a, b, u, z, rows=3, wide=3):
    """Bricks that show where the wall is worn."""
    with part.along(a, b):
        for row in range(rows):
            count = max(1, wide - abs(row - rows // 2))
            for i in range(count):
                x = u + (0.19 if row % 2 else 0) + (i - count / 2) * 0.42
                part.box(x, 0.02, z + row * 0.17, 0.4, 0.07, 0.15, g.BRICKS, bevel=0.0, bottom=True)
