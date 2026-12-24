"""The timber frame that carries a Chinese roof: posts on stone feet, beams, and the brackets (dougong) under the eaves."""

import math

from . import palette as p
from .shapes import prism

BRACKET = 0.5  # the height of a bracket from the top of its post to the beam over it


def column(part, x, y, z, h, r=0.13, color=None, foot=True, sides=8):
    if foot:
        part.lathe(x, y, z, [(r * 1.9, 0), (r * 1.95, 0.07), (r * 1.4, 0.15)], p.STONE, sides=6, smooth=False)
    low = 0.13 if foot else 0.0
    shade = part.pick(color or p.RED, 0.03)
    part.lathe(x, y, z + low, [(r, 0), (r * 0.88, h - low)], lambda *_: shade, sides=sides)


def bracket(part, x, y, z, turn=0.0, wide=1.1, color=None, blocks=None):
    """One block, a bent arm and three small blocks, as the clay towers of the Han show them."""
    color, blocks = color or p.RED, blocks or p.WOOD
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, 0.27, 0.27, 0.17, blocks, bevel=0.0, taper=1.3, bottom=True)
        w = wide / 2
        arm = [(-w * 0.55, 0.13), (w * 0.55, 0.13), (w * 0.9, 0.2), (w, 0.32), (w, 0.36), (-w, 0.36), (-w, 0.32), (-w * 0.9, 0.2)]
        prism(part, arm, -0.075, 0.075, color)
        for k in (-1, 0, 1):
            part.box(k * (w - 0.1), 0, 0.35, 0.18, 0.2, 0.15, blocks, bevel=0.0, taper=1.25)


def reach(part, x, y, z, turn=0.0, out=0.75, color=None):
    """An arm that comes out of a wall and carries the eave. It looks to -y, and z is the height under the eave."""
    with part.placed(x, y, z, turn=turn):
        with part.placed(turn=90):
            # In this frame the wall is at x = 0 and the arm goes to -x.
            prism(part, [(-out, -0.24), (-out * 0.72, -0.36), (0.06, -0.62), (0.06, -0.3), (-out, -0.12)], -0.07, 0.07, color or p.RED)
        part.box(0, -out + 0.11, -0.15, 0.17, 0.2, 0.13, p.WOOD, bevel=0.0, taper=1.25, bottom=True)


def beam(part, a, b, z, wide=0.17, tall=0.2, color=None):
    part.beam((*a, z), (*b, z), wide, tall, color or p.RED)


def studs(part, a, b, marks, height, rails=(), color=None, base=0.0, wide=0.19, out=0.04, head=True, skip=()):
    """The posts and beams that show in the plane of a wall. marks are distances from a, skip holds (from, to) for doors."""
    color, length = color or p.RED, math.dist(a, b)
    with part.along(a, b):
        for u in marks:
            part.box(u, 0.06 - out / 2, base, wide, 0.12 + out, height - base + 0.03, color, bevel=0.0)
        if head:
            part.box(length / 2, 0.055 - out / 2, height - 0.2, length, 0.1 + out, 0.2, color, bevel=0.0, bottom=True)
        for z in rails:
            at = 0.0
            for low, high in [*sorted(skip), (length, length)]:
                if low - at > 0.1:
                    part.box((at + low) / 2, 0.05 - out / 2, z, low - at, 0.09 + out, 0.13, color, bevel=0.0, bottom=True)
                at = high


def rail(part, points, z, height=0.75, color=None, posts=1.3, cross=True):
    """A low fence of beams with slanting bars, for a veranda."""
    color = color or p.RED
    for a, b in zip(points, points[1:]):
        length = math.dist(a, b)
        count = max(1, round(length / posts))
        with part.along(a, b, z):
            for k in range(count + 1):
                part.box(length * k / count, 0, 0, 0.1, 0.1, height + 0.08, color, bevel=0.0)
            for level in (0.12, height * 0.62, height):
                part.box(length / 2, 0, level, length, 0.07, 0.07, color, bevel=0.0, bottom=True)
            for k in range(count if cross else 0):
                low, high = length * k / count + 0.05, length * (k + 1) / count - 0.05
                part.beam((low, 0, 0.19), (high, 0, height * 0.6), 0.045, 0.045, color, up=(0, 1, 0), ends=False)
