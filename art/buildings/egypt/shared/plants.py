"""The plants of the Nile: the date palm, the sycamore, the papyrus and the lotus."""

import math

from kit import palette as c

from . import palette as e
from .roofs import leaf


def palm(part, x, y, z, tall=4.4, lean=(0.5, 0.1), size=1.0, leaves=11, dates=True, seed=1):
    """A date palm: a trunk of rings that bends a little, and a crown of long leaves."""
    rings = 7
    path = [(x + lean[0] * (i / rings) ** 2, y + lean[1] * (i / rings) ** 2, z + tall * i / rings) for i in range(rings + 1)]
    for i, (a, b) in enumerate(zip(path, path[1:])):
        r = 0.19 - 0.075 * i / rings
        part.loft([[(p[0] + math.cos(t) * k, p[1] + math.sin(t) * k, p[2]) for t in (math.tau * j / 7 for j in range(7))] for p, k in ((a, r * 0.86), (b, r * 1.12))], e.PALM_WOOD, smooth=False, vary=0.05)
    top = path[-1]
    part.lump(top[0], top[1], top[2] - 0.12, (0.42, 0.42, 0.4), e.PALM_WOOD, sides=6, small=True)
    with part.seeded(seed):
        for i in range(leaves):
            low = i % 3 == 0
            turn, tilt = i * 137.5 + part.rng.uniform(-12, 12), 8 if low else 34 + part.rng.uniform(0, 22)
            with part.placed(top[0], top[1], top[2] + 0.12, turn=turn, tilt=tilt, scale=size):
                leaf(part, 2.0 + part.rng.uniform(-0.2, 0.3), 0.62, e.FROND, droop=0.95 if low else 1.15)
    for i in range(3 if dates else 0):
        a = i * 2.1 + 0.5
        part.lump(top[0] + math.cos(a) * 0.2, top[1] + math.sin(a) * 0.2, top[2] - 0.5, (0.26, 0.26, 0.5), e.DATES, sides=6, small=True)


def sycamore(part, x, y, z, size=1.0):
    """A wide fig tree, the best shade of a garden."""
    s = size
    part.rod((x, y, z), (x + 0.06 * s, y, z + 1.3 * s), 0.15 * s, c.BARK, sides=7, radius_b=0.11 * s)
    for k in range(5):
        a = k * 1.3
        far = 0.62 * s if k else 0
        part.lump(x + math.cos(a) * far, y + math.sin(a) * far, z + (1.05 + (k % 2) * 0.32 + (0.5 if k == 0 else 0)) * s, (1.45 * s, 1.45 * s, 1.1 * s), e.FROND, sides=8, rough=0.14, vary=0.05)


def papyrus(part, x, y, z, tall=1.5, stalks=7, spread=0.3):
    """A clump of papyrus: thin stalks with heads like small suns."""
    r = part.rng
    for i in range(stalks):
        a, d = i * 2.4 + r.uniform(-0.3, 0.3), spread * math.sqrt((i + 0.3) / stalks)
        h = tall * r.uniform(0.78, 1.08)
        foot = (x + math.cos(a) * d * 0.6, y + math.sin(a) * d * 0.6, z)
        head = (x + math.cos(a) * d * 1.6, y + math.sin(a) * d * 1.6, z + h)
        part.beam(foot, head, 0.035, 0.035, e.PAPYRUS, ends=False)
        size = tall * r.uniform(0.15, 0.2)
        shade = part.pick(e.PAPYRUS, 0.06)
        tip = tuple(min(1, v * 1.18 + 0.04) for v in shade)
        part.lathe(*head, [(0.02, -0.03), (size * 0.62, size * 0.42), (size * 0.95, size * 0.85), (size * 0.62, size * 1.2), (size * 0.2, size * 1.32)], lambda n, _s, a=shade, b=tip: b if n else a, sides=5, smooth=False)


def lotus(part, x, y, z, size=0.3, flower=True):
    """Round leaves on the water, and one blue flower."""
    for i, (dx, dy, k) in enumerate(((0, 0, 1.0), (0.95, 0.35, 0.75), (-0.3, 0.95, 0.65))):
        points = [(x + (dx + math.cos(t) * k) * size, y + (dy + math.sin(t) * k) * size, z + 0.012 + i * 0.006) for t in (0.3 + (math.tau - 0.6) * j / 7 for j in range(8))]
        part.face(points + [(x + dx * size, y + dy * size, z + 0.012 + i * 0.006)], part.pick(e.FROND, 0.06))
    if flower:
        part.lathe(x + size * 0.7, y - size * 0.5, z + 0.01, [(size * 0.12, 0), (size * 0.42, size * 0.4), (size * 0.62, size * 0.62)], lambda _r, s: e.BLUE if s % 2 else e.WHITE, sides=8, top=False, smooth=False)
        part.lathe(x + size * 0.7, y - size * 0.5, z + 0.01, [(size * 0.4, size * 0.4), (size * 0.15, size * 0.55)], e.YELLOW, sides=6)


def bed_of_greens(part, x, y, z, w, d, rows=3, kinds=None):
    """A garden bed with low walls of mud, as the Egyptians made them to hold the water."""
    part.box(x, y, z, w, d, 0.1, e.SILT, bevel=0.0)
    for side in (-1, 1):
        part.box(x + side * w / 2, y, z, 0.13, d + 0.13, 0.17, e.MUD_DARK, bevel=0.03)
        part.box(x, y + side * d / 2, z, w, 0.13, 0.16, e.MUD_DARK, bevel=0.0)
    for i in range(rows):
        for j in range(max(1, round(d / 0.45))):
            px, py = x + w * ((i + 0.5) / rows - 0.5) * 0.86, y - d / 2 + (j + 0.5) * d / max(1, round(d / 0.45))
            size = part.rng.uniform(0.24, 0.34)
            part.lump(px, py, z + 0.08, (size, size, size * 0.95), (kinds or [e.FROND])[i % len(kinds or [1])], sides=6, small=True, rough=0.2)
