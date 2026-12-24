"""Yards, water in stone channels, stairs, and the three steps of a building site with walls of mud brick."""

import math

from kit import furniture, props, stages

from . import columns, palette as p, roofs


def yard(part, points, z=0.02, color=None, soft=2, rings=3):
    furniture.ground(part, points, z, color=color or p.EARTH, soft=soft, rings=rings)


def around(x0, y0, x1, y1, out=0.6):
    """The outline of a yard that is a little larger than a rectangle."""
    return [(x0 - out, y0 - out), (x1 + out, y0 - out), (x1 + out, y1 + out), (x0 - out, y1 + out)]


def paving(part, x0, y0, x1, y1, z, size=1.1, color=p.PALE_STONE):
    furniture.paving(part, x0, y0, x1, y1, z, size=size, colors=color)


def channel(part, a, b, z=0.0, wide=0.36, curb=0.16, high=0.15, block=1.5):
    """Water between two rows of stone, from a to b. Nothing goes under the ground, so the curbs stand on it."""
    length = math.dist(a, b)
    count = max(1, round(length / block))
    with part.along(a, b, z):
        for side in (-1, 1):
            for k in range(count):
                part.box(length * (k + 0.5) / count, side * (wide + curb) / 2, 0, length / count - 0.012, curb, high, p.PALE_STONE, bevel=0.0)
        pieces = max(1, round(length / 2.5))
        for k in range(pieces):
            u, v = length * k / pieces, length * (k + 1) / pieces
            part.face([(u, -wide / 2, high * 0.55), (v, -wide / 2, high * 0.55), (v, wide / 2, high * 0.55), (u, wide / 2, high * 0.55)], part.pick(p.WATER, 0.02))


def basin(part, x, y, z=0.0, w=1.3, d=1.3, high=0.24, curb=0.2, level=0.07):
    """A square basin of cut stone, as in the garden of Pasargadae."""
    for side in (-1, 1):
        part.box(x + side * (w - curb) / 2, y, z, curb, d, high, p.PALE_STONE, bevel=0.024)
        part.box(x, y + side * (d - curb) / 2, z, w - 2 * curb - 0.01, curb, high - 0.012, p.PALE_STONE, bevel=0.024)
    a, b, h = w / 2 - curb, d / 2 - curb, z + high - level
    part.face([(x - a, y - b, h), (x + a, y - b, h), (x + a, y + b, h), (x - a, y + b, h)], part.pick(p.WATER, 0.02))


def slab(part, x, y, z, w, d, high=0.24, color=p.PALE_STONE):
    """A flat stone over a channel. People walk on it."""
    part.box(x, y, z, w, d, high, color, bevel=0.03)


def stair(part, x, y, way, width, height, count, run=0.29, z=0.0, color=None):
    """A solid stair. It starts at (x, y) and goes up along `way`, a direction in degrees."""
    with part.placed(x, y, z, turn=way):
        for k in range(count):
            part.box(run * (k + 0.5), 0, 0, run + 0.004, width, height / count * (k + 1), color or p.PALE_STONE, bevel=0.0)


def ladder(part, foot, head, width=0.46, steps=7):
    """A ladder whose bars are as wide as its way needs. foot and head are (x, y, z)."""
    turn = math.degrees(math.atan2(head[1] - foot[1], head[0] - foot[0])) - 90
    far = math.dist(foot[:2], head[:2])
    with part.placed(*foot, turn=turn):
        furniture.ladder(part, (0, 0, 0), (0, far, head[2] - foot[2]), width, steps)


# --- the building site -----------------------------------------------------------------------------------


def marked(part, x0, y0, x1, y1, bases=(), r=0.15, bricks=None, pile=None, pit=None):
    """Stakes and ropes, bricks that dry in the sun, a pit of mud, and the first stones of the columns.

    bricks, pile and pit are their places, for a site where a stone stands in the usual place.
    """
    yard(part, around(x0, y0, x1, y1, 0.5), 0.03)
    stages.marked(part, x0 + 0.3, y0 + 0.3, x1 - 0.3, y1 - 0.3, pile=False, earth=False)
    x, y, w, d = (x0 + x1) / 2, (y0 + y1) / 2, x1 - x0, y1 - y0
    bx, by = bricks or (x - w * 0.22, y - d * 0.12)
    for i in range(5):
        for j in range(3):
            part.box(bx + i * 0.42, by + j * 0.3, 0.03, 0.34, 0.2, 0.12, p.BRICKS, bevel=0.0, jitter=0.02)
    hx, hy = pile or (x + w * 0.2, y + d * 0.14)
    for k in range(12):
        part.box(hx + (k % 4) * 0.36, hy, 0.03 + (k // 4) * 0.16, 0.34, 0.5, 0.15, p.BRICKS, bevel=0.0, jitter=0.015)
    px, py = pit or (x + w * 0.18, y - d * 0.2)
    part.lathe(px, py, 0.02, [(0.8, 0), (0.74, 0.15), (0.6, 0.16), (0.52, 0.07)], p.EARTH, sides=11, smooth=False, top=False, wobble=0.04)
    part.lathe(px, py, 0.03, [(0.58, 0.05), (0.15, 0.08)], p.SOIL, sides=11)
    for cx, cy in bases:
        columns.base(part, cx, cy, 0.03, r)


def site(part, x0, y0, x1, y1):
    """The ground of a building with walls on all sides."""
    yard(part, around(x0, y0, x1, y1, 0.3), 0.02)
    inside(part, x0, y0, x1, y1)


def inside(part, x0, y0, x1, y1):
    """Earth up to the corners of a room. A round yard alone leaves green corners inside the walls."""
    roofs.floor(part, x0 + 0.1, y0 + 0.1, x1 - 0.1, y1 - 0.1, 0.03, p.EARTH, 2.6)


def lintel(part, x, y, z, w, thick):
    """A beam of cedar over a gap with the width w, so that the beams of the roof have a wall under them. z is the top."""
    part.box(x, y, z - 0.255, w + 0.6, thick, 0.26, p.CEDAR, bevel=0.0, bottom=True)


def brick_walls(part, corners, height, share=1.0, doors=(), thick=0.4, bay=1.7, row=0.55, closed=True):
    """Courses of mud brick. A wall that is not ready ends in steps. doors holds (side, from, to)."""
    count = len(corners) if closed else len(corners) - 1
    for n in range(count):
        a, b = corners[n], corners[(n + 1) % len(corners)]
        length, at, spans = math.dist(a, b), 0.0, []
        for _side, low, high in sorted(d for d in doors if d[0] == n):
            spans.append((at, low))
            at = high
        spans.append((at, length))
        with part.along(a, b):
            for low, high in spans:
                if high - low < 0.2:
                    continue
                pieces = max(1, round((high - low) / bay))
                step = (high - low) / pieces
                for i in range(pieces):
                    tall = height * (share * part.rng.uniform(0.68, 1.14) if share < 1 else 1.0)
                    rows = max(2, round(tall / row))
                    for k in range(rows):
                        shift = 0.018 if k % 2 else 0.0
                        part.box(low + (i + 0.5) * step, thick / 2, tall * k / rows, step - 0.01, thick - shift * 2, tall / rows - 0.01, p.BRICKS, bevel=0.0)


def beams(part, x0, y0, x1, y1, z, share=0.55, step=0.95):
    """Beams of cedar over the walls, and the first branches of the roof on them."""
    count = max(2, round((x1 - x0) / step))
    for k in range(count + 1):
        x = x0 + 0.1 + (x1 - x0 - 0.2) * k / count
        part.box(x, (y0 + y1) / 2, z - 0.012, 0.15, y1 - y0 + 0.5, 0.16, p.CEDAR, bevel=0.0, bottom=True)
    lines = max(1, round((y1 - y0) * share / 0.34))
    for k in range(lines if share else 0):
        y = y1 - 0.34 * (k + 0.5)
        part.box((x0 + x1) / 2 + part.rng.uniform(-0.08, 0.08), y, z + 0.145, x1 - x0 + 0.1, 0.3, 0.06, p.REED, bevel=0.0, bottom=True)


def scaffold(part, a, b, height):
    stages.boards(part, a, b, height)


def heaps(part, x, y):
    """Bricks, a basket of mud and beams that wait."""
    for k in range(9):
        part.box(x - 0.5 + (k % 3) * 0.36, y, 0.03 + (k // 3) * 0.16, 0.34, 0.55, 0.15, p.BRICKS, bevel=0.0, jitter=0.015)
    props.basket(part, x + 0.85, y - 0.1, 0.03, 0.55, fill=[p.SOIL[0]], count=3)
    for k in range(4):
        part.rod((x - 0.7, y + 0.8 + k * 0.2, 0.12), (x + 1.2, y + 0.82 + k * 0.2, 0.12), 0.09, p.CEDAR, sides=6, end_color=p.PALE_WOOD[0])
