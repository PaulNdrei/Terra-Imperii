"""The storehouse (koshthagara): a high roof over the middle, two low ones at its sides, and one room for each kind of good."""

import math

from shared import frame, goods, palette as p, vault, walls
from shared.hut import Hut, clay_heap, floor, ground, site

F = 0.35  # high enough to keep the grain dry
W = 5.7  # half of the width
Y0, Y1 = -1.0, 4.4  # the closed rooms. The front of them is an open porch
PORCH = -3.3  # the posts of the porch
H, TOP = 2.7, 4.25  # the walls, and the foot of the high roof
NAVE = Hut(W * 2 - 0.2, 3.4, TOP, 1.75, z=F, y=0.95, eave=0.45, side=0.45, prow=0.45, drop=0.3, layers=7, cell=0.75, finials=5, windows=(1.25, 1.25), wall=p.LIME)
SPLIT = (-1.9, 1.9)  # the walls between the three rooms


def build(m):
    b = m.body
    ground(b, [(-6.4, -4.3), (0, -5.2), (6.4, -4.3), (6.8, 0), (6.4, 4.8), (0, 5.2), (-6.4, 4.8), (-6.8, 0)], 0.02)
    floor(b, -W - 0.2, PORCH - 0.35, W + 0.2, Y1 + 0.2, F, p.TERRACE)
    b.box(0, PORCH - 0.52, 0, 2.6, 0.36, F - 0.16, p.SANDSTONE, bevel=0.02)
    _walls(b)
    _porch(b)
    _roof(m.roof)
    _grain(m.interior)
    _oil(m.interior)
    _salt(m.interior)
    m.marker("Door", 0, PORCH - 1.7, 0)
    m.work((-0.9, -1.75, F, 0), (0, 0.6, F, 180))
    m.marker("Store", 0, 2.2, F)
    _site(m)


def _walls(b):
    with b.placed(0, 0, F):
        holes = [[walls.door(2.0, 1.25, 2.05), walls.door(W, 1.5, 2.1, color=p.RED), walls.door(W * 2 - 2.0, 1.25, 2.05)], [walls.grille(2.7)], [walls.grille(u) for u in (2.0, W, W * 2 - 2.0)], [walls.grille(2.7)]]
        walls.house(b, walls.rectangle(-W, Y0, W, Y1), H, holes, walls.brick(H, 0.34), walls.LIME_ROOM, step=1.9)
        for x in SPLIT:
            walls.inner(b, (x, Y0 + 0.25), (x, Y1 - 0.25), H - 0.01, bands=walls.LIME_ROOM)


def _porch(b):
    """The porch keeps the rain off the sacks while people weigh them."""
    top = 2.62
    for x in (-W + 0.1, -3.4, -1.2, 1.2, 3.4, W - 0.1):
        frame.pillar(b, x, PORCH, F, top - F, 0.12, color=p.TIMBER, fine=False)
    b.beam((-W - 0.2, PORCH, top + 0.07), (W + 0.2, PORCH, top + 0.07), 0.17, 0.16, p.TIMBER)
    for a, c in ((-W + 0.1, -1.2), (1.2, W - 0.1)):
        frame.railing(b, [(a + 0.12, PORCH), (c - 0.12, PORCH)], F, 0.62, step=1.1, bars=2)
    # The scale of the storekeeper: a beam on a rope with two pans.
    x, y, hang = 0.55, -2.15, 1.75
    b.beam((x, -1.3, top + 0.35), (x, PORCH + 0.1, top + 0.02), 0.09, 0.1, p.TIMBER)
    b.beam((x, y, F + hang), (x, y, top + 0.2), 0.025, 0.025, p.OLD_THATCH, up=(0, 1, 0), ends=False)
    b.beam((x - 0.6, y, F + hang), (x + 0.6, y, F + hang), 0.05, 0.05, p.DARK_TIMBER)
    for s in (-1, 1):
        for k in range(3):
            a = k * math.tau / 3
            b.beam((x + s * 0.55 + math.cos(a) * 0.2, y + math.sin(a) * 0.2, F + 0.98), (x + s * 0.55, y, F + hang), 0.016, 0.016, p.OLD_THATCH, ends=False)
        b.lathe(x + s * 0.55, y, F + 0.92, [(0.08, 0), (0.23, 0.07), (0.21, 0.075)], p.COPPER, sides=9, smooth=False, bottom=True)
    b.lathe(x - 0.55, y, F + 0.96, [(0.15, 0), (0.04, 0.12)], p.GRAIN, sides=7)
    b.box(x + 0.55, y, F + 0.96, 0.14, 0.14, 0.1, p.STONE, bevel=0.02)
    for x, fill in ((2.15, p.GRAIN), (2.76, None), (2.6, None)):
        goods.sack(b, x, -1.62 if x != 2.6 else -2.2, F, 0.62, fill=fill)
    for k, x in enumerate((-2.62, -1.82, -4.9)):
        goods.store_jar(b, x, -1.6, F, (0.95, 0.85, 1.0)[k])
    goods.basket(b, 4.7, -1.65, F, 0.6, fill=p.HUSK[0])


def _roof(r):
    NAVE.roof(r)
    y0, y1 = NAVE.y - NAVE.d / 2, NAVE.y + NAVE.d / 2
    high = F + 3.35
    front = (y0 - PORCH + 0.55, high - 2.42)
    back = (Y1 - y1 + 0.5, high - F - H + 0.28)
    vault.pent(r, -W - 0.35, W + 0.35, y0 + 0.02, high, *front, layers=6)
    with r.placed(0, y1 - 0.02, 0, turn=180):
        vault.pent(r, -W - 0.35, W + 0.35, 0, high, *back, layers=4)
    # The white wall of the high part, with holes for the air between red posts.
    for y, turn in ((y0, 0), (y1, 180)):
        with r.placed(0, y, F, turn=turn):
            w = NAVE.w / 2
            r.box(0, 0.12, H - 0.02, w * 2, 0.24, TOP - H + 0.02, p.LIME, bevel=0.0)
            for k in range(7):
                x = -w + 0.1 + (w * 2 - 0.2) * k / 6
                r.box(x, 0.0, H, 0.18, 0.14, TOP - H, p.RED, bevel=0.0)
                if k < 6:
                    # Dark slits under the high roof let the warm air out.
                    r.box(x + (w * 2 - 0.2) / 12, 0.0, 3.42, 1.0, 0.05, 0.3, p.SOOT, bevel=0.0, bottom=True)
    for s in (-1, 1):
        x = s * NAVE.w / 2
        r.box(x - s * 0.12, NAVE.y, F + H - 0.02, 0.24, NAVE.d, TOP - H + 0.02, p.LIME, bevel=0.0)
        # The ends of the low roofs are closed with boards.
        for y, way, (deep, fall), wall in ((y0, -1, front, y0 - Y0), (y1, 1, back, Y1 - y1)):
            end = y + way * wall
            low = high - fall * wall / deep
            for out, flip in ((0.0, 1), (-0.1, -1)):
                points = [(x + s * out, y, F + H - 0.01), (x + s * out, end, F + H - 0.01), (x + s * out, end, low), (x + s * out, y, high)]
                r.face(points[:: way * s * flip], p.TIMBER[1])


def _grain(i):
    """Heaps of rice and barley between low walls."""
    for n, (y, fill) in enumerate(((3.25, p.RICE), (1.6, p.GRAIN))):
        i.box(-4.05, y - 0.78, F, 2.6, 0.12, 0.6, p.TIMBER, bevel=0.0)
        i.lump(-4.05, y, F, (2.5, 1.45, 0.72), fill, sides=11, rough=0.06, vary=0.02)
    i.box(-2.72, 2.4, F, 0.12, 3.4, 0.6, p.TIMBER, bevel=0.0)
    goods.sack(i, -2.35, -0.3, F, 0.6, fill=p.RICE)
    goods.basket(i, -4.95, -0.2, F, 0.55, fill=p.GRAIN)


def _oil(i):
    """Jars of oil stand in two rows on rings of straw. Honey and pepper lie on the shelf."""
    for n, (x, y) in enumerate(((-1.36, 3.7), (-0.45, 3.68), (0.45, 3.7), (1.36, 3.68), (-1.36, 2.85), (1.36, 2.85))):
        goods.store_jar(i, x, y, F, 0.9, lid=n % 3 != 1, fill=p.OIL)
    goods.shelf(i, -1.55, 0.7, F, 1.5, 1.2, 0.36, 3, lambda q, x, y, z, n: goods.pot(q, x, y, z, 0.28, p.BLACK if n % 3 == 0 else p.CLAY, lid=n % 2 == 0, sides=6), 0.34, turn=90)
    goods.sack(i, 1.4, 0.9, F, 0.6, fill=p.SPICE[2])
    goods.sack(i, 1.4, 0.2, F, 0.56, fill=p.SPICE[0])


def _salt(i):
    """White salt in a heap, cakes of brown sugar on a rack, and ginger in baskets."""
    i.lump(4.4, 3.3, F, (2.0, 1.7, 0.95), p.SALT, sides=11, rough=0.06, vary=0.015)
    goods.tray(i, 3.5, 2.05, F, 0.34, p.SALT)
    goods.shelf(i, 5.15, 0.6, F, 1.7, 1.2, 0.4, 3, sugar, 0.27, turn=-90)
    goods.basket(i, 2.45, 3.7, F, 0.62, fill=p.SPICE[3], things=p.SPICE[0:1], count=7)
    goods.basket(i, 2.4, 2.9, F, 0.55, fill=p.SPICE[1])
    goods.sack(i, 2.5, 0.0, F, 0.6)
    goods.sack(i, 2.45, 0.75, F, 0.6)


def sugar(part, x, y, z, _):
    """A cake of brown sugar, round on its top."""
    part.lathe(x, y, z, [(0.12, 0), (0.115, 0.07), (0.05, 0.13)], p.SUGAR, sides=7)


def _site(m):
    room = Hut(W * 2, Y1 - Y0, H, 1.0, z=F, y=(Y0 + Y1) / 2, gaps=((-3.7, 0.75), (0.0, 0.85), (3.7, 0.75)))
    w, d = room.w / 2, room.d / 2
    lines = [(room, (-w, -d), (-4.4, -d)), (room, (-3.0, -d), (-0.8, -d)), (room, (0.8, -d), (3.0, -d)), (room, (4.4, -d), (w, -d)), (room, (w, -d), (w, d)), (room, (w, d), (-w, d)), (room, (-w, d), (-w, -d))]

    def porch(part, share):
        for x in (-W + 0.1, -3.4, -1.2, 1.2, 3.4, W - 0.1):
            part.box(x, PORCH, 0, 0.16, 0.16, 2.6, p.TIMBER, bevel=0.0)
        if share == 1:
            part.beam((-W - 0.2, PORCH, 2.66), (W + 0.2, PORCH, 2.66), 0.17, 0.16, p.TIMBER)
            # The posts of the high roof stand on the floor, between the brick walls.
            for s in (-1, 1):
                for k in range(5):
                    part.box(-w + 0.34 + (w * 2 - 0.68) * k / 4, NAVE.y + s * 1.55, F, 0.15, 0.15, TOP + 0.02, p.TIMBER, bevel=0.0)
                part.beam((-w, NAVE.y + s * 1.55, F + TOP), (w, NAVE.y + s * 1.55, F + TOP), 0.15, 0.14, p.TIMBER)
            with part.placed(0, NAVE.y, F + TOP):
                vault.ribs(part, NAVE.w, NAVE.d, NAVE.rise, step=1.6, **NAVE.style)

    site(m, [room], lines, base=(-W, PORCH, W, Y1), kind="brick", straw=None, extra=porch)
    clay_heap(m.stages[1], 3.0, -2.2)
