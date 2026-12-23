"""The hafir: a round basin in a ring of earth that keeps the short summer rain for a whole year. Lions and frogs guard it.

A real one is up to 250 m wide. This one has 16 m, so that it fits into a city.
"""

import math

from shared import animals, goods, ground, palette as e, plants, straw

CY = 1.6  # the middle of the basin
SIDES = 40
TOP, WATER = 1.5, 0.62
INLET = math.radians(126)  # where the rain comes in, at a corner of the ring
# The ring from the outside to the inside: distance from the middle, height, color.
LINE = [(8.0, 0.0, e.EARTH), (7.3, 0.62, e.EARTH), (6.65, 1.28, e.EARTH), (6.2, TOP, e.FLOOR), (5.6, TOP - 0.02, e.EARTH), (5.0, 1.0, e.SANDSTONE), (4.75, 0.98, e.SANDSTONE), (4.2, 0.35, e.SANDSTONE)]


def build(m):
    b = m.body
    _ring(b)
    _water(b)
    _inlet(b)
    _stair(b)
    for s in (-1, 1):
        # The lions sit on their stones beside the stair and look at each guest.
        x, y = s * 1.75, CY - 7.0
        b.box(x, y, 0.0, 0.95, 1.15, 1.72, e.SANDSTONE, bevel=0.04)
        b.box(x, y, 1.72, 1.08, 1.28, 0.12, e.PALE_STONE, bevel=0.03, bottom=True)
        animals.lion(b, x, y + 0.1, 1.84, size=0.95, stone=e.SANDSTONE[2])
    for a in (-30, 28, 82, 172, 214):
        t = math.radians(a)
        # A block in the bank carries the stone of the frog.
        with b.placed(math.cos(t) * 4.88, CY + math.sin(t) * 4.88, 0, turn=a - 90):
            b.box(0, 0.02, 0.45, 0.58, 0.66, 0.54, e.SANDSTONE, bevel=0.0)
        animals.frog(b, math.cos(t) * 4.88, CY + math.sin(t) * 4.88, 0.985, turn=a - 90, size=1.0)
    _garden(b)
    _trough(b)
    straw.shade(b, m.roof, -4.35, -6.35, 1.45, h=2.1, rise=1.2, posts=5, turn=20, layers=4, points=20)
    goods.mat(b, -4.35, -6.35, 0.03, 1.3, 1.0, border=e.BLUE)
    for k, (dx, dy) in enumerate(((-0.75, 0.55), (-0.3, 0.8), (0.75, 0.6))):
        goods.jar(b, -4.35 + dx, -6.35 + dy, 0.03, 0.8 - k * 0.08, painted=k == 1)
    m.marker("Door", 0, -8.4, 0)
    m.work((0, CY - 5.05, 1.0, 180), (3.55, -6.85, 0.03, 90))
    m.marker("Store", -2.75, -7.2, 0.03)
    _site(m.stages)


def _high(a, height):
    """The ring is low at the inlet, and it lies a little uneven like real earth."""
    away = abs((a - INLET + math.pi) % math.tau - math.pi)
    dip = max(0.0, 1 - max(0.0, away - 0.17) / 0.15)
    return min(height, height * (1 - dip) + 0.8 * dip) if height > 0.8 else height


def _ring(part, share=1.0, inner=True, plain=False):
    line = LINE if inner else LINE[:5] + [(4.9, 0.3, e.EARTH)]
    wave = [part.rng.uniform(-0.07, 0.07) for _ in range(SIDES)]
    tones = [[part.pick(row[2][0] if row[2] is not e.SANDSTONE else e.EARTH[0] if plain else row[2], 0.035) for _ in range(SIDES)] for row in line]
    rings = []
    for n, (r, z, _) in enumerate(line):
        ring = []
        for i in range(SIDES):
            a = math.tau * i / SIDES
            k = r + (wave[i] * 1.6 if n < 4 else 0)
            ring.append((math.cos(a) * k, CY + math.sin(a) * k, _high(a, z + (wave[i] * 0.4 if 0 < n < 5 else 0)) * (share if n < 5 else 1)))
        rings.append(ring)
    part.loft(rings, lambda r, s: tones[r + 1 if 3 < r < len(line) - 1 else r][s], smooth=False, top=False)
    part.lathe(0, CY, 0.0, [(line[-1][0] + 0.1, line[-1][1] - 0.02), (0.6, line[-1][1] - 0.04)], e.SILT if plain else e.SANDSTONE, sides=SIDES // 2)


def _water(b):
    """Dark in the middle and pale at the stones."""
    pale = tuple(min(1, v * 1.1 + 0.03) for v in e.WATER)
    rows = [(4.5, pale), (3.7, e.WATER), (2.2, tuple(v * 0.9 for v in e.WATER)), (0.4, None)]
    b.lathe(0, CY, WATER, [(r, 0.0005 * n) for n, (r, _) in enumerate(rows)], lambda i, _s: b.pick(rows[min(i, 2)][1], 0.02), sides=24, smooth=False)
    for a, r in ((200, 3.4), (222, 3.7), (55, 3.6)):
        t = math.radians(a)
        for k in range(3):
            x, y = math.cos(t + k * 0.1) * (r + k * 0.18), CY + math.sin(t + k * 0.1) * (r + k * 0.18)
            size = 0.24 - k * 0.04
            with b.solid():
                b.face([(x + math.cos(0.4 + j * 0.8) * size, y + math.sin(0.4 + j * 0.8) * size, WATER + 0.014 + k * 0.007) for j in range(8)], b.pick(e.PALM, 0.06))


def _inlet(b):
    """A channel of stone leads the rain over the low place of the ring."""
    with b.placed(0, CY, 0, turn=math.degrees(INLET) - 90):
        for s in (-1, 1):
            for k in range(6):
                y = 4.6 + k * 0.76
                z = 1.0 if y > 5 else 0.95
                b.box(s * 0.78, y, 0.0, 0.42, 0.74, z + b.rng.uniform(-0.03, 0.05), e.SANDSTONE, bevel=0.04)
        line = [(4.3, WATER + 0.05), (4.55, 0.82), (6.5, 0.86), (9.1, 0.9)]
        for (y0, z0), (y1, z1) in zip(line, line[1:]):
            with b.solid():
                b.face([(-0.6, y0, z0), (0.6, y0, z0), (0.6, y1, z1), (-0.6, y1, z1)], b.pick(tuple(min(1, v * 1.12) for v in e.WATER), 0.02))
        # The gully comes out of a rise in the land.
        for s in (-1, 1):
            b.lump(s * 1.45, 8.45, -0.02, (2.6, 3.0, 1.2), e.EARTH[0], sides=10, rough=0.05, vary=0.03, smooth=True)
        b.lump(0, 9.3, -0.02, (3.0, 1.9, 1.12), e.EARTH[0], sides=10, rough=0.05, vary=0.03, smooth=True)


def _stair(b):
    """Steps of stone go over the ring and down to the water."""
    count, run = 6, 0.36
    y0 = CY - 8.35
    for i in range(count):
        b.box(0, y0 + run * (i + 0.5), 0, 2.1, run + 0.004, 1.56 * (i + 1) / count, e.PALE_STONE if i % 2 else e.SANDSTONE, bevel=0.03)
    b.box(0, CY - 5.88, 0, 2.1, 0.66, 1.555, e.PALE_STONE, bevel=0.03)
    for i, z in enumerate((1.28, 1.0, 0.76)):
        deep = 0.36 if i != 1 else 0.62
        y = (CY - 5.37, CY - 4.88, CY - 4.4)[i]
        b.box(0, y, 0, 2.1, deep, z, e.SANDSTONE if i % 2 else e.PALE_STONE, bevel=0.03)


def _garden(b):
    plants.acacia(b, 6.9, -4.6, 0, 3.9, 2.1, seed=3, sides=8)
    plants.dom_palm(b, -7.2, 7.3, 0, 5.2, 1.15, seed=5)
    for a in (238, 262, 278, 300):  # reeds at the water
        t = math.radians(a - 60 if a < 270 else a + 60)
        for k in range(3):
            x, y = math.cos(t + k * 0.05) * 4.0, CY + math.sin(t + k * 0.05) * 4.0
            plants.grass(b, x, y, 0.36, 1.1, blades=5, color=e.PALM)
    for a in (-52, -20, 12, 47, 73, 100, 160, 190, 217, 240):
        t = math.radians(a)
        plants.grass(b, math.cos(t) * 8.1, CY + math.sin(t) * 8.1, 0, 0.65)
    ground.yard(b, [(-6.4, -5.2), (-6.0, -7.8), (-2.0, -8.9), (2.0, -8.9), (6.2, -8.4), (7.6, -6.6), (6.6, -4.6), (0, -5.0)], 0.024)


def _trough(b):
    """A cow drinks at a trough of stone, and a jar waits beside it."""
    x, y = 4.75, -7.4
    for s in (-1, 1):
        b.box(x, y + s * 0.31, 0, 1.75, 0.13, 0.5, e.DARK_SANDSTONE[0], bevel=0.03)
        b.box(x + s * 0.8, y, 0, 0.15, 0.5, 0.49, e.DARK_SANDSTONE[0], bevel=0.0)
    b.box(x, y, 0, 1.46, 0.5, 0.42, e.WATER, bevel=0.0)
    animals.cow(b, 5.0, -5.85, 0.02, turn=0, size=0.95, coat=e.COATS[0], graze=True)
    goods.jar(b, 3.35, -7.65, 0.02, 0.75)


def _site(parts):
    """People dig the basin, carry the earth to the ring, and lay the stones last."""
    one, two, three = parts
    ground.round_yard(one, 0, CY, 8.0, 0.03, count=20, soft=1)
    ground.pegs(one, [(math.cos(math.tau * i / 14) * 7.7, CY + math.sin(math.tau * i / 14) * 7.7) for i in range(14)])
    for x, y, s in ((-4.4, 3.8, 2.4), (3.6, 5.2, 2.0), (4.6, -0.6, 2.6)):
        goods.heap(one, x, y, 0.03, s, e.EARTH)
    for part, share in ((two, 0.5), (three, 1.0)):
        _ring(part, share, inner=part is three, plain=part is two)
    for x, y in ((-1.6, 2.4), (1.4, 0.2), (0.2, 3.6)):
        goods.basket(two, x, y, 0.27, 0.6, fill=e.EARTH)
        goods.tool(three, x, y, 0.32, "hoe", turn=x * 60, tilt=0)
    ground.stack(two, 0.0, -7.6, colors=e.SANDSTONE)
    _stair(three)
    for s in (-1, 1):
        three.box(s * 1.75, CY - 7.0, 0, 0.95, 1.15, 1.6, e.SANDSTONE, bevel=0.04)
