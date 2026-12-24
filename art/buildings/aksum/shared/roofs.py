"""Flat roofs: beams, an edge of flat gray stones, and beaten earth on top."""

import math

from . import palette as p, walls

WOOD, EDGE, RISE = 0.13, 0.08, 0.13
UP = WOOD + EDGE + RISE - 0.05  # from the top of the walls to the floor of the roof


def flat(part, rooms, corners, z, heads=0.62, out=0.26, open=(), color=None, spouts=(), ceiling=True, slab=0.8):
    """A roof on walls with the height z. rooms are rectangles that fill the outline `corners`.

    open lists the sides that touch a higher wall, so they have no edge. spouts holds (side, place) of the pipes for the rain.
    """
    for x0, y0, x1, y1 in rooms if ceiling else ():
        part.face([(x0, y0, z + 0.02), (x0, y1, z + 0.02), (x1, y1, z + 0.02), (x1, y0, z + 0.02)], part.pick(p.BEAM[1]))
    sides = [i for i in range(len(corners)) if i not in open]
    for i in sides:
        a, b = corners[i], corners[(i + 1) % len(corners)]
        length = math.dist(a, b)
        with part.along(a, b, z):
            part.box(length / 2, 0.06, 0, length + 0.05, 0.2, WOOD, p.BEAM, bevel=0.0, bottom=True)
            count = max(2, round(length / heads))
            for k in range(count if heads else 0):
                walls.head(part, length * (k + 0.5) / count, WOOD / 2 - 0.02, 0.16, 0.2)
            pieces = max(1, round((length + out) / slab))
            marks = [-out * 0.9 + (length + out * 1.8) * (k + (part.rng.uniform(-0.2, 0.2) if 0 < k < pieces else 0)) / pieces for k in range(pieces + 1)]
            for s, t in zip(marks, marks[1:]):
                far = out + part.rng.uniform(-0.035, 0.035)
                part.box((s + t) / 2, 0.14 - far / 2, WOOD, t - s - 0.012, far + 0.28, EDGE + part.rng.uniform(-0.01, 0.012), p.SLATE, bevel=0.0, bottom=True)
            soft = [(-0.07, -0.07, WOOD + EDGE - 0.02), (length + 0.07, -0.07, WOOD + EDGE - 0.02), (length, 0, UP), (0, 0, UP)]
            part.face(soft, part.pick(color or p.ROOF, 0.02))
        for side, u in spouts:
            if side == i:
                with part.along(a, b, z):
                    part.box(u, -0.32, WOOD + 0.07, 0.2, 0.86, 0.05, p.WOOD, bevel=0.0, bottom=True)
                    for s in (-1, 1):
                        part.box(u + s * 0.09, -0.32, WOOD + 0.12, 0.05, 0.86, 0.09, p.WOOD, bevel=0.0)
    for x0, y0, x1, y1 in rooms:
        floor(part, x0, y0, x1, y1, z + UP, color or p.ROOF)


def floor(part, x0, y0, x1, y1, z, color, size=1.7):
    """A plain floor. A grid gives the soft shadow its points."""
    nx, ny = max(1, round((x1 - x0) / size)), max(1, round((y1 - y0) / size))
    shift = {(i, j): (part.rng.uniform(-0.22, 0.22) * (0 < i < nx), part.rng.uniform(-0.22, 0.22) * (0 < j < ny)) for i in range(nx + 1) for j in range(ny + 1)}

    def at(i, j):
        dx, dy = shift[i, j]
        return (x0 + (x1 - x0) * (i + dx) / nx, y0 + (y1 - y0) * (j + dy) / ny, z)

    for i in range(nx):
        for j in range(ny):
            part.face([at(i, j), at(i + 1, j), at(i + 1, j + 1), at(i, j + 1)], part.pick(color, 0.03))


def lean(part, x0, y0, x1, y1, z0, z1, rows=4, color=p.THATCH, poles=True):
    """A roof of straw that falls from the back (y1, z1) to the front (y0, z0), in thick rows. It lies on round poles."""
    length = math.hypot(y1 - y0, z1 - z0)
    angle = math.degrees(math.atan2(z1 - z0, y1 - y0))
    with part.placed((x0 + x1) / 2, y0, z0, tilt=angle):
        wide = x1 - x0
        if poles:
            count = max(2, round(wide / 0.9))
            for k in range(count + 1):
                x = (k / count - 0.5) * (wide - 0.3)
                part.rod((x, -0.12, -0.07), (x, length, -0.07), 0.05, p.STICKS, sides=5, end_color=p.PALE_WOOD[0])
        # One dark face under the whole roof, so no light shows between the bundles.
        low = [(-wide / 2, 0.0, -0.02), (wide / 2, 0.0, -0.02), (wide / 2, length, -0.02), (-wide / 2, length, -0.02)]
        part.face(low[::-1], p.OLD_THATCH[2])
        part.face([(u, v, 0.004) for u, v, _ in low], p.OLD_THATCH[0])
        for row in range(rows):
            y = length * row / rows
            pieces = max(3, round(wide / 0.24))
            half, tone = 0.5 * (row % 2), part.pick(color, 0.015)
            cuts = [0.0, *((k + half + part.rng.uniform(-0.25, 0.25)) / pieces for k in range(0 if half else 1, pieces)), 1.0]
            for k, (s, t) in enumerate(zip(cuts, cuts[1:])):
                x, w = ((s + t) / 2 - 0.5) * wide, (t - s) * wide
                lower = part.rng.uniform(-0.13, 0.07)
                a, b = y - 0.1 + lower, y + length / rows + 0.02
                shade = part.pick(tone, 0.04)
                with part.solid():  # a bundle is narrow at its end, so the edge of a row looks like straw
                    lift, end = part.rng.uniform(0.0, 0.022), w * 0.34
                    top = [(x - end, a, 0.09 + lift), (x + end, a, 0.09 + lift), (x + w / 2, a + 0.14, 0.1 + lift), (x + w / 2, b, 0.045 + lift), (x - w / 2, b, 0.045 + lift), (x - w / 2, a + 0.14, 0.1 + lift)]
                    base = [(q[0], q[1], -0.012) for q in top]
                    part.face(top, shade)
                    for i, j in ((0, 1), (1, 2), (5, 0)):
                        part.face([base[i], base[j], top[j], top[i]], tuple(v * 0.78 for v in shade))
                    if k in (0, len(cuts) - 2):
                        for i, j in ((4, 5),) if k == 0 else ((2, 3),):
                            part.face([base[i], base[j], top[j], top[i]], tuple(v * 0.8 for v in shade))
                    if row == rows - 1:
                        part.face([base[3], base[4], top[4], top[3]], shade)
