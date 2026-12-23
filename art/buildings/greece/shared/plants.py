"""The plants of the Greek land: silver olive trees, vines, laurel in pots."""

import math

from . import palette as g


def olive(part, x, y, z=0.0, size=1.0, seed=1):
    """An old tree: a thick trunk that twists, and clouds of small gray leaves."""
    with part.seeded(seed), part.placed(x, y, z, turn=part.rng.uniform(0, 360), scale=size):
        r = part.rng
        part.lathe(0, 0, 0, [(0.3, 0), (0.2, 0.2), (0.17, 0.55), (0.21, 0.95)], g.BARK, sides=7, wobble=0.16, smooth=False)
        tips = []
        for k in range(3):
            a = k * 2.1 + r.uniform(-0.3, 0.3)
            tip = (math.cos(a) * 0.75, math.sin(a) * 0.75, 1.75 + r.uniform(-0.1, 0.25))
            part.rod((math.cos(a) * 0.06, math.sin(a) * 0.06, 0.8), tip, 0.13, g.BARK, sides=5, radius_b=0.06)
            tips.append(tip)
        clouds = [(0, 0, 2.25, 1.15), (0.35, -0.4, 2.5, 0.8)]
        for p in tips:
            clouds += [(p[0] * 1.15, p[1] * 1.15, p[2] - 0.1, r.uniform(0.95, 1.15)), (p[0] * 0.7 - p[1] * 0.75, p[1] * 0.7 + p[0] * 0.75, p[2] + 0.12, r.uniform(0.7, 0.9))]
        for px, py, pz, s in clouds:
            part.lump(px, py, pz, (s, s, s * 0.62), g.OLIVE, sides=5, rough=0.2, vary=0.1, small=True)


def laurel(part, x, y, z=0.0, size=1.0):
    """A small laurel in a pot."""
    part.lathe(x, y, z, [(0.15 * size, 0), (0.24 * size, 0.34 * size), (0.28 * size, 0.38 * size)], g.CLAY, sides=8, smooth=False)
    part.rod((x, y, z + 0.3 * size), (x, y, z + 0.7 * size), 0.035, g.BARK, sides=5)
    for px, up, s in ((0, 0.5, 0.62), (0.05, 0.85, 0.46)):
        part.lump(x + px * size, y, z + up * size, (s * size, s * size, s * size), g.LAUREL, sides=7, rough=0.16, vary=0.07)


def vine(part, points, seed=3, leaves=14, spread=0.28, foot=None):
    """Leaves and grapes along a line of (x, y, z). foot is the place where the stem comes out of the ground."""
    with part.seeded(seed):
        r = part.rng
        if foot:
            middle = ((foot[0] + points[0][0]) / 2 + 0.08, (foot[1] + points[0][1]) / 2, points[0][2] * 0.5)
            part.rod((*foot, 0), middle, 0.065, g.BARK, sides=5)
            part.rod(middle, points[0], 0.055, g.BARK, sides=5)
        for i in range(leaves):
            t = i / max(1, leaves - 1) * (len(points) - 1)
            n = min(int(t), len(points) - 2)
            k = t - n
            p = [a + (b - a) * k for a, b in zip(points[n], points[n + 1])]
            s = r.uniform(0.34, 0.54)
            part.lump(p[0] + r.uniform(-spread, spread), p[1] + r.uniform(-spread, spread), p[2] + r.uniform(-0.06, 0.06), (s, s, s * 0.45), g.VINE, sides=5, rough=0.22, vary=0.08, small=True)
            if i % 4 == 1:
                part.lathe(p[0], p[1], p[2] - 0.3, [(0.02, 0), (0.09, 0.18), (0.05, 0.32)], g.GRAPE, sides=5)


def herbs(part, x, y, z, w, d, rows=3):
    """A bed of leeks and beans in a frame of stones."""
    part.box(x, y, z, w, d, 0.14, g.EARTH[2], bevel=0.0)
    for side in (-1, 1):
        part.box(x + side * w / 2, y, z, 0.13, d + 0.13, 0.19, g.LIMESTONE, bevel=0.0)
        part.box(x, y + side * d / 2, z, w, 0.13, 0.185, g.LIMESTONE, bevel=0.0)
    for i in range(max(2, round(w / 0.42))):
        for j in range(rows):
            px = x - w / 2 + (i + 0.5) * w / max(2, round(w / 0.42))
            py = y - d / 2 + (j + 0.5) * d / rows
            part.lump(px, py, z + 0.12, (0.24, 0.24, 0.26), [g.VINE, g.LAUREL][j % 2], sides=5, rough=0.2, small=True)
