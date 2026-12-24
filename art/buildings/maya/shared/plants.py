"""The plants of a dry hill in the forest: the tall ceiba, orchards, palms, maize with beans, and water lilies."""

import math

from . import palette as p


def ceiba(part, x, y, z=0.0, tall=9.0, wide=3.6, seed=1):
    """The holy tree: a pale straight trunk on roots like walls, and flat clouds of leaves high in the air."""
    with part.seeded(seed):
        r = part.rng
        spin = r.uniform(0, 6)
        part.lathe(x, y, z, [(0.42, 0), (0.3, 0.8), (0.24, tall * 0.4), (0.2, tall * 0.72)], p.LIMESTONE[3], sides=8)
        for k in range(5):
            a = spin + k * math.tau / 5
            dx, dy = math.cos(a), math.sin(a)
            for w in (-1, 1):
                points = [(x + dx * 1.1, y + dy * 1.1, z), (x + dx * 0.2 - w * dy * 0.12, y + dy * 0.2 + w * dx * 0.12, z), (x + dx * 0.2, y + dy * 0.2, z + 1.35)]
                part.face(points[::w], part.pick(p.LIMESTONE[3], 0.03))
        for k in range(5):
            a, up = spin + 0.6 + k * 2.4, tall * (0.62 + 0.05 * k)
            far = wide * r.uniform(0.36, 0.5)
            head = (x + math.cos(a) * far, y + math.sin(a) * far, z + up + 0.7)
            part.rod((x, y, z + up - 0.2), head, 0.1, p.LIMESTONE[3], sides=5, radius_b=0.05)
            _cloud(part, *head, wide * r.uniform(0.72, 0.9), tall * 0.13)
        _cloud(part, x, y, z + tall * 0.88, wide * 0.95, tall * 0.15)


def _cloud(part, x, y, z, size, thick, sides=9, color=None):
    r = part.rng
    shape = ((0.55, 0.0, 0.7), (1.0, 0.32, 0.84), (0.9, 0.7, 1.0), (0.45, 1.0, 1.1))
    grow = [r.uniform(0.84, 1.14) for _ in range(sides)]
    tones = [part.pick(color or p.LEAF, 0.06) for _ in range(sides)]
    rings = [[(x + math.cos(math.tau * i / sides) * size / 2 * k * grow[i], y + math.sin(math.tau * i / sides) * size / 2 * k * grow[i], z - thick * 0.35 + thick * up) for i in range(sides)] for k, up, _ in shape]
    part.loft(rings, lambda n, s: tuple(min(1, v * shape[n][2]) for v in tones[s]), smooth=False, bottom=True)


def tree(part, x, y, z=0.0, tall=4.0, wide=2.4, seed=1, fruit=None):
    """A fruit tree of the orchard, such as the sapote or the avocado."""
    with part.seeded(seed):
        r = part.rng
        part.rod((x, y, z - 0.02), (x + 0.1, y, z + tall * 0.55), 0.15, p.BARK, sides=7, radius_b=0.1)
        for k in range(4):
            a = k * 2.0 + r.uniform(0, 1)
            _cloud(part, x + math.cos(a) * wide * 0.24, y + math.sin(a) * wide * 0.24, z + tall * (0.52 + 0.09 * k), wide * r.uniform(0.62, 0.78), tall * 0.34, sides=8)
        for k in range(6 if fruit else 0):
            a = k * 1.05
            part.lump(x + math.cos(a) * wide * 0.5, y + math.sin(a) * wide * 0.5, z + tall * 0.52 + 0.1 * (k % 2), (0.15, 0.15, 0.18), fruit, sides=5, small=True, smooth=True)


def palm(part, x, y, z=0.0, tall=5.0, size=1.0, seed=1, leaves=11):
    """The cohune palm: long leaves like feathers that rise and bend. Their straw covers the roofs."""
    with part.seeded(seed):
        r = part.rng
        part.lathe(x, y, z, [(0.26, 0), (0.17, 0.5), (0.16, tall * 0.6)], p.BARK, sides=7)
        for i in range(leaves):
            a, rise = i * 2.4, (1.25, 0.95, 0.55)[i % 3]
            _feather(part, x, y, z + tall * 0.6 - 0.05, a + r.uniform(-0.15, 0.15), tall * 0.5 * size, rise)


def _feather(part, x, y, z, a, long, rise):
    dx, dy = math.cos(a), math.sin(a)
    spine = []
    for k in range(5):
        t = k / 4
        spine.append((x + dx * long * (t * 0.95), y + dy * long * (t * 0.95), z + long * (rise * t - 0.85 * t * t)))
    tone = part.pick(p.PALM, 0.06)
    for k, (one, two) in enumerate(zip(spine, spine[1:])):
        w0, w1 = (0.05, 0.3, 0.34, 0.26, 0.02)[k : k + 2]
        for s in (-1, 1):
            quad = [one, two, (two[0] - s * dy * w1, two[1] + s * dx * w1, two[2] - w1 * 0.45), (one[0] - s * dy * w0, one[1] + s * dx * w0, one[2] - w0 * 0.45)]
            light = 1.06 if s > 0 else 0.92
            part.face(quad[::s], tuple(min(1, v * light) for v in tone))
            part.face([(q[0], q[1], q[2] - 0.012) for q in quad][::-s], tuple(v * 0.72 for v in tone))


def maize(part, x, y, z=0.0, tall=1.9, ear=True):
    """One plant of maize with bent leaves, a tassel and an ear. A bean climbs on some of them."""
    r = part.rng
    part.rod((x, y, z), (x, y, z + tall * 0.92), 0.026, p.MAIZE_LEAF[1], sides=5, radius_b=0.014)
    spin = r.uniform(0, 3)
    for k in range(5):
        a = spin + k * math.pi + r.uniform(-0.4, 0.4)
        up, long = z + tall * (0.2 + 0.14 * k), tall * r.uniform(0.28, 0.36)
        dx, dy = math.cos(a), math.sin(a)
        middle, tip = (x + dx * long * 0.55, y + dy * long * 0.55, up + long * 0.55), (x + dx * long, y + dy * long, up + long * 0.16)
        w, tone = 0.045, part.pick(p.MAIZE_LEAF, 0.06)
        for points in ([(x, y, up), (middle[0] + dy * w, middle[1] - dx * w, middle[2]), (middle[0] - dy * w, middle[1] + dx * w, middle[2])], [(middle[0] + dy * w, middle[1] - dx * w, middle[2]), tip, (middle[0] - dy * w, middle[1] + dx * w, middle[2])]):
            part.face(points, tone)
            part.face([(q[0], q[1], q[2] - 0.01) for q in points][::-1], tuple(v * 0.8 for v in tone))
    part.lathe(x, y, z + tall * 0.9, [(0.02, 0), (0.05, 0.12), (0.01, 0.26)], p.HUSK[0], sides=5)
    if ear:
        a = spin + 1.2
        part.rod((x + math.cos(a) * 0.02, y + math.sin(a) * 0.02, z + tall * 0.42), (x + math.cos(a) * 0.09, y + math.sin(a) * 0.09, z + tall * 0.55), 0.036, p.MAIZE[0], sides=5, radius_b=0.02)


def lily(part, x, y, z, size=0.4, flower=False, seed=0):
    """A leaf of the water lily with its cut, and sometimes a white flower. It grows only in clean water."""
    turn = seed * 1.7
    with part.solid():
        ring = [(x, y)] + [(x + math.cos(turn + 0.25 + k * (math.tau - 0.5) / 9) * size / 2, y + math.sin(turn + 0.25 + k * (math.tau - 0.5) / 9) * size / 2) for k in range(10)]
        part.face([(a, b, z) for a, b in ring], part.pick(p.LEAF[2], 0.06))
    if flower:
        for k in range(6):
            a = k * math.tau / 6
            dx, dy = math.cos(a), math.sin(a)
            petal = [(x + dx * 0.02, y + dy * 0.02, z + 0.01), (x + dx * 0.09 + dy * 0.04, y + dy * 0.09 - dx * 0.04, z + 0.08), (x + dx * 0.15, y + dy * 0.15, z + 0.13), (x + dx * 0.09 - dy * 0.04, y + dy * 0.09 + dx * 0.04, z + 0.08)]
            for way in (1, -1):
                part.face([(q[0], q[1], q[2] + 0.004 * way) for q in petal][::way], p.LILY)
        part.lump(x, y, z + 0.01, (0.07, 0.07, 0.07), p.OCHRE, sides=5, small=True)


def grass(part, x, y, z=0.0, size=0.4, blades=5, color=None):
    r = part.rng
    for i in range(blades):
        a, d, h = i * 2.4 + r.uniform(-0.3, 0.3), size * r.uniform(0.25, 0.5), size * r.uniform(0.7, 1.15)
        tone, w = part.pick(color or p.PALM, 0.07), 0.04
        dx, dy = math.cos(a), math.sin(a)
        points = [(x + dy * w, y - dx * w, z), (x - dy * w, y + dx * w, z), (x + dx * d, y + dy * d, z + h)]
        part.face(points[::-1], tone)
        part.face([(q[0] - dx * 0.01, q[1] - dy * 0.01, q[2]) for q in points], tuple(v * 0.85 for v in tone))


def agave(part, x, y, z=0.0, size=0.7, leaves=10):
    """A rosette of thick pointed leaves. Its threads make rope."""
    for i in range(leaves):
        a, up = i * 2.4, 0.5 + 0.5 * (i / leaves)
        dx, dy = math.cos(a), math.sin(a)
        tip = (x + dx * size * (1.0 - up * 0.62), y + dy * size * (1.0 - up * 0.62), z + size * up)
        w = 0.07
        tone = part.pick([(0.45, 0.60, 0.47), (0.40, 0.55, 0.43)], 0.05)
        left, right, back, foot = (x + dx * 0.08 - dy * w, y + dy * 0.08 + dx * w, z + 0.02), (x + dx * 0.08 + dy * w, y + dy * 0.08 - dx * w, z + 0.02), (x + dx * 0.02, y + dy * 0.02, z + 0.12), (x + dx * 0.16, y + dy * 0.16, z)
        with part.solid():
            part.face([right, left, tip], tone)
            part.face([left, foot, tip], tuple(v * 0.85 for v in tone))
            part.face([foot, right, tip], tuple(v * 0.8 for v in tone))
            part.face([back, right, tip], tone)
