"""The date palm. Few of them stand in the towns of Carthage, so the set keeps its own small one."""

import math

from . import palette as p


def palm(part, x, y, z, tall=4.2, lean=(0.4, 0.1), leaves=9, seed=1, size=1.0):
    rings = 5
    path = [(x + lean[0] * (k / rings) ** 2, y + lean[1] * (k / rings) ** 2, z + tall * k / rings) for k in range(rings + 1)]
    for k, (a, b) in enumerate(zip(path, path[1:])):
        r = 0.18 - 0.07 * k / rings
        part.loft([[(q[0] + math.cos(t) * w, q[1] + math.sin(t) * w, q[2]) for t in (math.tau * n / 6 for n in range(6))] for q, w in ((a, r * 0.85), (b, r * 1.12))], p.CEDAR, smooth=False, vary=0.05)
    top = path[-1]
    with part.seeded(seed):
        for k in range(leaves):
            low = k % 3 == 0
            with part.placed(top[0], top[1], top[2] + 0.05, turn=k * 137.5 + part.rng.uniform(-10, 10), tilt=6 if low else 30 + part.rng.uniform(0, 22), scale=size):
                _leaf(part, 1.9 + part.rng.uniform(-0.2, 0.2), 0.6, 0.95)
    for k in range(3):
        a = k * 2.1 + 0.5
        part.lump(top[0] + math.cos(a) * 0.18, top[1] + math.sin(a) * 0.18, top[2] - 0.45, (0.25, 0.25, 0.46), [p.FRUIT[1], p.CLAY[2]], sides=5, small=True)


def _leaf(part, length, wide, droop):
    """A leaf with a fold in its middle. Both sides show."""
    shade = part.pick(p.LEAF, 0.06)
    spine = [(length * t, -droop * t * t, wide / 2 * w) for t, w in ((0.0, 0.2), (0.35, 1.0), (0.72, 0.75), (1.0, 0.06))]
    with part.solid():
        for (y0, z0, w0), (y1, z1, w1) in zip(spine, spine[1:]):
            for side in (-1, 1):
                quad = [(0, y0, z0), (side * w0, y0 + w0 * 0.25, z0 - w0 * 0.32), (side * w1, y1 + w1 * 0.25, z1 - w1 * 0.32), (0, y1, z1)]
                part.face(quad[::side], shade)
                part.face([(a, b, c - 0.012) for a, b, c in quad][::-side], tuple(v * 0.8 for v in shade))
