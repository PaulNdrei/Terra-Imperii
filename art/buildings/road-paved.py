"""The Roman road, 4.4 m wide: large flat stones that fit together, higher in the middle, with a kerb."""

from kit import palette as c, roads

WIDE, KERB = 3.7, 2.03
PAVE = [c.rgb(v) for v in ("BDB199", "CABEA5", "AFA48F", "D3C8B0", "B7A88C")]
SAND = c.EARTH[1]


def _profile():
    half = [(2.65, -0.25, c.EARTH[2]), (2.3, 0.03, SAND), (1.8, 0.03, c.EARTH[2]), (0.9, 0.06, c.EARTH[2])]
    return [(-x, z, color) for x, z, color in half] + [(0, 0.075, c.EARTH[2])] + half[::-1]


def _height(x):
    return 0.085 + 0.055 * (1 - (x / 1.85) ** 2)


def build(m):
    roads.make(m, _near, _end, _far)


def _near(part, n):
    roads.bed(part, _profile(), rough=0.03)
    for cell in roads.stones(WIDE, 6, 7, n):
        x = sum(p[0] for p in cell) / len(cell)
        roads.slab(part, cell, 0.02, _height(x) + part.rng.uniform(-0.012, 0.016), PAVE)
    count = 5
    for side in (-1, 1):
        for k in range(count):
            size = roads.LENGTH / count
            part.box(side * KERB, -(k + 0.5) * size, 0.0, 0.3, size - 0.03, part.rng.uniform(0.17, 0.2), c.STONE, bevel=0.024)
    r = part.rng
    roads.grass(part, [(side * r.uniform(2.24, 2.4), -r.uniform(0.2, 3.8)) for side in (-1, 1) for _ in range(5)], 0.24)


def _far(part):
    """Two colored stripes of stones and the kerb, with no height."""
    roads.bed(part, [(-2.65, -0.25, SAND), (-2.18, 0.1, SAND), (2.18, 0.1, SAND), (2.65, -0.25, SAND)], rows=2)
    for cell in roads.stones(WIDE + 0.5, 4, 4, 1, seed=8):
        part.face([(x, y, 0.13) for x, y in cell], part.pick(PAVE, 0.05))


def _end(part):
    """The last stones lie loose in the earth."""
    profile = [(x, min(z, 0.05), color) for x, z, color in _profile()]
    roads.bed(part, profile, rows=5, length=2.0, close=True)
    for x, y, size in ((-1.2, -0.5, 0.3), (-0.35, -0.75, 0.34), (0.6, -0.55, 0.3), (1.35, -0.45, 0.26), (0.15, -1.35, 0.26), (-0.8, -1.2, 0.22)):
        cell = [(x + size * a, y + size * b * 0.85) for a, b in ((-0.9, -0.5), (0.1, -1), (1, -0.4), (0.8, 0.6), (-0.1, 1), (-1, 0.5))]
        roads.slab(part, cell, 0.0, 0.09, PAVE)
