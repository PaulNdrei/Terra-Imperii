"""Pieces of road that a game can bend. Each piece is 4 m long and goes from y = 0 to y = -4.

All pieces of one road have the same points and the same stones at both ends, so any piece fits after
any other one. AGENTS.md says how to lay them along a path.
"""

import math
import random

from mathutils import Vector

from . import palette as c

LENGTH = 4.0
ROWS = 8


def make(model, draw, ends, far):
    """Adds Near1 to Near3, the piece End for the two ends of a road, and the cheap piece Far."""
    model.loop = LENGTH
    for n in range(1, 4):
        draw(model.piece(f"Near{n}"), n)
    ends(model.piece("End"))
    far(model.piece("Far"))


def wave(y, size=0.1):
    """The soft line of an edge. It has the same value at both ends of a piece."""
    t = math.tau * y / LENGTH
    return size * (math.sin(t + 0.6) + 0.5 * math.sin(2 * t + 2.0)) - size * (math.sin(0.6) + 0.5 * math.sin(2.0))


def bed(part, profile, rows=ROWS, length=LENGTH, rough=0.05, close=False):
    """The ground of the road. profile is a list of (x, height, color) from left to right."""
    grid = []
    for j in range(rows + 1):
        y, row = -length * j / rows, []
        free = 0 < j < rows
        narrow = math.sqrt(max(0.0, 1 - (j / rows) ** 2)) if close else 1.0
        for k, (x, z, color) in enumerate(profile):
            edge = k in (0, 1, len(profile) - 2, len(profile) - 1)
            shift = (wave(y) if edge else 0) * (1 if x > 0 else -1) + (part.rng.uniform(-rough, rough) if free else 0)
            row.append((Vector(((x + shift) * narrow, y, z + (part.rng.uniform(-0.008, 0.008) if free else 0) - (0.12 if close and j == rows else 0))), color))
        grid.append(row)
    for above, below in zip(grid, grid[1:]):
        for k in range(len(profile) - 1):
            corners = [above[k], below[k], below[k + 1], above[k + 1]]
            points = [p for p, _ in corners]
            if (points[1] - points[2]).length < 1e-4:
                corners = [corners[0], corners[1], corners[3]]
                points = [p for p, _ in corners]
            part.face(points, None, corner_colors=[color for _, color in corners])


def mix(a, b, k):
    return tuple(p + (q - p) * k for p, q in zip(a, b))


def stones(width, across, along, variant, seed=3):
    """A pattern of stones with no holes: each stone is the space around one point (a Voronoi cell).

    The rows near the two ends are the same in every variant, and the pattern repeats after each piece.
    """
    fixed, free = random.Random(seed), random.Random(seed * 100 + variant)
    dx, dy = width / across, LENGTH / along
    points = []
    for j in range(along):
        for i in range(across):
            shift = 0.25 if j % 2 else -0.25
            here, there = [(r.uniform(-0.27, 0.27), r.uniform(-0.25, 0.25)) for r in (fixed, free)]
            a, b = there if 1 < j < along - 2 else here
            points.append(((i + 0.5 + a + shift) * dx - width / 2, -(j + 0.5 + b) * dy))
    around = [(x, y + turn * LENGTH) for x, y in points for turn in (-1, 0, 1)]
    for x, y in points:
        cell = [(-width / 2, y - 1.5), (width / 2, y - 1.5), (width / 2, y + 1.5), (-width / 2, y + 1.5)]
        for px, py in around:
            if 0 < math.dist((x, y), (px, py)) < 2.2:
                cell = _cut(cell, px - x, py - y, (px * px + py * py - x * x - y * y) / 2)
        if len(cell) > 2:
            yield cell


def _cut(cell, a, b, limit):
    """Keeps the side of a line where a*x + b*y <= limit."""
    result = []
    for p, q in zip(cell[-1:] + cell[:-1], cell):
        dp, dq = a * p[0] + b * p[1] - limit, a * q[0] + b * q[1] - limit
        if (dp > 0) != (dq > 0):
            t = dp / (dp - dq)
            result.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
        if dq <= 0:
            result.append(q)
    return result


def slab(part, cell, low, high, color, gap=0.025, soft=0.05):
    """One flat stone with a sloping rim."""
    x, y = sum(p[0] for p in cell) / len(cell), sum(p[1] for p in cell) / len(cell)

    def ring(inset, z):
        points = []
        for px, py in cell:
            size = math.dist((px, py), (x, y))
            k = max(0.2, 1 - inset / max(size, 0.01))
            points.append((x + (px - x) * k, y + (py - y) * k, z))
        return points

    shade = part.pick(color, 0.05)
    part.loft([ring(gap, low), ring(gap + soft, high)], lambda *_: shade, smooth=False)


def grass(part, spots, size=0.2):
    """Small tufts at the edge of the road."""
    for x, y in spots:
        turn = part.rng.uniform(0, math.tau)
        for k in range(3):
            a, tall = turn + k * math.tau / 3 + part.rng.uniform(0, 0.7), size * part.rng.uniform(0.7, 1.2)
            dx, dy = math.cos(a) * 0.05, math.sin(a) * 0.05
            tip = (x + dy * 2 + part.rng.uniform(-0.05, 0.05), y - dx * 2, tall)
            shade = part.pick(c.LEAF, 0.06)
            with part.solid():
                part.face([(x - dx, y - dy, 0), (x + dx, y + dy, 0), tip], shade)
                part.face([(x + dx, y + dy, 0), (x - dx, y - dy, 0), tip], shade)


def pebbles(part, count, wide, length=LENGTH, z=0.03):
    for _ in range(count):
        s = part.rng.uniform(0.07, 0.17)
        part.lump(part.rng.uniform(-wide, wide), -part.rng.uniform(0.15, length - 0.15), z, (s, s, s * 0.55), c.STONE, sides=5, small=True)
