"""The trees of a Persian garden: cypress, plane, pomegranate and other fruit, and beds of flowers."""

import math

from . import palette as p


def cypress(part, x, y, z=0.0, tall=5.0, wide=1.0, sides=8):
    """The slim tree of each Persian garden."""
    part.rod((x, y, z), (x, y, z + tall * 0.12), 0.09, p.BARK, sides=6)
    w = wide / 2
    part.lathe(x, y, z + tall * 0.07, [(w * 0.45, 0), (w * 0.95, tall * 0.13), (w, tall * 0.3), (w * 0.78, tall * 0.55), (w * 0.42, tall * 0.78), (0.03, tall * 0.93)], p.CYPRESS, sides=sides, wobble=0.09, smooth=False, spin=part.rng.uniform(0, 1))


def plane(part, x, y, z=0.0, size=1.0, tall=2.1):
    """A wide tree with a pale trunk, for the shade."""
    s = size
    part.rod((x, y, z), (x + 0.08 * s, y, z + tall * s), 0.2 * s, p.PALE_WOOD, sides=7, radius_b=0.13 * s)
    for k in range(3):
        a = k * 2.1 + 0.4
        part.rod((x + 0.06 * s, y, z + (tall - 0.5) * s), (x + math.cos(a) * 0.9 * s, y + math.sin(a) * 0.9 * s, z + (tall + 0.4) * s), 0.09 * s, p.PALE_WOOD, sides=5, radius_b=0.05 * s)
    for k in range(6):
        a, far = k * 1.257, 1.05 * s if k else 0
        part.lump(x + math.cos(a) * far, y + math.sin(a) * far, z + (tall - 0.1 + (0.75 if k == 0 else (k % 2) * 0.35)) * s, (2.1 * s, 2.1 * s, 1.35 * s), p.PLANE, sides=7, rough=0.13, vary=0.05)


def fruit_tree(part, x, y, z=0.0, size=1.0, fruit=p.POMEGRANATE, leaves=p.LEAF, tall=1.05, count=7):
    """A small round tree. The color of its fruit tells which one it is."""
    s, r = size, part.rng
    part.rod((x, y, z), (x + 0.05 * s, y, z + tall * s), 0.09 * s, p.BARK, sides=5, radius_b=0.06 * s)
    crown = []
    for k in range(3):
        a, far = k * 2.4 + x, 0.36 * s if k else 0
        place = (x + 0.05 * s + math.cos(a) * far, y + math.sin(a) * far, z + (tall - 0.2 + (0.34 if k == 0 else k * 0.08)) * s)
        crown.append(place)
        part.lump(*place, (1.2 * s, 1.2 * s, 0.95 * s), leaves, sides=6, rough=0.13, vary=0.06, small=True)
    for k in range(count if fruit else 0):
        cx, cy, cz = crown[k % 3]
        a = k * 2.4 + y
        part.lump(cx + math.cos(a) * 0.5 * s, cy + math.sin(a) * 0.5 * s, cz + r.uniform(0.2, 0.42) * s, (0.2 * s, 0.2 * s, 0.2 * s), fruit, sides=5, rough=0.05, smooth=True, small=True)


def bed(part, x, y, z, w, d, rows=2, step=0.5, kinds=(p.LEAF,), flowers=False):
    """Dark wet earth with plants in straight rows."""
    part.box(x, y, z, w, d, 0.07, p.SOIL, bevel=0.024)
    along = max(1, round(d / step))
    for i in range(rows):
        for j in range(along):
            px, py, s = x + w * ((i + 0.5) / rows - 0.5) * 0.9, y - d / 2 + d * (j + 0.5) / along, part.rng.uniform(0.26, 0.36)
            part.lump(px, py, z + 0.05, (s, s, s * 0.9), kinds[(i + j) % len(kinds)], sides=5, small=True, rough=0.2)
            if flowers:
                part.lump(px + 0.03, py - 0.03, z + 0.05 + s * 0.72, (s * 0.55, s * 0.55, s * 0.36), p.FLOWER[(i + j) % 3], sides=5, small=True)
