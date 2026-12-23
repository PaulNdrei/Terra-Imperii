"""Walls of woven branches and clay between oak posts, and fences."""

import math

from kit import walls as kit

from . import palette as p

door, gap, window, rectangle = kit.door, kit.gap, kit.window, kit.rectangle
THICK = 0.24
FOOT = [(0.4, p.DAUB_DARK), (9, p.DAUB)]


def daub(part, corners, height, holes, outside=None, inside=None, thick=THICK, every=1.7, posts=True):
    """The walls of a house. Oak posts stand in them, and each side of a corner has one."""
    kit.enclosure(part, corners, height, holes, outside or FOOT, inside or [(9, p.CREAM)], thick=thick, step=0.95, cut=p.CUT)
    if posts:
        for n, (a, b) in enumerate(zip(corners, corners[1:] + corners[:1])):
            length = math.dist(a, b)
            count = max(1, round(length / every))
            used = holes[n] if n < len(holes) else []
            with part.along(a, b):
                for i in range(count):
                    u = length * i / count
                    if any(o.low - 0.24 < u < o.high + 0.24 for o in used):
                        continue
                    part.rod((u, 0.05, 0), (u, 0.05, height + 0.045), 0.105, p.OAK, sides=6, end_color=p.PALE_OAK[0])


def shutter(u, w=0.55, h=0.55, z=1.05, color=p.RED):
    return window(u, w, h, z, shutter=color, trim=p.OAK[0], sill=False)


def bare(part, a, b, u, z, wide=0.8, rows=5):
    """The clay fell off here, and the woven branches show."""
    with part.along(a, b):
        for row in range(rows):
            w = wide * (1 - 0.28 * abs(row - (rows - 1) / 2) / rows * 2) + part.rng.uniform(-0.06, 0.06)
            count = max(2, round(w / 0.24))
            for i in range(count):
                deep = 0.05 if (i + row) % 2 else 0.028
                part.box(u - w / 2 + w * (i + 0.5) / count, 0.0, z + row * 0.1, w / count + 0.01, deep * 2, 0.085, p.WITHY, bevel=0.0, bottom=True)


def woven(part, a, b, height, bay=0.62, row=0.17, base=0.05, stake=0.04, over=0.16, thick=0.05):
    """Branches that go before one stake and behind the next, from a to b. It is a fence, or a wall with no clay yet."""
    length = math.dist(a, b)
    if length < 0.2:
        return
    count, rows = max(1, round(length / bay)), max(1, round((height - base) / row))
    with part.along(a, b):
        for i in range(count + 1):
            part.box(length * i / count, 0, 0, stake * 2, stake * 2, height + over + part.rng.uniform(-0.05, 0.05), p.OAK, bevel=0.0, taper=0.8)
        for r in range(rows):
            z, tall = base + r * (height - base) / rows, (height - base) / rows - 0.018
            for i in range(count):
                side = 0.055 if (i + r) % 2 else -0.055
                x0, x1, shade = length * i / count, length * (i + 1) / count, part.pick(p.WITHY, 0.06)
                with part.solid():
                    front = [(x0, side - thick / 2, z), (x1, -side - thick / 2, z), (x1, -side - thick / 2, z + tall), (x0, side - thick / 2, z + tall)]
                    back = [(x, y + thick, h) for x, y, h in front]
                    part.face(front, shade)
                    part.face(back[::-1], shade)
                    part.face([front[3], front[2], back[2], back[3]], shade)


def fence(part, points, height=0.95, **style):
    for a, b in zip(points, points[1:]):
        woven(part, a, b, height, **style)


def screen(part, points, height, thick=0.22, outside=None, inside=None, every=1.9):
    """A free wall of clay along a line, with posts and a cap of straw against the rain."""
    outside, inside = outside or FOOT, inside or FOOT
    for a, b in zip(points, points[1:]):
        length = math.dist(a, b)
        with part.along(a, b):
            kit._side(part, 0, 0, length, height, [], outside, 1.0, True)
            kit._side(part, thick, 0, length, height, [], inside, 1.0, False)
            count = max(1, round(length / every))
            for i in range(count):
                part.rod((length * i / count, -0.02, 0), (length * i / count, -0.02, height), 0.09, p.OAK, sides=5)
            pieces = max(1, round(length / 0.8))
            rings = []
            for i in range(pieces + 1):
                x, w = -0.05 + (length + 0.1) * i / pieces, 0.3 + part.rng.uniform(-0.025, 0.025)
                m = thick / 2
                rings.append([(x, m - w, height - 0.09), (x, m + w, height - 0.09), (x, m + w, height + 0.03), (x, m, height + 0.27), (x, m - w, height + 0.03)])
            part.loft(rings, lambda *_: part.pick(p.THATCH, 0.05), smooth=False, bottom=True)
