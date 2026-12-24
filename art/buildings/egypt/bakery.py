"""Bread and beer under one hand, as in the model of Meketre: a room for the dough, and a yard with ovens and vats."""

import math

from shared import goods, ground, palette as e, roofs, walls
from shared.outline import rim, surface

X0, XM, X1, Y0, Y1 = -5.9, 0.0, 5.9, -3.7, 3.9  # the room lies on the left of XM, and the yard on its right
H, F = 2.7, 0.1
T = walls.THICK
ROOM = walls.rectangle(X0, Y0, XM, Y1)
YARD = walls.rectangle(XM - 0.4, Y0 + 0.2, X1, Y1)
GATE = (2.35, 3.85)
SHOP = 1.75  # the open counter to the street


def build(m):
    b = m.body
    skirt = [(0.5, e.MUD_DARK), (0.62, e.LIME), (9, e.MUD)]
    holes = [
        [walls.gap(SHOP, 2.0, 1.15, 0.95), walls.door(4.55, 1.1, 2.05, F, leaf=e.GREEN)],
        [walls.gap(2.2, 1.2, 2.1, F)],
        [walls.window(1.6), walls.window(4.2)],
        [walls.window(2.0), walls.window(5.4)],
    ]
    walls.enclosure(b, ROOM, H, holes, skirt, [(0.9, e.MUD_PALE), (9, e.LIME)], step=1.3)
    walls.worn(b, ROOM[3], ROOM[0], 3.7, 1.0, rows=5, wide=3)
    with b.indoors():
        surface(b, ROOM, F, e.FLOOR, inset=T - 0.02)
    rim(b, YARD, 0, 1.45, e.MUD, thick=0.36, gaps=[(0, *GATE), (3, 0.3, Y1 - Y0 - 0.5)], bands=[(0.45, e.MUD_DARK)], step=1.4)
    _front(b)
    _ovens(b)
    _brewery(m)
    _roof(m.roof)
    _room(m.interior)
    m.marker("Door", X0 + 4.55, Y0 - 1.0, 0)
    m.work((-3.2, 0.95, F, 0), (3.1, 1.55, 0.03, 180), (2.0, -1.35, 0.03, -90), (-1.12, 1.9, F, 180))
    m.marker("Store", -1.3, 0.4, F)
    m.marker("StockFlour_2x2x1", -3.91, 2.36, F)
    m.marker("StockWater_2x2x1", -2.23, 2.46, F)
    m.marker("StockBread_3x1x2", -4.41, -1.7, F)
    _site(m.stages)


def _front(b):
    ground.yard(b, [(-5.6, Y0 + 0.2), (-5.9, Y0 - 1.0), (-2.0, Y0 - 1.8), (2.5, Y0 - 1.8), (5.4, Y0 - 1.0), (5.2, Y0 + 0.4)])
    # The counter: bread for everybody who passes.
    x = X0 + SHOP
    b.box(x, Y0 + 0.12, 0.88, 2.35, 0.75, 0.1, e.MUD_PALE, bevel=0.03, bottom=True)
    b.box(x, Y0 + 0.1, 2.08, 2.5, 0.3, 0.16, e.WOOD, bevel=0.02, bottom=True)
    for k in range(5):
        goods.cone_loaf(b, x - 0.85 + k * 0.2, Y0 + 0.0 + (k % 2) * 0.16, 0.98, 0.3)
    for k in range(6):
        goods.flat_loaf(b, x + 0.35 + (k % 3) * 0.27, Y0 - 0.05 + (k // 3) * 0.27, 0.98, 0.25)
    for side in (-1.25, 1.25):
        b.rod((x + side, Y0 - 1.2, 0), (x + side, Y0 - 1.2, 2.05), 0.05, e.PALM_WOOD, sides=6)
        b.beam((x + side, Y0 - 1.3, 2.03), (x + side, Y0 + 0.2, 2.42), 0.07, 0.07, e.PALM_WOOD)
    b.rod((x - 1.4, Y0 - 1.2, 2.06), (x + 1.4, Y0 - 1.2, 2.06), 0.045, e.PALM_WOOD, sides=5)
    count, wide = 7, 2.9
    grid = [[(x - wide / 2 + wide * i / count, Y0 - 1.4 + 1.55 * t, 2.12 + 0.4 * t - 0.09 * math.sin(math.pi * t)) for i in range(count + 1)] for t in (0, 0.5, 1)]
    shades = [b.pick(e.GREEN if i in (0, count - 1) else e.LINEN[i % 2], 0.02) for i in range(count)]
    with b.solid():
        b.sheet(grid, lambda _r, i: shades[i], thick=0.04)
    goods.basket(b, x - 1.45, Y0 - 0.45, 0.02, 0.55, fill=e.BREAD)
    goods.basket(b, x + 0.9, Y0 - 0.5, 0.02, 0.6, fill=e.GRAIN)
    goods.jar(b, -0.15, Y0 - 0.35, 0.02, 0.85, painted=True)


def _ovens(b):
    """Three round ovens along the back wall, with the molds that wait for the dough."""
    ground.yard(b, [(XM, Y0 + 0.4), (X1 - 0.2, Y0 + 0.4), (X1 - 0.2, Y1 - 0.2), (XM, Y1 - 0.2)], 0.03, color=e.FLOOR, soft=0)
    for k, (x, size) in enumerate(((1.75, 1.05), (3.1, 1.2), (4.55, 1.05))):
        goods.oven(b, x, 2.85, 0.03, size, fire=True)
        if k != 1:
            for n in range(4):
                a = n * 1.57 + 0.4
                goods.mold(b, x + math.cos(a) * 0.3 * size, 2.85 + math.sin(a) * 0.3 * size, 0.03 + 0.97 * size, 0.24)
    for i in range(9):
        goods.mold(b, 4.9 + (i % 3) * 0.24, 1.2 - (i // 3) * 0.25, 0.03, 0.3)
    for i in range(7):
        b.rod((0.35 + (i % 4) * 0.15, 2.3, 0.1 + (i // 4) * 0.14), (0.37 + (i % 4) * 0.15, 3.35, 0.1 + (i // 4) * 0.14), 0.07, e.PALM_WOOD, sides=5, end_color=e.REED[0])


def _brewery(m):
    """Old bread and water go through a sieve into the vats, and the beer waits in jars."""
    b, r = m.body, m.roof
    for k, (x, y, size) in enumerate(((0.95, -1.35, 1.0), (0.95, -2.55, 0.92))):
        _vat(b, x, y, size, e.BEER if k else e.BREAD[0])
    # A stand with the sieve over a jar.
    goods.table(b, 2.9, -2.35, 0.03, 0.9, 0.6, 0.62)
    b.lathe(2.9, -2.35, 0.65, [(0.14, 0), (0.3, 0.16), (0.32, 0.24)], e.REED, sides=9, top=False, smooth=False)
    b.lathe(2.9, -2.35, 0.8, [(0.28, 0), (0.08, 0.08)], e.BREAD[2], sides=9)
    for k in range(8):
        goods.seal(b, 5.2 - (k % 2) * 0.5, -0.35 - (k // 2) * 0.62, 0.03, 0.8, e.CLAY)
    for x in (0.3, 3.5):
        for y in (-3.05, -0.5):
            b.rod((x, y, 0), (x, y, 2.3 + (0.12 if y > -1 else 0)), 0.055, e.PALM_WOOD, sides=6)
    roofs.shade(r, 0.15, -3.2, 3.65, -0.3, 0.02, height=2.32, posts=False)


def _vat(b, x, y, s, fill):
    b.lathe(x, y, 0.03, [(0.28 * s, 0), (0.46 * s, 0.4 * s), (0.45 * s, 0.68 * s), (0.5 * s, 0.76 * s), (0.4 * s, 0.76 * s)], b.pick(e.CLAY), sides=11, top=False)
    b.lathe(x, y, 0.03 + 0.66 * s, [(0.44 * s, 0), (0.1 * s, 0.03)], fill, sides=11)


def _roof(r):
    roofs.flat_roof(r, ROOM, H)
    z = H + roofs.UP
    goods.rug(r, -4.0, 1.7, z, 2.2, 1.7, turn=3, border=e.MAT[1])
    goods.heap(r, -4.3, 1.8, z + 0.02, 1.1, e.GRAIN)
    goods.heap(r, -3.4, 1.4, z + 0.02, 0.8, e.GRAIN)
    roofs.wind_catcher(r, -1.4, 2.3, z, size=1.0)
    for k in range(5):
        goods.mold(r, -1.2 + (k % 3) * 0.3, -2.0 - (k // 3) * 0.3, z, 0.32)
    goods.jar(r, -4.9, -2.5, z, 0.75)
    goods.jar(r, -4.35, -2.65, z, 0.65, painted=True)
    goods.basket(r, -2.4, -2.4, z, 0.55, fill=e.GRAIN)


def _room(i):
    # Grain becomes flour on the left, the dough gets its form on the table.
    for y in (0.35, 1.6):
        goods.quern(i, -4.85, y, F, turn=-90)
    goods.basket(i, -5.1, -0.55, F, 0.5, fill=e.GRAIN)
    goods.basket(i, -5.05, 2.65, F, 0.5, fill=[e.LINEN[0]])
    goods.table(i, -3.05, 0.05, F, 1.9, 0.8, 0.7)
    for k in range(5):
        i.lump(-3.75 + k * 0.34, 0.1 - (k % 2) * 0.18, F + 0.7, (0.25, 0.25, 0.14), e.LINEN[1], sides=7, rough=0.05, smooth=True)
    goods.shelf(i, -2.9, 3.28, F, w=2.3, h=1.7, rows=4, goods=lambda p, x, y, z, n: goods.cone_loaf(p, x, y, z, 0.27) if n % 3 else goods.flat_loaf(p, x, y, z, 0.27))
    # A trough where the bakers tread the dough with their feet.
    i.lathe(-1.12, 2.85, F, [(0.45, 0), (0.55, 0.42), (0.58, 0.5), (0.48, 0.5)], e.CLAY[2], sides=11, top=False)
    i.lathe(-1.12, 2.85, F + 0.4, [(0.54, 0), (0.12, 0.08)], e.LINEN[1], sides=11)
    for k in range(3):
        goods.jar(i, -5.15 + k * 0.5, -2.75, F, 0.75)
    for k in range(6):
        goods.mold(i, -0.75 - (k % 2) * 0.27, -0.35 - (k // 2) * 0.27, F, 0.3)
    goods.stool(i, -2.9, -1.6, F, turn=15)


def _site(parts):
    one, two, three = parts
    ground.marked(one, X0, Y0, X1, Y1)
    door = [(0, 4.0, 5.1), (1, 1.6, 2.8)]
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, [(X0 - 0.4, Y0 - 0.5), (X1 + 0.4, Y0 - 0.5), (X1 + 0.4, Y1 + 0.4), (X0 - 0.4, Y1 + 0.4)], 0.03)
        ground.brick_walls(part, ROOM, H, share, door, rest=(3, 2.6))
        ground.brick_walls(part, YARD, 1.35, share, [(0, *GATE), (3, 0.0, Y1 - Y0 - 0.2)], thick=0.34)
    ground.heaps(two, -3.0, 0.4)
    for x, size in ((1.75, 1.05), (3.1, 1.2), (4.55, 1.05)):
        three.lathe(x, 2.85, 0.03, [(0.5 * size, 0), (0.45 * size, 0.5 * size), (0.3 * size, 0.5 * size), (0.32 * size, 0.0)], e.WET_BRICKS, sides=10, smooth=False, top=False)
    ground.beams(three, ROOM, H)
