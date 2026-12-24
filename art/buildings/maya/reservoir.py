"""The reservoir: a tank behind a dam. A white square leans to it, and the rain goes through a bed of sand before it enters.

White lilies grow only in clean water, so everybody sees that the sand does its work.
"""

import math

from shared import goods, ground, home, outline, palette as p, plants, thatch

HX, HY, R = 6.9, 4.6, 2.6  # the outer line of the dam
CY = -0.9
DAM, WATER = 1.12, 0.78
LINE = outline.rounded(HX, HY, R, 0, CY, bend=5, step=1.6)
BACK = CY + HY  # here the square begins
X, WIDE = 0.6, 4.6  # the middle of the square and half of its width
LOW, HIGH, FAR = 1.24, 1.72, 7.0
SAND = (X, BACK - 0.85)  # the middle of the filter


def build(m):
    b = m.body
    _tank(b)
    _water(b)
    _square(b)
    _filter(b)
    _roof(m)
    _stairs(b)
    _gate(b)
    _around(b)
    m.marker("Door", -1.2, CY - HY - 2.3, 0)
    m.work((-1.2, CY - HY + 1.28, DAM, 180), (SAND[0] - 1.75, BACK - 0.55, DAM, 90))
    m.marker("Store", -2.1, CY - HY - 1.8, 0)
    _site(m)


def _tank(part, plain=False):
    """A ring of earth and stone. Its top is a path, and its inner side goes down under the water."""
    rows = [(0.0, 0.0, p.LIMESTONE), (0.14, 0.42, p.LIMESTONE), (0.28, DAM - 0.12, p.LIMESTONE), (0.22, DAM - 0.1, p.LIME), (0.24, DAM - 0.02, p.LIME), (0.3, DAM, p.FLOOR), (1.55, DAM, p.LIME), (1.62, 0.72, p.LIME), (1.9, 0.68, p.LIMESTONE), (2.3, 0.25, p.LIMESTONE)]
    if plain:
        rows = [(0.0, 0.0, p.LIMESTONE), (0.3, DAM * 0.94, p.DARK_STONE), (1.5, DAM * 0.94, p.LIMESTONE), (2.3, 0.25, p.LIMESTONE)]
    rings = [[(x, y, z) for x, y in (outline.offset(LINE, inward, closed=True) if inward else LINE)] for inward, z, _ in rows]
    part.loft(rings, lambda r, _s: part.pick(rows[min(r, len(rows) - 1)][2], 0.035), smooth=False, top=False)
    ground.yard(part, outline.offset(LINE, 2.25, closed=True), 0.26, color=p.DARK_EARTH, soft=0)


def _water(b):
    """Pale over the stones at the edge, and dark in the middle."""
    pale = tuple(min(1.0, v * 1.12 + 0.03) for v in p.WATER)
    rings = [[(x, y, WATER) for x, y in outline.offset(LINE, inward, closed=True)] for inward in (1.6, 2.1, 2.55)]
    middle = [(x * 0.45, CY + (y - CY) * 0.45, WATER) for x, y, _ in rings[-1]]
    tones = [pale, p.WATER, tuple(v * 0.93 for v in p.WATER), tuple(v * 0.88 for v in p.WATER)]
    b.loft([*rings, middle], lambda r, _s: b.pick(tones[r], 0.018), smooth=False)
    for k, (x, y) in enumerate(((-4.0, -0.2), (-3.5, 0.5), (-4.3, 0.75), (-3.2, -0.35), (-2.7, 0.9), (3.6, -2.4), (4.2, -1.9), (3.1, -2.0), (4.1, -1.1), (2.4, -2.5), (-3.8, 1.35), (-4.6, -1.3), (-1.9, 0.2), (3.0, -0.9), (4.6, -2.7))):
        plants.lily(b, x, y, WATER + 0.013, 0.42 + 0.12 * (k % 3), flower=k % 3 == 0, seed=k)


def _square(part, plain=False):
    """The plastered square leans to the tank. Low walls at its sides lead the rain to the middle."""
    white, edge = (p.LIMESTONE, p.LIMESTONE) if plain else (p.FLOOR, p.RED)
    y0, y1 = BACK - 0.35, FAR
    nx, ny = 6, 3

    def high(x, y):
        # The sides are a little higher than the middle, so the water finds its way.
        return LOW + (HIGH - LOW) * (y - y0) / (y1 - y0) + 0.09 * abs(x - X) / WIDE

    for i in range(nx):
        for j in range(ny):
            a, c = X - WIDE + 2 * WIDE * i / nx, X - WIDE + 2 * WIDE * (i + 1) / nx
            d, e = y0 + (y1 - y0) * j / ny, y0 + (y1 - y0) * (j + 1) / ny
            part.face([(a, d, high(a, d)), (c, d, high(c, d)), (c, e, high(c, e)), (a, e, high(a, e))], part.pick(white, 0.02))
    # A low step with a red edge goes around it, as around each house. Without it, the back is only a bare wall.
    around = [(x, y + (y0 + y1) / 2) for x, y in outline.rounded(WIDE + 0.45, (y1 - y0) / 2 + 0.45, 0.4, X, 0, bend=2, step=2)]
    ground.platform(part, around, 0.5, white, band=0.14, rings=2, body=p.LIMESTONE if plain else p.LIME, edge=edge)
    corners = [(X - WIDE, y0), (X + WIDE, y0), (X + WIDE, y1), (X - WIDE, y1)]
    for n, ((ax, ay), (cx, cy)) in enumerate(zip(corners, corners[1:] + corners[:1])):
        count = max(1, round(math.dist((ax, ay), (cx, cy)) / 1.6))
        for k in range(count):
            u, v = [(ax + (cx - ax) * t, ay + (cy - ay) * t) for t in (k / count, (k + 1) / count)]
            part.face([(*u, 0), (*v, 0), (*v, high(*v)), (*u, high(*u))], part.pick(p.LIMESTONE, 0.04))
        if n:
            part.beam((ax, ay, high(ax, ay) + 0.05), (cx, cy, high(cx, cy) + 0.05), 0.3, 0.34, p.LIMESTONE if plain else p.LIME)
            if not plain:
                part.beam((ax, ay, high(ax, ay) + 0.13), (cx, cy, high(cx, cy) + 0.13), 0.33, 0.08, edge)
    if not plain:
        # The last rain still runs down the middle.
        points = [(X + 0.1, y1 - 1.1), (X - 0.14, y1 - 1.9), (X + 0.12, y0 + 1.0), (X, y0 - 0.02)]
        for (ax, ay), (cx, cy) in zip(points, points[1:]):
            w0, w1 = (0.05 + 0.13 * (y1 - q) / (y1 - y0) for q in (ay, cy))
            with part.solid():
                part.face([(cx - w1, cy, high(cx, cy) + 0.02), (cx + w1, cy, high(cx, cy) + 0.02), (ax + w0, ay, high(ax, ay) + 0.02), (ax - w0, ay, high(ax, ay) + 0.02)], tuple(min(1, v * 1.2 + 0.06) for v in p.WATER))


def _filter(b):
    """A box of stone on the dam, full of pale sand. The water sinks in at the back and comes out clean at the front."""
    x, y = SAND
    for s in (-1, 1):
        b.box(x + s * 1.05, y - 0.1, DAM - 0.3, 0.26, 1.7, 0.42, p.LIMESTONE, bevel=0.03)
    b.box(x, y - 0.9, DAM - 0.3, 2.1, 0.24, 0.34, p.LIMESTONE, bevel=0.03)
    b.box(x, y - 0.05, DAM - 0.3, 1.86, 1.5, 0.31, (0.93, 0.88, 0.74), bevel=0.0)
    for k in range(9):
        b.lump(x - 0.75 + (k % 5) * 0.36, y + 0.24 + 0.14 * (k % 2) - (k // 5) * 0.12, DAM + 0.0, (0.24, 0.2, 0.13), p.DARK_STONE, sides=5, small=True)
    # A spout of stone, and the clean water that falls from it.
    b.box(x, y - 1.13, DAM - 0.16, 0.44, 0.42, 0.1, p.LIMESTONE, bevel=0.0, bottom=True)
    tone = tuple(min(1, v * 1.16 + 0.1) for v in p.WATER)
    with b.solid():
        b.face([(x - 0.12, y - 1.36, WATER), (x + 0.12, y - 1.36, WATER), (x + 0.12, y - 1.35, DAM - 0.03), (x - 0.12, y - 1.35, DAM - 0.03)], tone)
        b.face([(x - 0.12, y - 1.35, DAM - 0.03), (x + 0.12, y - 1.35, DAM - 0.03), (x + 0.12, y - 1.0, DAM - 0.025), (x - 0.12, y - 1.0, DAM - 0.025)], tone)
    b.lathe(x, y - 1.4, WATER, [(0.42, 0.012), (0.2, 0.03)], tone, sides=9)


def _roof(m):
    """A light roof keeps the leaves of the trees out of the sand."""
    b, (x, y) = m.body, SAND
    for sx in (-1, 1):
        for v in (y - 0.95, y + 0.75):
            b.rod((x + sx * 1.32, v, DAM - 0.55), (x + sx * 1.32, v, DAM + 2.15), 0.07, p.WOOD, sides=6)
        m.roof.rod((x + sx * 1.32, y - 1.2, DAM + 2.17), (x + sx * 1.32, y + 1.0, DAM + 2.17), 0.055, p.WOOD, sides=5)
    roof = thatch.Roof(1.4, 1.0, 0.3, DAM + 2.2, pitch=1.15, eave=0.45, cx=x, cy=y - 0.1, end=0.75, cell=0.5, bend=2)
    roof.straw(m.roof, 4)


def _stairs(b):
    """Steps go over the dam and down to the water. They are wide, so two people pass with their jars."""
    y = CY - HY
    ground.stair(b, -1.2, y + 0.32, 0, DAM, 2.4, 4, run=0.34)
    for s in (-1, 1):
        b.box(-1.2 + s * 1.36, y - 0.38, 0, 0.3, 1.45, 0.66, p.LIME, bevel=0.04)
        b.box(-1.2 + s * 1.36, y - 0.38, 0.66, 0.36, 1.5, 0.1, p.RED, bevel=0.03, bottom=True)
    b.box(-1.2, y + 1.78, 0.3, 2.2, 0.42, WATER - 0.3 + 0.1, p.LIME, bevel=0.03)


def _gate(b):
    """A board of wood closes a hole in the dam. In the dry months it opens for the field."""
    x = HX
    y = CY - 0.4
    for s in (-1, 1):
        b.box(x - 0.05, y + s * 0.5, 0, 0.5, 0.26, 1.42, p.LIMESTONE, bevel=0.03)
    b.box(x - 0.05, y, 1.42, 0.42, 1.5, 0.18, p.WOOD, bevel=0.025, bottom=True)
    b.box(x + 0.02, y, 0.0, 0.09, 0.76, 0.96, p.PALE_WOOD, bevel=0.0)
    b.rod((x + 0.02, y, 0.9), (x + 0.02, y, 1.75), 0.045, p.WOOD, sides=6)
    b.rod((x + 0.02, y - 0.25, 1.72), (x + 0.02, y + 0.25, 1.72), 0.04, p.WOOD, sides=6)
    for s in (-1, 1):
        for k in range(3):
            b.box(x + 0.45 + k * 0.5, y + s * 0.42, 0, 0.47, 0.24, 0.24, p.LIMESTONE, bevel=0.04, jitter=0.02)
    with b.solid():
        b.face([(x + 0.07, y - 0.31, 0.06), (x + 1.68, y - 0.31, 0.05), (x + 1.68, y + 0.31, 0.05), (x + 0.07, y + 0.31, 0.06)], p.WATER)


def _around(b):
    y = CY - HY
    ground.yard(b, [(-3.6, y + 0.3), (-4.2, y - 1.4), (-2.2, y - 2.6), (0.6, y - 2.6), (2.4, y - 1.4), (1.8, y + 0.3)], 0.024, soft=1)
    for x, v, z, size in ((-3.16, y - 0.7, 0.02, 0.82), (-3.6, y - 1.4, 0.02, 0.66), (0.75, y - 0.95, 0.02, 0.74), (0.75, y + 0.85, DAM, 0.62)):
        goods.jar(b, x, v, z, size, band=p.CREAM if size > 0.7 else p.RED[0])
    home.turkey(b, 1.4, y - 1.3, 0.02, turn=35)
    for k in range(6):
        plants.maize(b, HX + 0.75 + (k % 2) * 0.62, CY + 0.75 + (k // 2) * 0.7, 0, 1.7 + 0.1 * (k % 3))
    # Reeds stand in the shallow water on the right side.
    for k in range(6):
        plants.grass(b, 4.75 - 0.1 * (k % 3), CY + 1.15 + k * 0.2, 0.7, 0.9, blades=4, color=p.LEAF)
    for x, v in ((-7.6, 1.9), (-7.7, -3.4), (6.9, -5.2), (-6.0, 4.1)):
        plants.agave(b, x, v, 0, 0.62, 9)


def _site(m):
    """People dig the tank, build the dam from the stones, and plaster it last. The square is the quarry of the stones."""
    one, two, three = m.stages
    ground.yard(one, outline.offset(LINE, -0.5, closed=True), 0.03, soft=1, stones=True)
    ground.yard(one, outline.offset(LINE, 1.9, closed=True), 0.05, color=p.DARK_EARTH, soft=0)
    ground.pegs(one, LINE, every=2)
    ground.pegs(one, [(X - WIDE, BACK), (X + WIDE, BACK), (X + WIDE, FAR), (X - WIDE, FAR)])
    ground.stones(one, -2.4, 5.2, across=4)
    ground.stones(one, 3.0, 5.0, across=3, rows=3)
    for x, y in ((-2.2, -0.6), (1.6, -1.4)):
        one.lathe(x, y, 0.05, [(1.0, 0), (0.62, 0.36), (0.14, 0.62)], p.DARK_EARTH, sides=9, wobble=0.08)
        goods.basket(one, x + 1.3, y - 0.2, 0.05, 0.6, fill=p.DARK_EARTH)
    home.stick(one, 0.1, -1.0, 0.05, tilt=0)
    _tank(two, plain=True)
    ground.stones(two, 1.0, 5.2, across=5, rows=3)
    ground.stones(two, -2.2, 5.6, across=3)
    for x, y in ((-1.8, -1.2), (1.4, -0.2)):
        goods.basket(two, x, y, 0.27, 0.6, fill=p.DARK_EARTH)
    _tank(three)
    _square(three, plain=True)
    _stairs(three)
    ground.plaster_pit(three, 1.6, CY - HY - 1.4, 0.7)
