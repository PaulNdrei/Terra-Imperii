"""The paper workshop: bark and rags boil in a tub, a hammer beats them, a screen lifts thin sheets, and a warm wall dries them."""

import math

from kit import furniture

from shared import cane, frame, goods, palette as p, plants, tiles, walls
from shared.hall import Hall, ground, site, terrace

F = 0.15
HALL = Hall(8.8, 5.0, 2.75, 1.45, z=F, y=1.6, eave=0.8, side=0.6, bays=3)
X, D = 4.4, 2.5
DRY = [(-4.6, -3.1), (0.2, -3.1)]  # the wall where the sheets dry


def build(m):
    b = m.body
    ground(b, [(-5.3, -4.8), (0, -5.3), (5.4, -4.8), (5.8, 0), (5.4, 4.5), (0, 4.9), (-5.4, 4.5), (-5.7, 0)], 0.02)
    terrace(b, -X - 0.35, HALL.y - D - 0.55, X + 0.35, HALL.y + D + 0.35, F)
    _house(b)
    _wall(b)
    _cook(b)
    with HALL.at(m.roof):
        cane.gable(m.roof, -X, -D, X, D, HALL.h, HALL.rise, HALL.eave, HALL.side)
    _inside(m.interior)
    m.marker("Door", 1.4, -5.3, 0)
    m.work((-1.55, 0.8, F, 180), (-2.2, -4.05, 0.02, 180), (3.1, -1.75, 0.02, 180), (0.8, 2.9, F, 90))
    m.marker("Store", -3.3, 0.55, F)
    _site(m)


def _house(b):
    with HALL.at(b):
        ring = [(X, -D), (X, D), (-X, D), (-X, -D)]
        holes = [[walls.lattice(2.5, 1.4, 0.9, 1.1, 7, p.GREEN_BAMBOO)], [walls.lattice(u, 1.4, 0.9, 1.1, 7, p.GREEN_BAMBOO) for u in (2.0, 6.8)], [walls.lattice(2.5, 1.4, 0.9, 1.1, 7, p.GREEN_BAMBOO)]]
        walls.open_house(b, ring, HALL.h, holes, walls.LIME, walls.LIME_ROOM)
        for k, (a, c) in enumerate(zip(ring, ring[1:])):
            long = math.dist(a, c)
            count = 3 if k == 1 else 2
            frame.studs(b, a, c, [min(long - 0.05, max(0.05, long * n / count)) for n in range(count + 1)] if k == 1 else [0.05, long - 0.05], HALL.h, color=p.WOOD)
        for x in HALL.marks:
            x = max(-X + 0.12, min(X - 0.12, x))
            frame.column(b, x, -D + 0.13, 0, HALL.h - 0.2, 0.12, p.WOOD)
            for side in (-1, 1):
                if abs(x + side * 0.55) < X:
                    b.beam((x, -D + 0.13, HALL.h - 0.72), (x + side * 0.5, -D + 0.13, HALL.h - 0.24), 0.09, 0.1, p.WOOD)
        b.beam((-X - 0.3, -D + 0.13, HALL.h - 0.1), (X + 0.3, -D + 0.13, HALL.h - 0.1), 0.18, 0.2, p.WOOD)
        with b.indoors():
            furniture.paving(b, -X + 0.27, -D + 0.05, X - 0.27, D - 0.27, 0.006, 1.5, colors=p.STONE)


def _sheet(part, u, z, w=0.62, h=0.8, y=-0.012, curl=False):
    """A sheet of paper on a wall. A dry one lets go at its lower corner."""
    shade = part.pick(p.PAPER, 0.012)
    if not curl:
        part.face([(u - w / 2, y, z), (u + w / 2, y, z), (u + w / 2, y, z + h), (u - w / 2, y, z + h)], shade)
        return
    k = 0.2
    part.face([(u - w / 2, y, z), (u + w / 2 - k, y, z), (u + w / 2, y, z + k), (u + w / 2, y, z + h), (u - w / 2, y, z + h)], shade)
    part.face([(u + w / 2 - k, y, z), (u + w / 2 - 0.04, y - 0.12, z + 0.05), (u + w / 2, y, z + k)], tuple(v * 0.9 for v in shade))


def _wall(b):
    """The free wall of smooth lime. A person brushes the wet sheets on both of its sides."""
    walls.yard(b, DRY, 1.95, 0.34, [(0.3, p.EARTH_FOOT), (9, p.LIME)], step=1.6)
    length = math.dist(*DRY)
    for a, c, shift in ((DRY[0], DRY[1], 0), (DRY[1], DRY[0], 3)):
        with b.along(a, c), b.placed(0, -0.17, 0):
            for row in range(2):
                for k in range(6):
                    if (k + row * 2 + shift) % 7 == 5:
                        continue
                    _sheet(b, 0.45 + k * (length - 0.9) / 5, 0.38 + row * 0.86, y=-0.022, h=0.74, curl=(k * 3 + row + shift) % 5 == 0)
    goods.table(b, -4.1, -4.2, 0.02, 0.9, 0.6, 0.55)
    for k in range(4):
        b.box(-4.1, -4.2, 0.57 + k * 0.03, 0.62, 0.44, 0.026, p.PAPER, bevel=0.0, jitter=0.012)


def _cook(b):
    """The large tub on a fire, where the bark gets soft, and the bark itself."""
    x, y = 3.15, -3.1
    b.lathe(x, y, 0.0, [(0.88, 0), (0.8, 0.66)], p.EARTH_WALL, sides=12, smooth=False)
    b.lathe(x, y, 0.65, [(0.74, 0), (0.82, 0.5), (0.72, 0.5), (0.68, 0.3)], p.WOOD, sides=12, smooth=False, top=False)
    b.lathe(x, y, 0.78, [(0.75, 0), (0.772, 0), (0.786, 0.08), (0.76, 0.08)], p.BAMBOO, sides=12, smooth=False, top=False)
    b.lathe(x, y, 1.0, [(0.71, 0), (0.1, 0.03)], p.PULP, sides=12)
    # The mouth of the fire looks to the right.
    b.box(x + 0.72, y, 0, 0.34, 0.72, 0.52, p.EARTH_FOOT, bevel=0.0)
    b.box(x + 0.885, y, 0.0, 0.02, 0.42, 0.36, p.SOOT, bevel=0.0)
    b.lathe(x + 0.99, y, 0.02, [(0.2, 0), (0.08, 0.05)], p.SOOT, sides=7)
    goods.flames(b, x + 0.99, y, 0.05, 0.42)
    b.rod((x + 0.95, y - 0.1, 0.06), (x + 1.55, y - 0.18, 0.06), 0.05, p.BARK, sides=5, end_color=p.PALE_WOOD)
    b.rod((x + 0.95, y + 0.1, 0.06), (x + 1.5, y + 0.22, 0.06), 0.05, p.BARK, sides=5, end_color=p.PALE_WOOD)
    b.beam((x - 0.2, y + 0.25, 1.0), (x + 0.25, y - 0.62, 1.85), 0.06, 0.06, p.PALE_WOOD)
    goods.firewood(b, 4.75, -4.05, 0.02, 0.8, 5, 3)
    # Bundles of bark and a basket of old rags and nets.
    for k in range(3):
        with b.placed(1.7 + (k % 2) * 0.34, -4.35, 0.02 + (k // 2) * 0.3, turn=8 * k):
            b.rod((0, -0.45, 0.17), (0, 0.45, 0.17), 0.165, p.BARK, sides=7, end_color=p.PULP)
            for v in (-0.25, 0.25):
                b.rod((0, v - 0.025, 0.17), (0, v + 0.025, 0.17), 0.178, p.HEMP, sides=7)
    goods.basket(b, 0.95, -4.2, 0.02, 0.62, fill=p.HEMP, heaped=False)
    for k, shade in enumerate((p.HEMP, p.BLUE_GREEN, p.HEMP, p.RED[0], p.CLOTH[5])):
        a = k * 1.35
        b.lump(0.95 + math.cos(a) * 0.13, -4.2 + math.sin(a) * 0.13, 0.26, (0.26, 0.2, 0.17), shade, sides=5, rough=0.25, small=True)
    plants.bamboo(b, 5.0, -1.1, 0, 7, 3.7, 0.7, seed=9)


def _inside(i):
    # The vat: a wide tub of planks full of thin pulp, with the screen on it.
    x, y = -1.55, 1.9
    for side in (-1, 1):
        i.box(x + side * 0.93, y, F, 0.08, 1.24, 0.8, p.WOOD, bevel=0.0)
        i.box(x, y + side * 0.6, F, 1.8, 0.08, 0.8, p.WOOD, bevel=0.0)
        i.box(x + side * 0.7, y, F + 0.18, 0.09, 1.34, 0.09, p.DARK_WOOD, bevel=0.0, bottom=True)
    i.face([(x - 0.89, y - 0.56, F + 0.64), (x + 0.89, y - 0.56, F + 0.64), (x + 0.89, y + 0.56, F + 0.64), (x - 0.89, y + 0.56, F + 0.64)], p.PULP)
    with i.placed(x + 0.1, y - 0.12, F + 0.81):
        for side in (-1, 1):
            i.box(side * 0.48, 0, 0, 0.05, 1.16, 0.05, p.BAMBOO, bevel=0.0, bottom=True)
            i.box(0, side * 0.5, 0.045, 1.0, 0.05, 0.05, p.BAMBOO, bevel=0.0, bottom=True)
        i.box(0, 0, 0.01, 0.92, 0.95, 0.02, p.PAPER[0], bevel=0.0, bottom=True)
    # The pile of wet sheets under a beam with a stone.
    with i.placed(-3.45, 2.6, F):
        i.box(0, 0, 0, 0.95, 0.75, 0.3, p.DARK_WOOD, bevel=0.0)
        for k in range(5):
            i.box(0, 0, 0.3 + k * 0.055, 0.72, 0.55, 0.05, p.PAPER, bevel=0.0, jitter=0.01)
        i.box(0, 0, 0.575, 0.85, 0.65, 0.07, p.WOOD, bevel=0.0)
        i.box(0, 0.98, 0, 0.16, 0.12, 0.95, p.DARK_WOOD, bevel=0.0)
        i.beam((0, 0.98, 0.72), (0, -0.95, 0.72), 0.12, 0.12, p.WOOD)
        i.rod((0, -0.82, 0.66), (0, -0.82, 0.42), 0.025, p.HEMP, sides=4)
        i.lump(0, -0.82, 0.12, (0.4, 0.36, 0.34), p.ROCK, sides=7, rough=0.1)
    # The hammer for the bark, beside the tub with the pulp.
    goods.trip_hammer(i, 1.95, 2.9, F, turn=0, fill=p.BARK[0])
    goods.vat(i, 0.35, 3.75, F, 0.36, 0.55, fill=p.PULP)
    goods.vat(i, 1.25, 3.75, F, 0.36, 0.55, fill=p.WATER)
    # Ready paper: flat piles, rolls, and a writer who tries it with ink.
    goods.shelf(i, 3.95, 0.75, F, 2.0, 1.5, 0.45, 3, lambda q, x, y, z, n: _paper(q, x, y, z, n), 0.5, turn=-90)
    goods.mat(i, 1.75, 0.45, F + 0.006, 1.3, 1.0)
    goods.low_table(i, 1.75, 0.65, F, 1.0, 0.45, 0.3)
    i.box(1.7, 0.62, F + 0.312, 0.4, 0.3, 0.008, p.PAPER[2], bevel=0.0)
    i.box(2.08, 0.66, F + 0.31, 0.12, 0.16, 0.03, p.INK, bevel=0.0)
    i.rod((1.38, 0.62, F + 0.325), (1.38, 0.86, F + 0.325), 0.014, p.BAMBOO, sides=5)


def _paper(part, x, y, z, n):
    if n % 3 == 1:
        for k, (u, h) in enumerate(((-0.08, 0.055), (0.05, 0.055), (-0.015, 0.16))):
            part.rod((x + u, y - 0.17, z + h), (x + u, y + 0.17, z + h), 0.058, p.PAPER[k], sides=6)
    else:
        for k in range(3):
            part.box(x, y, z + k * 0.052, 0.38, 0.32, 0.046, p.PAPER, bevel=0.0, jitter=0.01)


def _site(m):
    a = [(HALL, (X, -D), (X, D)), (HALL, (X, D), (-X, D)), (HALL, (-X, D), (-X, -D))]
    site(m, [HALL], a, 1.6, tiled=False, yards=[(*DRY, 1.9)], base=(-4.8, -3.6, 4.8, HALL.y + D))
    # The first canes of the roof.
    with HALL.at(m.stages[2]):
        one = HALL.slopes()[0]
        f, low = one.pitch, min(q[1] for q in one.points)
        corners = [tuple(f.at + f.along * u + f.up * v) for u, v in ((one.left, low), (one.left + 4.2, low), (one.left + 4.2, 1.6), (one.left, 1.6))]
        cane.slope(m.stages[2], tiles.Slope(f, corners), joints=2)
