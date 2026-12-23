"""Columns and carved stone: Doric on the outside, Ionic inside, and the herm that guards a door."""

import math

from . import palette as g
from .goods import disc


def doric(part, x, y, z, h, r, flutes=8, stone=None, fine=True, sides=8):
    """No foot, a shaft that swells and gets thin, a round cushion and a square plate. fine draws the flutes."""
    shade = part.pick(stone or g.MARBLE, 0.02)
    dark = tuple(v * 0.9 for v in shade)
    cushion, plate = r * 0.5, r * 0.42
    neck = h - cushion - plate
    rows = [(1.0, 0.0), (0.95, neck * 0.42), (0.76, neck)]
    if fine:
        count = flutes * 2
        rings = [[(x + math.cos(a) * r * k * (1.0 if i % 2 else 0.9), y + math.sin(a) * r * k * (1.0 if i % 2 else 0.9), z + up) for i, a in enumerate(math.tau * n / count for n in range(count))] for k, up in rows]
        part.loft(rings, lambda _r, s: shade if s % 2 else dark, smooth=False, top=False)
    else:
        part.lathe(x, y, z, [(r * k, up) for k, up in rows], lambda _r, s: shade if s % 2 else dark, sides=sides, smooth=False, top=False)
    part.lathe(x, y, z + neck, [(r * 0.78, 0), (r * 1.22, cushion * 0.85), (r * 1.2, cushion)], shade, sides=sides if not fine else 10, smooth=False, top=False)
    part.box(x, y, z + h - plate, r * 2.6, r * 2.6, plate, shade, bevel=0.0, bottom=True)


def ionic(part, x, y, z, h, r, stone=None, sides=8):
    """A slender column with a round foot and two scrolls."""
    shade = part.pick(stone or g.MARBLE, 0.02)
    part.lathe(x, y, z, [(r * 1.5, 0), (r * 1.5, r * 0.4), (r * 1.15, r * 0.55), (r * 1.3, r * 0.8), (r, r * 1.0), (r * 0.82, h - r * 1.3)], shade, sides=sides, smooth=False, top=False)
    top = z + h - r * 1.3
    for side in (-1, 1):
        part.rod((x + side * r * 1.15, y - r * 0.95, top + r * 0.45), (x + side * r * 1.15, y + r * 0.95, top + r * 0.45), r * 0.55, shade, sides=8, end_color=g.GOLD)
    part.box(x, y, top + r * 0.5, r * 2.5, r * 1.9, r * 0.5, shade, bevel=0.0, bottom=True)
    part.box(x, y, top + r * 0.98, r * 2.9, r * 2.2, r * 0.32, shade, bevel=0.0, bottom=True)


def post(part, x, y, z, h, size=0.17, color=None, plate=True):
    """A wooden post on a stone foot, with a short beam on top: the column of a house."""
    part.box(x, y, z, size * 1.9, size * 1.9, 0.18, g.LIMESTONE, bevel=0.0)
    part.box(x, y, z + 0.17, size, size, h - 0.17, color or g.WOOD, bevel=0.025, taper=0.9)
    if plate:
        part.box(x, y, z + h - 0.13, size * 3.2, size * 1.2, 0.13, color or g.WOOD, bevel=0.0, bottom=True)


def herm(part, x, y, z=0.0, turn=0.0):
    """A square pillar with the head of Hermes. It stands at the doors of Greek homes and brings luck."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, 0.44, 0.4, 0.14, g.LIMESTONE, bevel=0.0)
        part.box(0, 0, 0.14, 0.27, 0.24, 1.08, g.MARBLE, bevel=0.0, taper=1.08)
        part.box(0, 0, 0.98, 0.52, 0.12, 0.12, g.MARBLE, bevel=0.0, bottom=True)
        part.lathe(0, 0, 1.22, [(0.09, 0), (0.085, 0.07), (0.13, 0.15), (0.135, 0.27), (0.07, 0.36)], g.MARBLE[0], sides=6)
        part.lathe(0, 0.01, 1.42, [(0.15, 0), (0.155, 0.06), (0.09, 0.15), (0.02, 0.18)], g.DARK_WOOD[0], sides=6)
        part.box(0, -0.1, 1.25, 0.15, 0.1, 0.17, g.DARK_WOOD[0], bevel=0.0, bottom=True, taper=1.3)
        # A wreath of laurel hangs on the pillar.
        with part.placed(0, -0.12, 0.72, tilt=90):
            part.lathe(0, 0, 0, [(0.13, 0), (0.115, 0.045), (0.07, 0.045), (0.06, 0.005)], lambda _r, s: g.LAUREL[s % 3], sides=8, smooth=False, top=False)


def altar(part, x, y, z, w=0.9, d=0.7, h=0.85, turn=0.0, fire=True, painted=True):
    """A block with a rolled edge on both sides, and a fire for the gods."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, w + 0.24, d + 0.24, 0.12, g.LIMESTONE, bevel=0.0)
        part.box(0, 0, 0.12, w, d, h - 0.24, g.MARBLE, bevel=0.0)
        if painted:
            part.box(0, 0, h - 0.27, w + 0.04, d + 0.04, 0.1, g.BLUE, bevel=0.0, bottom=True)
        part.box(0, 0, h - 0.17, w + 0.16, d + 0.16, 0.13, g.MARBLE, bevel=0.0, bottom=True)
        for side in (-1, 1):
            part.rod((side * (w / 2), -d / 2 - 0.08, h), (side * (w / 2), d / 2 + 0.08, h), 0.085, g.MARBLE, sides=7, end_color=g.GOLD if painted else None)
        if fire:
            part.lathe(0, 0, h - 0.05, [(d * 0.36, 0), (d * 0.28, 0.06)], g.SOOT, sides=8)
            for k in range(3):
                a = k * 2.1 + 0.4
                part.lathe(math.cos(a) * 0.06, math.sin(a) * 0.06, h, [(0.07, 0), (0.1, 0.1), (0.01, 0.36 - k * 0.06)], (g.EMBER, g.FLAME, g.EMBER)[k], sides=5, smooth=False)


def basin(part, x, y, z, h=0.85, r=0.42):
    """Water to wash the hands before a sacred place or a square (perirrhanterion)."""
    part.lathe(x, y, z, [(0.24, 0), (0.24, 0.1), (0.12, 0.13), (0.1, h - 0.2), (r * 0.8, h - 0.06), (r, h + 0.06), (r * 0.86, h + 0.05)], g.MARBLE[0], sides=8, smooth=False, top=False)
    disc(part, x, y, z + h, r * 0.88, g.WATER, 8)
