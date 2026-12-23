"""The stores of grain: huts on posts, where no mouse and no water comes in, and pits with a lid of clay.

The small hut has the form of the finds: four posts and four square metres. The large one is our choice: a town needs a
store that a player sees from far."""

import math

from kit import furniture

from shared import goods, ground, palette as p, thatch, walls

F = 1.05  # the raised floor
X0, X1, Y0, Y1 = -3.9, 0.3, -1.7, 3.1
CX = (X0 + X1) / 2
WALL = 2.15
CORNERS = walls.rectangle(X0, Y0, X1, Y1)
SMALL = (3.35, 1.7, 1.12)  # x, y and half of the width of the small hut
UP = 1.5


def build(m):
    b = m.body
    ground.yard(b, [(-4.6, -4.6), (0, -5.0), (4.8, -4.4), (5.3, 0), (4.9, 3.6), (0, 3.9), (-4.6, 3.6), (-4.9, 0)], 0.02)
    _legs(b, [(x, y) for x in (X0 + 0.25, CX, X1 - 0.25) for y in (Y0 + 0.25, (Y0 + Y1) / 2, Y1 - 0.25)], F, 0.17)
    _deck(b, X0, Y0, X1, Y1, F)
    door = walls.door(2.1, 1.15, 1.92, 0.0, color=p.YELLOW, trim=p.OAK, step=False, open=86)
    slits = [walls.gap(u, 0.5, 0.22, 1.6) for u in (1.2, 3.6)]
    with b.placed(0, 0, F):
        walls.daub(b, CORNERS, WALL, [[door], slits, [], slits], [(9, p.PALE_OAK[1])], [(9, p.PALE_OAK[0])], thick=0.16, posts=False)
        _planks(b, CORNERS, WALL, door)
        with b.indoors():
            furniture.boards(b, X0 + 0.12, Y0 + 0.12, X1 - 0.12, Y1 - 0.12, 0.012, 0.34, p.PALE_OAK)
    _stair(b)
    roof = _main()
    with m.roof.placed(CX, 0, 0, turn=90):
        roof.straw(m.roof, 0.6)
        roof.cap(m.roof, 0.55)
        roof.rafters(m.roof, step=1.2)
        for x, way in ((Y0, -1), (Y1, 1)):
            roof.gable(m.roof, x, way, p.PALE_OAK[1], thick=0.14, planks=True, hole=way < 0)
        roof.boards(m.roof, p.OAK, cross=0.05, wide=0.18)
    _hut(b, m.roof, m.interior)
    _pits(b)
    _grain(m.interior)
    m.marker("Door", CX, Y0 - 2.6, 0)
    m.work((CX, 0.35, F + 0.012, 180), (1.3, -3.75, 0.02, 90))
    m.marker("Store", CX, 1.9, F + 0.012)
    _site(m.stages)


def _main():
    return thatch.Roof(Y0, X0 - CX, Y1, X1 - CX, F + WALL, pitch=1.2, eave=0.6, side=0.55)


def _legs(b, places, high, r):
    """Oak posts with a flat stone on each one: a mouse cannot climb around it."""
    for x, y in places:
        b.rod((x, y, 0), (x, y, high - 0.32), r, p.OAK, sides=7)
        b.lathe(x, y, high - 0.32, [(r * 1.1, 0), (r * 2.1, 0.03), (r * 2.0, 0.1), (r * 1.0, 0.13)], p.GRANITE[1], sides=9, smooth=False, bottom=True)


def _deck(b, x0, y0, x1, y1, z):
    for y in (y0 + 0.25, (y0 + y1) / 2, y1 - 0.25):
        b.beam((x0 - 0.15, y, z - 0.12), (x1 + 0.15, y, z - 0.12), 0.18, 0.14, p.OAK)
    b.box((x0 + x1) / 2, (y0 + y1) / 2, z - 0.055, x1 - x0 + 0.1, y1 - y0 + 0.1, 0.05, p.OAK, bevel=0.0, bottom=True)


def _planks(b, corners, height, door=None):
    """Dark joints between the boards, and posts on the corners."""
    for n, (a, c) in enumerate(zip(corners, corners[1:] + corners[:1])):
        length = math.dist(a, c)
        with b.along(a, c):
            count = round(length / 0.42)
            for i in range(1, count):
                u = length * i / count
                if door and n == 0 and door.low - 0.2 < u < door.high + 0.2:
                    continue
                b.box(u, -0.01, 0.02, 0.05, 0.05, height - 0.04, p.OAK, bevel=0.0)
            b.box(0, 0, 0, 0.22, 0.22, height + 0.02, p.OAK, bevel=0.0)
            if n:
                b.beam((0, -0.03, 1.12), (length, -0.03, 1.12), 0.08, 0.14, p.OAK)


def _stair(b):
    count, run = 5, 0.36
    rise = F / count
    # A small landing before the door, then steps of split trunks between two beams.
    b.box(CX, Y0 - 0.42, F - 0.1, 1.7, 0.74, 0.1, p.PALE_OAK, bevel=0.025, bottom=True)
    for x in (CX - 0.75, CX + 0.75):
        b.rod((x, Y0 - 0.68, 0), (x, Y0 - 0.68, F - 0.1), 0.08, p.OAK, sides=6)
        b.beam((x, Y0 - 0.75, F - 0.2), (x, Y0 - 0.8 - run * count, 0.02), 0.09, 0.18, p.OAK)
    for i in range(1, count):
        b.box(CX, Y0 - 0.8 - run * (i - 0.5), F - rise * i - 0.08, 1.4, run + 0.03, 0.08, p.PALE_OAK, bevel=0.0, bottom=True)


def _hut(b, r, i):
    """The small store of a family: four posts and four square metres."""
    x, y, w = SMALL
    _legs(b, [(x + sx * (w - 0.15), y + sy * (w - 0.15)) for sx in (-1, 1) for sy in (-1, 1)], UP, 0.13)
    _deck(b, x - w, y - w, x + w, y + w, UP)
    corners = walls.rectangle(x - w, y - w, x + w, y + w)
    with b.placed(0, 0, UP):
        walls.daub(b, corners, 1.3, [[walls.gap(w, 0.75, 0.95, 0.2)]], [(9, p.DAUB)], [(9, p.DAUB)], thick=0.14, every=2.3)
        b.box(x, y - w - 0.02, 0.12, 1.0, 0.12, 0.09, p.OAK, bevel=0.0, bottom=True)
    furniture.ladder(b, (x, y - w - 0.95, 0), (x, y - w + 0.1, UP + 0.55), steps=6)
    roof = thatch.Roof(x - w, y - w, x + w, y + w, UP + 1.3, pitch=1.35, eave=0.5, side=0.5, form="hip", thick=0.26)
    roof.straw(r, 0.55)
    r.lathe(x, y, roof.top - 0.64, [(0.46, 0), (0.36, 0.3), (0.13, 0.7), (0.17, 0.86), (0.03, 1.06)], p.STRAW[0], sides=9)
    i.lump(x, y + 0.1, UP + 0.01, (1.75, 1.6, 0.42), p.GRAIN[0], sides=12, rough=0.02, smooth=True, small=True)


def _pits(b):
    """The mouths of the pits in the ground. One is open, and its grain shows."""
    for n, (x, y) in enumerate(((2.35, -3.75), (3.95, -2.6), (4.2, -0.95))):
        b.lathe(x, y, 0.0, [(0.72, 0), (0.66, 0.2), (0.5, 0.24), (0.44, 0.1)], p.CLAY[n], sides=12, smooth=False, top=False, wobble=0.02)
        if n == 0:
            b.lathe(x, y, 0.06, [(0.46, 0), (0.12, 0.1)], p.GRAIN, sides=12)
            continue
        b.lathe(x, y, 0.2, [(0.56, 0), (0.54, 0.09), (0.12, 0.15), (0.1, 0.27), (0.16, 0.31)], p.DAUB, sides=12, smooth=False)
    b.lathe(3.75, -4.1, 0.0, [(0.55, 0.02), (0.53, 0.1), (0.12, 0.16), (0.1, 0.27), (0.16, 0.31)], p.DAUB, sides=12, smooth=False)
    goods.basket(b, 1.2, -4.35, 0.02, 0.55)
    goods.sack(b, 0.75, -2.3, 0.02, 0.7, open_top=p.GRAIN[0])
    goods.sack(b, 1.25, -2.05, 0.02, 0.72)
    goods.sack(b, 0.85, -1.75, 0.02, 0.68)
    goods.tool(b, -4.25, -1.2, 0.0, "rake", turn=-90, tilt=12, length=1.4)
    walls.fence(b, [(5.15, 2.9), (5.35, 0.2), (5.0, -2.3)], 0.85, bay=0.9, row=0.21)
    for k, y in enumerate((0.2, 0.75, 1.35, 1.9, 2.5)):
        goods.sheaf(b, -4.65 + 0.12 * (k % 2), y, 0.0, 1.0, turn=k * 70)


def _grain(i):
    """Boxes of boards along both walls, full of grain, and baskets for the seed."""
    z = F + 0.012
    for side in (-1, 1):
        x = CX + side * 1.42
        i.box(CX + side * 0.86, 0.55, z, 0.08, 3.6, 0.62, p.OAK, bevel=0.0)
        for y in (-1.2, 0.55, 2.3):
            i.box(x, y, z, 1.1, 0.07, 0.66, p.OAK, bevel=0.0)
        for y, tone in ((-0.32, p.GRAIN[0]), (1.42, p.GRAIN[2] if side < 0 else p.STRAW[1])):
            i.lump(x, y, z + 0.02, (1.1, 1.64, 0.56), tone, sides=12, rough=0.02, smooth=True, small=True)
    goods.basket(i, CX - 0.55, 2.62, z, 0.5)
    goods.basket(i, CX + 0.6, 2.65, z, 0.5, fill=p.LEAF)
    goods.pot(i, X0 + 0.55, 2.7, z, 0.55, fill=p.GRAIN[1])
    goods.pot(i, X1 - 0.5, 2.7, z, 0.6, band=p.CREAM)


def _site(parts):
    one, two, three = parts
    x, y, w = SMALL
    places = [(a, c) for a in (X0 + 0.25, CX, X1 - 0.25) for c in (Y0 + 0.25, (Y0 + Y1) / 2, Y1 - 0.25)]
    small = [(x + sx * (w - 0.15), y + sy * (w - 0.15)) for sx in (-1, 1) for sy in (-1, 1)]
    ground.marked(one, X0, Y0, x + w, Y1, places + small)
    ground.timber(one, 1.35, 0.2, 3.0, 5, 85)
    for part in (two, three):
        ground.yard(part, [(X0 - 0.6, Y0 - 0.8), (x + w + 0.6, Y0 - 0.8), (x + w + 0.6, Y1 + 0.6), (X0 - 0.6, Y1 + 0.6)], 0.03)
        _legs(part, places, F, 0.17)
        _legs(part, small, UP, 0.13)
    # Half of the boards of the floor lie on their beams.
    for y in (Y0 + 0.25, (Y0 + Y1) / 2, Y1 - 0.25):
        two.beam((X0 - 0.15, y, F - 0.12), (X1 + 0.15, y, F - 0.12), 0.18, 0.14, p.OAK)
    for k in range(6):
        two.box(X0 + 0.2 + k * 0.42, (Y0 + Y1) / 2, F - 0.05, 0.4, Y1 - Y0 + (0.1 if k % 2 else -0.1), 0.05, p.PALE_OAK, bevel=0.0, bottom=True)
    _deck(three, X0, Y0, X1, Y1, F)
    ground.clay_pit(two, 2.2, -1.2, 0.55)
    ground.timber(two, 1.25, 1.2, 1.4, 3, 88)
    _deck(three, x - w, y - w, x + w, y + w, UP)
    with three.placed(0, 0, F):
        for n, (a, c) in enumerate(zip(CORNERS, CORNERS[1:] + CORNERS[:1])):
            length = math.dist(a, c)
            with three.along(a, c):
                three.box(0, 0, 0, 0.22, 0.22, WALL, p.OAK, bevel=0.0)
                three.beam((0, 0, WALL - 0.05), (length, 0, WALL - 0.05), 0.16, 0.16, p.PALE_OAK)
                for k in range(round(length / 0.42)):
                    u = 0.21 + k * 0.42
                    if u < length and not (n == 0 and 1.4 < u < 2.8):
                        three.box(u, 0.03, 0, 0.38, 0.07, WALL * (1 if k % 3 else 0.72), p.PALE_OAK, bevel=0.0)
    roof = _main()
    with three.placed(CX, 0, 0, turn=90):
        roof.rafters(three, step=1.1, color=p.PALE_OAK, battens=4)
        roof.straw(three, 0.9, upto=0.35)
