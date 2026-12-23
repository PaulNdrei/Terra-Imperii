"""The signs of the Punic stones, and the column with two scrolls."""

import math

from . import palette as p
from .line import slab


def tanit(part, x, y, z, size=0.6, color=p.CARVED, thick=0.03, plate=p.SANDSTONE):
    """The sign of Tanit on a plate of stone with a small gable: a wide triangle, a bar and a disc.

    It is a sign, not a doll, so the disc rests on the bar, and nothing looks like a face or hands.
    """
    s = size
    with part.placed(x, y, z):
        if plate:
            slab(part, [(-0.56 * s, -0.12 * s), (0.56 * s, -0.12 * s), (0.56 * s, 1.0 * s), (0, 1.34 * s), (-0.56 * s, 1.0 * s)], -0.045, 0.01, plate)
        with part.placed(0, -0.045 if plate else 0, 0):
            slab(part, [(-0.4 * s, 0), (0.4 * s, 0), (0.025 * s, 0.46 * s), (-0.025 * s, 0.46 * s)], -thick, 0.01, color)
            slab(part, [(-0.42 * s, 0.46 * s), (0.42 * s, 0.46 * s), (0.42 * s, 0.53 * s), (-0.42 * s, 0.53 * s)], -thick, 0.01, color)
            disc(part, 0, 0, 0.7 * s, 0.17 * s, color, thick)


def disc(part, x, y, z, r, color, thick=0.03, sides=10):
    slab(part, [(x + math.cos(a) * r, z + math.sin(a) * r) for a in (math.tau * i / sides for i in range(sides))], y - thick, y + 0.01, color)


def crescent(part, x, y, z, r, color=p.GOLD, below=p.GOLD, thick=0.04):
    """The moon over the disc of the sun. The points of the moon look down."""
    slab_of_moon = []
    count = 6
    for k in range(count):
        a, b = math.radians(-20 + 220 * k / count), math.radians(-20 + 220 * (k + 1) / count)

        def inner(t):
            return (math.cos(t) * r * 0.86, math.sin(t) * r * 0.62 + r * 0.02)

        def outer(t):
            return (math.cos(t) * r, math.sin(t) * r)

        slab_of_moon.append([inner(a), outer(a), outer(b), inner(b)])
    with part.placed(x, y, z):
        for piece in slab_of_moon:
            slab(part, piece, -thick, 0.01, color)
        if below:
            disc(part, 0, 0, -0.02 * r, r * 0.4, below, thick)


def floor_sign(part, x, y, z, size=0.7, color=p.CHIP):
    """The sign of Tanit in white chips at a door, as in a house of Kerkouane. People read it when they come in."""
    s, lift = size, 0.007
    r = [(x + math.cos(a) * 0.15 * s, y + 0.8 * s + math.sin(a) * 0.15 * s, z + lift) for a in (math.tau * i / 8 for i in range(8))]
    with part.solid():
        part.face([(x - 0.32 * s, y, z + lift), (x + 0.32 * s, y, z + lift), (x + 0.04 * s, y + 0.5 * s, z + lift), (x - 0.04 * s, y + 0.5 * s, z + lift)], color)
        part.face([(x - 0.38 * s, y + 0.53 * s, z + lift), (x + 0.38 * s, y + 0.53 * s, z + lift), (x + 0.38 * s, y + 0.61 * s, z + lift), (x - 0.38 * s, y + 0.61 * s, z + lift)], color)
        part.face(r, color)


def column(part, x, y, z, h=2.6, r=0.16, color=p.LIME, scroll=p.BLUE, sides=9, turn=0.0, band=None):
    """A slim column under two scrolls that roll to the sides."""
    head = r * 1.7
    eye = r * 0.36
    shade = part.pick(color, 0.015)
    part.box(x, y, z, r * 2.9, r * 2.9, r * 0.5, p.SANDSTONE, bevel=0.0)
    part.lathe(x, y, z, [(r * 1.3, r * 0.5), (r * 1.3, r * 0.85), (r, r * 1.05), (r * 0.82, h - head - r * 0.5)], lambda *_: shade, sides=sides, top=False)
    part.lathe(x, y, z + h - head - r * 0.55, [(r * 1.0, 0), (r * 1.0, r * 0.35)], band or p.RED, sides=sides, smooth=False, bottom=True)
    with part.placed(x, y, z + h - head - r * 0.2, turn=turn):
        for side in (-1, 1):
            part.rod((side * r * 1.05, -r * 0.95, r * 0.95), (side * r * 1.05, r * 0.95, r * 0.95), r * 0.8, color, sides=8, end_color=scroll)
            # A light eye in the middle, so that the end reads as a scroll and not as a ball.
            for y, flip in ((-r * 0.98, 1), (r * 0.98, -1)):
                c, m = side * r * 1.05, r * 0.95
                part.face([(c - eye, y, m), (c, y, m - eye), (c + eye, y, m), (c, y, m + eye)][::flip], color)
        slab(part, [(-r * 0.5, 0), (r * 0.5, 0), (r * 0.9, r * 1.2), (-r * 0.9, r * 1.2)], -r * 0.9, r * 0.9, shade)
        part.box(0, 0, r * 1.45, r * 3.9, r * 2.3, r * 0.45, color, bevel=0.0, bottom=True)

