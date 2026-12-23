"""The works of salt: brine rests in a long tank of planks, boils over a kiln in clay molds, and dries as white loaves."""

import math

from kit import furniture

from shared import goods, ground, palette as p, thatch, walls

X0, X1, Y0, Y1, H = -5.3, 1.9, -1.7, 3.0, 2.6
F = 0.03
TANK = 4.7  # x of the tank. It is 9 m long and 0.9 m wide, as in the source.
POSTS = [(x, y) for x in (X0, X0 + 2.4, X1 - 2.4, X1) for y in (Y0, Y1)]
KILN = (-1.9, 0.75)


def build(m):
    b = m.body
    ground.yard(b, [(-5.9, -4.6), (0, -5.2), (5.4, -5.1), (6.0, 0), (5.6, 4.6), (0, 4.2), (-5.9, 3.9), (-6.3, 0)], 0.02, soft=1)
    _shed(b)
    _tank(b)
    _outside(b)
    roof = _main()
    r = m.roof
    roof.straw(r, 0.72)
    roof.cap(r, 0.5)
    roof.rafters(r, step=1.2)
    with b.indoors():
        _kiln(b)
    _pans(m.interior)
    _loaves(m.interior)
    m.marker("Door", -1.8, Y0 - 1.6, 0)
    m.work((KILN[0] - 0.4, KILN[1] - 1.15, F, 180), (3.35, -1.9, 0.02, 90), (0.45, 1.6, F, 90), (KILN[0] + 2.6, KILN[1] - 0.1, F, -90))
    m.marker("Store", 0.7, 2.35, F)
    _site(m.stages, roof)


def _main():
    return thatch.Roof(X0, Y0, X1, Y1, H, pitch=1.05, eave=0.6, side=0.75, form="gablet", share=0.68)


def _shed(b):
    for x, y in POSTS:
        b.rod((x, y, 0), (x, y, H), 0.13, p.OAK, sides=7, end_color=p.PALE_OAK[0])
    for y in (Y0, Y1):
        b.beam((X0 - 0.2, y, H + 0.03), (X1 + 0.2, y, H + 0.03), 0.18, 0.18, p.OAK)
        for x in (X0, X0 + 2.4, X1 - 2.4, X1):
            for k in (-1, 1):
                if X0 <= x + k * 0.5 <= X1:
                    b.beam((x, y, H - 0.55), (x + k * 0.5, y, H - 0.03), 0.09, 0.1, p.OAK)
    for x in (X0, X1):
        b.beam((x, Y0 - 0.15, H + 0.1), (x, Y1 + 0.15, H + 0.1), 0.17, 0.17, p.OAK)
    # Woven screens at the back and at the left keep the wind from the fire.
    walls.woven(b, (X1, Y1), (X0, Y1), 1.45, bay=0.8, row=0.2)
    walls.woven(b, (X0, Y1), (X0, 0.6), 1.45, bay=0.78, row=0.2)


def _kiln(b):
    """A long trench of clay with a fire at each end. Bars of clay lie across it."""
    x, y = KILN
    for side in (-1, 1):
        b.box(x, y + side * 0.55, 0, 3.4, 0.28, 0.72, p.CLAY, bevel=0.05, jitter=0.015)
    for end in (-1, 1):
        for side in (-1, 1):
            b.box(x + end * 1.62, y + side * 0.37, 0, 0.3, 0.24, 0.72, p.CLAY, bevel=0.03)
        b.box(x + end * 1.62, y, 0.5, 0.29, 0.6, 0.21, p.CLAY, bevel=0.0, bottom=True)
        b.lathe(x + end * 1.75, y, 0.0, [(0.36, 0.02), (0.1, 0.09)], p.CHARCOAL, sides=8)
        goods.flames(b, x + end * 1.52, y, 0.06, 0.4)
    b.box(x, y, 0.0, 2.9, 0.85, 0.3, p.EMBER, bevel=0.0)
    for k in range(7):
        b.beam((x - 1.44 + k * 0.48, y - 0.5, 0.75), (x - 1.44 + k * 0.48, y + 0.5, 0.75), 0.09, 0.07, p.CLAY[1])


def _pans(i):
    """Small pots stand close together over the fire. Salt grows on their edges."""
    x, y = KILN
    for a in range(7):
        for c in range(3):
            px, py = x - 1.44 + a * 0.48, y - 0.4 + c * 0.4
            i.lathe(px, py, 0.79, [(0.1, 0), (0.19, 0.24)], p.CLAY[(a + c) % 3], sides=7, smooth=False, top=False)
            i.lathe(px, py, 0.99, [(0.168, 0), (0.05, 0.02 + 0.07 * ((a * 2 + c) % 3 == 0))], p.SALT[0] if (a * 2 + c) % 3 == 0 else p.BRINE, sides=7)


def _loaves(i):
    # The rack at the right: white cones that come out of their molds.
    x = 1.4
    for y in (-1.15, 0.35, 1.85):
        for dx in (-0.24, 0.24):
            i.box(x + dx, y, F, 0.08, 0.08, 1.36, p.OAK, bevel=0.0)
    for level in (0.35, 0.85, 1.35):
        i.box(x, 0.35, F + level, 0.6, 3.15, 0.05, p.PALE_OAK, bevel=0.0, bottom=True)
        for k in range(7):
            y = -1.05 + k * 0.46
            if (k + round(level * 2)) % 4 == 3:
                i.lathe(x, y, F + level + 0.05, [(0.09, 0), (0.17, 0.32)], p.CLAY[k % 3], sides=7, smooth=False)
            else:
                _loaf(i, x + i.rng.uniform(-0.04, 0.04), y, F + level + 0.05, 0.36)
    # Broken molds in a heap: each one serves only once.
    for k in range(9):
        a = k * 2.4
        d = 0.14 * math.sqrt(k)
        i.lump(-4.6 + math.cos(a) * d, 2.35 + math.sin(a) * d, F + 0.02 + 0.09 * (k % 2), (0.32, 0.24, 0.16), p.CLAY, sides=5, small=True)
    goods.wood_pile(i, -4.75, 0.55, F, 0.75, across=4, rows=4)
    goods.basket(i, -3.35, 2.45, F, 0.6, fill=p.SALT)
    goods.barrel(i, -0.55, 2.5, F, 0.95)
    furniture.stool(i, 0.5, -0.75, F)


def _loaf(part, x, y, z, size=0.4):
    part.lathe(x, y, z, [(size * 0.43, 0), (size * 0.24, size * 0.9), (size * 0.18, size)], part.pick(p.SALT, 0.02), sides=7)


def _tank(b, ready=True):
    """Oak planks between short posts. It has no roof, so the brine shows. On the site it is still empty."""
    long, wide, deep = 9.0, 0.9, 0.62
    y0 = -4.4
    for k in (-1, 1):
        for row in range(2):
            b.box(TANK + k * (wide / 2 + 0.04), y0 + long / 2, row * 0.32, 0.09, long, 0.31, p.PALE_OAK, bevel=0.0)
        for n in range(6):
            b.box(TANK + k * (wide / 2 + 0.14), y0 + 0.25 + n * 1.7, 0, 0.12, 0.13, deep + 0.16, p.OAK, bevel=0.0)
    for y in (y0 + 0.03, y0 + long / 3, y0 + long * 2 / 3, y0 + long - 0.03):
        b.box(TANK, y, 0, wide, 0.09, deep + 0.02, p.OAK, bevel=0.0)
    for n in range(9 if ready else 0):
        b.face([(TANK - wide / 2, y0 + n, 0.48), (TANK + wide / 2, y0 + n, 0.48), (TANK + wide / 2, y0 + n + 1, 0.48), (TANK - wide / 2, y0 + n + 1, 0.48)], b.pick(p.BRINE, 0.03))
    for n in range(4):
        y = y0 + 1.1 + n * 2.2
        b.beam((TANK - 0.62, y, deep + 0.05), (TANK + 0.62, y, deep + 0.05), 0.1, 0.08, p.OAK)
    # A crust of salt on the edge.
    for n in range(9 if ready else 0):
        b.lump(TANK + (0.49 if n % 2 else -0.49), y0 + 0.6 + n * 0.95, deep, (0.2, 0.5, 0.06), p.SALT, sides=6, small=True)


def _outside(b):
    goods.bucket(b, 3.7, -2.7, 0.02, 0.42, fill=p.BRINE)
    goods.bucket(b, 3.75, -1.15, 0.02, 0.42, fill=p.BRINE)
    # Loaves on a sledge wait for the traders, on straw.
    with b.placed(1.6, -3.3, 0.02, turn=-8):
        for y in (-0.42, 0.42):
            b.box(0, y, 0, 2.1, 0.1, 0.14, p.OAK, bevel=0.0)
        b.box(0, 0, 0.14, 1.9, 1.1, 0.07, p.PALE_OAK, bevel=0.0, bottom=True)
        b.lump(0, 0, 0.2, (1.8, 1.05, 0.1), p.STRAW, sides=9, small=True)
        for k in range(8):
            _loaf(b, -0.66 + (k % 4) * 0.44, -0.24 + (k // 4) * 0.48, 0.25, 0.5)
    goods.wood_pile(b, -5.0, -3.0, 0, 1.4, across=6, rows=4, turn=8)
    goods.wood_pile(b, -5.95, 2.0, 0, 0.7, across=8, rows=3, turn=90)
    b.rod((-3.65, -2.75, 0), (-3.65, -2.75, 0.42), 0.26, p.BARK, sides=8, end_color=p.PALE_OAK[0])
    goods.stuck_axe(b, -3.65, -2.75, 0.36)


def _site(parts, roof):
    one, two, three = parts
    x, y = KILN
    ground.marked(one, X0, -4.4, TANK + 0.5, Y1 + 0.6, POSTS)
    ground.timber(one, 1.2, 0.8, 3.0, 5, 80)
    one.lathe(x, y, 0.0, [(1.2, 0.02), (1.1, 0.14), (0.95, 0.14), (0.85, 0.04)], p.DARK_EARTH, sides=12, smooth=False, wobble=0.04)
    for part in (two, three):
        ground.yard(part, [(X0 - 0.5, -4.6), (TANK + 0.8, -4.6), (TANK + 0.8, Y1 + 0.8), (X0 - 0.5, Y1 + 0.8)], 0.03)
        for a, c in POSTS:
            part.rod((a, c, 0), (a, c, H), 0.13, p.OAK, sides=6, end_color=p.PALE_OAK[0])
        for side in (-1, 1):
            part.box(x, y + side * 0.55, 0, 3.4, 0.28, 0.72 if part is three else 0.36, p.CLAY, bevel=0.0)
        for n in range(6):
            for k in (-1, 1):
                part.box(TANK + k * 0.59, -4.15 + n * 1.7, 0, 0.12, 0.13, 0.78, p.OAK, bevel=0.0)
    walls.woven(two, (X1, Y1), (X0, Y1), 0.7, bay=0.8, row=0.2)
    ground.clay_pit(two, 0.6, -0.4, 0.7)
    _tank(three, ready=False)
    walls.woven(three, (X1, Y1), (X0, Y1), 1.45, bay=0.8, row=0.24)
    for c in (Y0, Y1):
        three.beam((X0 - 0.2, c, H + 0.03), (X1 + 0.2, c, H + 0.03), 0.18, 0.18, p.PALE_OAK)
    roof.rafters(three, step=1.3, color=p.PALE_OAK, battens=4)
    roof.straw(three, 1.1, upto=0.35)
