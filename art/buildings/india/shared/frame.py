"""Timber: the railing with lens-shaped bars, painted pillars with a bell on top, and plain posts."""

import math

from . import palette as p
from .shapes import disc


def railing(part, points, z=0.0, height=1.0, color=None, step=0.75, bars=3, medals=False):
    """The railing of a holy place (vedika): square posts, bars like a lens between them, and a round beam on top."""
    color = color or p.TIMBER
    for n, (a, b) in enumerate(zip(points, points[1:])):
        length = math.dist(a, b)
        count = max(1, round(length / step))
        with part.along(a, b, z):
            for k in range(0 if n == 0 else 1, count + 1):
                x = length * k / count
                part.box(x, 0, 0, 0.17, 0.17, height, color, bevel=0.0)
                for side in (-1, 1) if medals else ():
                    with part.placed(x, side * 0.091, height * 0.5, turn=0 if side < 0 else 180):
                        part.face([(math.cos(m * math.tau / 8) * 0.068, 0, math.sin(m * math.tau / 8) * 0.068) for m in range(8)], p.GOLD)
            tall = height / (bars + 0.6)
            for row in range(bars):
                middle = tall * (row + 0.75)
                h, w = tall * 0.43, 0.055
                shade = part.pick(color)
                part.loft([[(x, -w, middle), (x, 0, middle - h), (x, w, middle), (x, 0, middle + h)] for x in (0.05, length - 0.05)], lambda *_, shade=shade: shade, smooth=False)
            ring = [(-0.14, 0), (0.14, 0), (0.14, 0.09), (0.07, 0.17), (-0.07, 0.17), (-0.14, 0.09)]
            shade = part.pick(color)
            part.loft([[(x, u, height + h) for u, h in ring] for x in (-0.09, length + 0.09)], lambda *_, shade=shade: shade, smooth=False, bottom=True)


def pillar(part, x, y, z, h, r=0.13, color=None, foot=True, fine=True):
    """An eight-sided post in a pot, with a bell of lotus leaves and a block that carries the beam. h is its whole height."""
    shade = part.pick(color or p.RED, 0.02)
    low = 0.0
    if foot:
        part.lathe(x, y, z, [(r * 1.3, 0), (r * 2.0, r * 0.8), (r * 1.9, r * 1.4), (r * 1.15, r * 2.0)], part.pick(p.SANDSTONE, 0.02), sides=8)
        low = r * 1.7
    bell = r * 2.6
    part.lathe(x, y, z + low, [(r, 0), (r * 0.84, h - low - bell - r)], lambda *_: shade, sides=8, smooth=False, top=False)
    if fine:
        part.lathe(x, y, z + h - bell - r, [(r * 0.84, 0), (r * 1.7, r * 0.5), (r * 1.6, r * 1.1), (r * 0.95, r * 2.2), (r * 1.25, r * 2.35), (r * 1.25, r * 2.6)], p.GOLD, sides=8)
    else:
        part.lathe(x, y, z + h - bell - r, [(r * 0.84, 0), (r * 1.5, bell)], lambda *_: shade, sides=8, smooth=False)
    part.box(x, y, z + h - r, r * 3.4, r * 3.4, r, p.TIMBER, bevel=0.0, bottom=True)


def post(part, x, y, z, h, size=0.15, color=None, brace=0.0, turn=0.0, stone=True):
    """A plain post on a flat stone. brace adds two short arms along x that carry the beam."""
    with part.placed(x, y, z, turn=turn):
        if stone:
            part.box(0, 0, 0, size * 2.1, size * 2.1, 0.1, p.STONE, bevel=0.0)
        part.box(0, 0, 0.09 if stone else 0, size, size, h - (0.09 if stone else 0), color or p.TIMBER, bevel=0.0)
        for side in (-1, 1) if brace else ():
            part.beam((side * size * 0.3, 0, h - brace), (side * brace, 0, h - 0.05), size * 0.62, size * 0.62, color or p.TIMBER)


def ladder(part, foot, head, width=0.42, steps=7):
    """Two poles of bamboo with rungs."""
    for side in (-0.5, 0.5):
        part.rod((foot[0] + side * width, foot[1], foot[2]), (head[0] + side * width, head[1], head[2]), 0.035, p.BAMBOO, sides=5)
    for i in range(1, steps):
        x, y, z = (a + (b - a) * i / steps for a, b in zip(foot, head))
        part.beam((x - width / 2, y, z), (x + width / 2, y, z), 0.04, 0.04, p.PALE_TIMBER, ends=False)


def stand(part, x, y, z, r=0.2):
    """A ring of straw on the floor that holds a pot with a round foot. Its top is 0.08 m high."""
    part.lathe(x, y, z, [(r * 1.05, 0), (r * 1.1, 0.05), (r * 0.8, 0.08)], p.OLD_THATCH, sides=8, smooth=False, top=False)
    disc(part, x, y, z + 0.07, r * 0.85, p.SOOT, 8)
