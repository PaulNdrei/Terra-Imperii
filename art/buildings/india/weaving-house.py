"""The weaving house: a long hall of mud with looms that lie near the floor, and white cotton that dries before it."""

import math

from shared import frame, goods, palette as p, vault, walls
from shared.hut import Hut, floor, ground, site

F = 0.16
HALL = Hut(10.4, 4.6, 2.5, 2.0, z=F, y=1.55, eave=0.5, side=0.45, prow=0.45, drop=0.32, layers=7, cell=0.8, front=(-5.08, -1.75, 1.65, 5.08), windows=(1.25, 1.25), finials=3)
W, D = HALL.w / 2, HALL.d / 2
WALL = 1.75  # to the right of this place the front is closed
FRONT = HALL.y - D


def build(m):
    b = m.body
    ground(b, [(-5.6, -4.2), (0, -4.7), (5.6, -4.2), (6.0, 0), (5.6, 4.4), (0, 4.8), (-5.6, 4.4), (-6.0, 0)], 0.02)
    _hall(b)
    _yard(b)
    HALL.roof(m.roof)
    for x in (-3.3, 0.0, 3.3):
        vault.dormer(m.roof, x, FRONT - 0.36, F + HALL.h + 0.62, 1.25, 0.75, 1.8)
    _looms(m.interior)
    _store(m.interior)
    m.marker("Door", -1.65, -4.3, 0)
    m.work((-3.35, 1.35, F, 0), (0.0, 1.35, F, 0), (-3.9, -2.55, 0.02, 180), (3.55, 0.6, F, 180), (1.3, -2.55, 0.02, 180))
    m.marker("Store", 2.75, 2.2, F)
    _site(m)


def _hall(b):
    with b.placed(0, HALL.y, 0):
        floor(b, -W - 0.3, -D - 0.75, W + 0.3, D + 0.3, F - 0.006)
    with HALL.at(b):
        # The side of the looms is open to the light.
        holes = [[walls.door(1.9, 1.2, 2.0)], [walls.arch(2.3, 0.8, 0.95, 1.0)], [walls.arch(u, 0.8, 0.95, 1.0) for u in (1.6, 5.2, 8.6)], [walls.arch(2.3, 0.8, 0.95, 1.0)]]
        walls.open_house(b, [(WALL, -D), (W, -D), (W, D), (-W, D), (-W, -D)], HALL.h, holes, step=1.8)
        walls.inner(b, (WALL + 0.12, -D + 0.02), (WALL + 0.12, D - 0.24), HALL.h - 0.01, [walls.gap(3.2, 1.0, 2.05)])
        for x, arms in ((-W + 0.1, (1,)), (-1.75, (-1, 1)), (WALL - 0.1, (-1,))):
            frame.post(b, x, -D + 0.1, 0, HALL.h - 0.16, 0.17, brace=0.5, arms=arms)
        b.beam((-W, -D + 0.1, HALL.h - 0.09), (WALL + 0.2, -D + 0.1, HALL.h - 0.09), 0.18, 0.17, p.TIMBER)


def loom(part, x, y, z, cloth=p.COTTON, stripe=p.RED[0], done=0.42):
    """The threads lie flat between two beams. The weaver sits at the back (+y), and pulls the comb that hangs from a frame."""
    with part.placed(x, y, z):
        near, far, w, h = 0.95, -1.05, 1.1, 0.4
        for v in (near, far):
            for s in (-1, 1):
                part.box(s * (w / 2 + 0.1), v, 0, 0.1, 0.1, h + 0.1, p.DARK_TIMBER, bevel=0.0)
            part.rod((-w / 2 - 0.2, v, h), (w / 2 + 0.2, v, h), 0.055, p.TIMBER, sides=7)
        middle = near + (far - near) * done
        part.box(0, (near + middle) / 2, h + 0.035, w, near - middle, 0.025, cloth, bevel=0.0, bottom=True)
        for k in range(3):
            part.box(0, near - 0.16 - k * 0.22, h + 0.045, w + 0.004, 0.05, 0.022, stripe, bevel=0.0, bottom=True)
        for k in range(12):
            u = -w / 2 + 0.05 + (w - 0.1) * k / 11
            part.beam((u, middle, h + 0.045), (u, far, h + 0.045), 0.02, 0.016, p.COTTON, ends=False)
        # The frame with the comb.
        at = middle - 0.3
        for s in (-1, 1):
            part.box(s * (w / 2 + 0.16), at, 0, 0.08, 0.08, 1.45, p.TIMBER, bevel=0.0)
            part.beam((s * w * 0.32, at, h + 0.24), (s * w * 0.32, at, 1.42), 0.018, 0.018, p.OLD_THATCH, up=(0, 1, 0), ends=False)
        part.box(0, at, 1.4, w + 0.5, 0.08, 0.08, p.TIMBER, bevel=0.0, bottom=True)
        for v in (h - 0.12, h + 0.2):
            part.box(0, at, v, w - 0.04, 0.05, 0.05, p.PALE_TIMBER, bevel=0.0, bottom=True)
        for k in range(8):
            part.box(-w / 2 + 0.1 + (w - 0.2) * k / 7, at, h - 0.08, 0.018, 0.02, 0.29, p.COTTON, bevel=0.0)
        part.lump(w / 2 - 0.25, middle - 0.1, h + 0.05, (0.24, 0.07, 0.06), p.DARK_TIMBER, sides=6, rough=0.02, small=True)


def _looms(i):
    for x, cloth, stripe in ((-3.35, p.COTTON, p.RED[0]), (0.0, p.COTTON, p.BLUE)):
        goods.mat(i, x, 1.5, F - 0.008, 1.0, 0.75)
        loom(i, x, 0.0, F, cloth, stripe)
        goods.basket(i, x + 0.95, 1.35, F, 0.42, fill=p.COTTON, things=[p.COTTON, stripe], count=6)
    # Balls of thread in a rack at the back wall.
    goods.shelf(i, -1.65, 3.35, F, 1.7, 1.2, 0.36, 3, _ball, 0.26)
    goods.chest(i, 0.7, 3.2, F, 0.9)


def _ball(part, x, y, z, n):
    part.lump(x, y, z, (0.2, 0.2, 0.19), (p.COTTON, p.COTTON, p.RED[1], p.COTTON, p.GOLD, p.COTTON, p.BLUE)[n % 7], sides=7, rough=0.04, smooth=True, small=True)


def _store(i):
    """The finished cloth, the cotton of the morning, and a bench where the master looks at each piece."""
    goods.shelf(i, 4.75, 2.1, F, 2.0, 1.35, 0.4, 3, lambda q, x, y, z, n: q.box(x, y, z, 0.34, 0.3, 0.2, p.CLOTH[n % 6], bevel=0.03), 0.4, turn=-90)
    for x, y, size in ((2.4, 3.25, 0.7), (3.15, 3.3, 0.6), (3.85, 3.25, 0.66)):
        goods.basket(i, x, y, F, size, fill=p.COTTON, heaped=0.42, things=p.COTTON, count=6)
    goods.bench(i, 3.6, -0.15, F, 1.3, 0.5, 0.34)
    i.box(3.6, -0.15, F + 0.34, 0.9, 0.42, 0.03, p.COTTON, bevel=0.0)
    for s in (-1, 1):
        i.box(3.6 + s * 0.32, -0.15, F + 0.345, 0.06, 0.424, 0.034, p.RED[0], bevel=0.0)


def _yard(b):
    # Long white cloth over two lines, and two jars of color.
    for y, x0, x1, cloth in ((-3.45, -5.0, -2.6, [p.COTTON, p.RED[0], p.COTTON, p.GOLD]), (-3.45, 0.1, 2.5, [p.COTTON, p.BLUE, p.COTTON, p.RED[1]])):
        for x in (x0, x1):
            b.rod((x, y, 0), (x, y, 1.78), 0.05, p.TIMBER, sides=6)
        b.rod((x0 - 0.15, y, 1.8), (x1 + 0.15, y, 1.8), 0.04, p.BAMBOO, sides=6)
        goods.hung(b, (x0 + 0.12, y), (x1 - 0.12, y), 1.84, cloth, 1.25, 0.5)
    for x, fill in ((3.35, p.BLUE), (4.2, p.RED[0])):
        goods.vat(b, x, -2.2, 0.02, 0.36, 0.55, fill=fill)
    goods.basket(b, 5.0, -2.0, 0.02, 0.62, fill=p.COTTON, heaped=0.42)
    # Cotton bushes at the side.
    for x, y in ((3.6, -3.7), (4.4, -3.55), (5.15, -3.75)):
        cotton(b, x, y, 0)


def cotton(part, x, y, z):
    """A low bush with open white balls."""
    part.rod((x, y, z), (x, y, z + 0.35), 0.03, p.BARK, sides=5)
    part.lump(x, y, z + 0.18, (0.66, 0.66, 0.62), p.LEAF, sides=7, rough=0.18, vary=0.07)
    for k in range(6):
        a, h = k * 2.4, (0.42, 0.6, 0.5, 0.72, 0.34, 0.66)[k]
        d = 0.27 if h < 0.6 else 0.17
        part.lump(x + d * math.cos(a), y + d * math.sin(a), z + h, (0.15, 0.15, 0.13), p.COTTON, sides=5, rough=0.1, small=True)


def _site(m):
    lines = [(HALL, (WALL, -D), (2.95, -D)), (HALL, (4.35, -D), (W, -D)), (HALL, (W, -D), (W, D)), (HALL, (W, D), (-W, D)), (HALL, (-W, D), (-W, -D))]
    site(m, [HALL], lines, base=(-W, -3.2, W, HALL.y + D))
