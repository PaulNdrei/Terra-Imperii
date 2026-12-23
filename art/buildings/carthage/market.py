"""The market at the harbor: goods from the whole sea under a porch with columns, and under two old sails."""

import math

from shared import goods, ground, palette as p, roofs, signs, walls
from shared.line import basin, fence, merlons

X, YB, YF = 4.9, 3.9, 1.35  # the porch: half its width, its back wall and its front
H = 2.5
STALLS = [(-3.15, -1.55, 74), (3.2, -1.5, -76)]


def build(m):
    b = m.body
    ground.yard(b, [(-4.9, -3.5), (0, -4.2), (4.9, -3.4), (5.3, 0.5), (5.0, 4.1), (-5.0, 4.1), (-5.3, 0.4)], 0.025, soft=1)
    _porch(b)
    _porch_roof(m.roof)
    _counters(b, m.interior)
    for n, (x, y, turn) in enumerate(STALLS):
        with b.placed(x, y, 0.025, turn=turn), m.roof.placed(x, y, 0.025, turn=turn), m.interior.placed(x, y, 0.025, turn=turn):
            _stall(b, m.roof, p.PURPLE if n else p.BLUE)
            (_fish if n else _cloth)(b, m.interior)
    _middle(b)
    m.marker("Door", 0, -3.9, 0)
    seats = [(-2.75, 2.85, 0.1, 0), (0.0, 3.05, 0.1, 0)]
    for x, y, turn in STALLS:
        a = math.radians(turn)
        seats.append((x - math.sin(a) * 0.45, y + math.cos(a) * 0.45, 0.025, turn))
    m.work(*seats)
    m.marker("Store", 3.1, 3.05, 0.1)
    _site(m.stages)


def _porch(b):
    b.box(0, (YB + YF) / 2 - 0.1, 0, 2 * X + 0.2, YB - YF + 0.5, 0.1, p.RED_FLOOR, bevel=0.0)
    fence(b, [(-X + 0.15, YF + 0.5), (-X + 0.15, YB - 0.15), (X - 0.15, YB - 0.15), (X - 0.15, YF + 0.5)], H - 0.02, 0.3, step=2.6)
    for x in (-4.6, -1.55, 1.55, 4.6):
        signs.column(b, x, YF, 0.1, H - 0.1, 0.17, sides=7)
    # Cloths and the sign of the city hang on the back wall.
    for x, tone in ((-1.9, p.PURPLE), (-0.75, p.BLUE), (2.0, p.PURPLES[1])):
        roofs.curtain(b, x - 0.4, x + 0.4, YB - 0.42, 2.25, 1.55, tone, folds=3, deep=0.05)
    b.rod((-X + 0.3, YB - 0.4, 2.27), (X - 0.3, YB - 0.4, 2.27), 0.03, p.PALE_WOOD, sides=4)
    signs.tanit(b, 3.9, YB - 0.3, 1.2, 0.6)
    for u in (1.7, 4.9, 8.1):
        walls.post(b, (X, YB), (-X, YB), u, H - 0.4)


def _porch_roof(r):
    corners = [(-X - 0.12, YF - 0.34), (X + 0.12, YF - 0.34), (X + 0.12, YB + 0.1), (-X - 0.12, YB + 0.1)]
    roofs.terrace(r, corners, H, 0.22, size=2.6)
    merlons(r, corners, H + roofs.UP + 0.22, step=1.65, size=0.5, thick=0.22, sides=(0,))
    for x in (-3.07, 0, 3.07):
        signs.disc(r, x, YF - 0.37, H + 0.23, 0.13, p.PURPLE if x else p.GOLD, 0.03, sides=8)
    goods.rack(r, -3.1, 3.0, H + roofs.UP, count=4, size=0.8)
    goods.rolls(r, 1.0, 2.9, H + roofs.UP, [p.PURPLE, p.LINEN[0], p.PURPLES[1]], length=1.2, r=0.12)
    goods.basket(r, 3.2, 2.9, H + roofs.UP, 0.55, fill=[p.GRAIN], count=3)


def _counters(b, i):
    """Three bays: jars of wine and oil, then ivory and glass, then metal and cedar from far away."""
    for x in (-3.4, -0.33, 2.74):
        b.box(x, YF + 0.55, 0.1, 1.75, 0.6, 0.62, p.LIME, bevel=0.03)
        b.box(x, YF + 0.55, 0.72, 1.85, 0.7, 0.06, p.SANDSTONE, bevel=0.0, bottom=True)
    y, z = YF + 0.55, 0.78
    for k in range(4):
        goods.pot(i, -4.0 + k * 0.4, y, z, 0.33 if k % 2 else 0.4, color=[None, p.CLAY[1]][k % 2])
    goods.rack(i, -3.95, 3.35, 0.1, count=3, size=0.95)
    for k in range(3):
        goods.egg(i, -1.05 + k * 0.3, y - 0.08, z, 0.25, [p.RED, p.PURPLE, p.YELLOW][k])
    goods.tusk(i, 0.12, y - 0.12, z, 0.75, turn=5)
    for k in range(4):
        goods.pot(i, -0.25 + k * 0.2, y + 0.2, z, 0.2, color=p.GLASS[k], sides=6)
    goods.shelf(i, 0.75, 3.55, 0.1, w=1.2, h=1.5, rows=3, goods=lambda q, a, c, d, n: goods.pot(q, a, c, d, 0.25, color=p.GLASS[n % 4], sides=5))
    goods.ingots(i, 2.15, y, z, rows=2)
    goods.ingots(i, 2.75, y, z, rows=1, color=p.BRONZE)
    i.lathe(3.3, y, z, [(0.1, 0), (0.24, 0.12), (0.25, 0.16)], p.BRONZE, sides=8, top=False, bottom=True)
    i.lathe(3.3, y, z + 0.1, [(0.2, 0), (0.06, 0.08)], p.SILVER, sides=8)
    for k in range(4):
        i.box(3.4 + (k % 2) * 0.3, 3.45, 0.1 + (k // 2) * 0.2, 0.28, 0.5, 0.19, p.CEDAR, bevel=0.0)


def _stall(b, r, trim):
    """Two oars and two poles hold a sail over a low table."""
    w = 1.35
    for x in (-w, w):
        roofs.pole(b, x, -1.0, 0, 2.05, 0.05, p.PALE_WOOD)
        roofs.pole(b, x, 1.0, 0, 2.45, 0.05, p.PALE_WOOD)
    roofs.sail(r, [(-w - 0.15, -1.15, 2.05), (w + 0.15, -1.15, 2.05), (w + 0.15, 1.1, 2.45), (-w - 0.15, 1.1, 2.45)], trim=trim, sag=0.18)
    b.box(0, -0.45, 0, 2.3, 0.8, 0.5, p.PALE_WOOD, bevel=0.0)
    b.box(0, -0.45, 0.5, 2.42, 0.9, 0.06, p.CEDAR, bevel=0.0, bottom=True)


def _cloth(b, i):
    z = 0.56
    goods.rolls(i, -0.45, -0.45, z, p.PURPLES, length=0.62)
    goods.rolls(i, -0.45, -0.45, z + 0.17, p.PURPLES[:3], length=0.6)
    goods.cloth(i, 0.45, -0.45, z, 0.42, 0.5, 3)
    goods.cloth(i, 0.92, -0.45, z, 0.4, 0.5, 2, [p.LINEN[0], p.BLUE])
    b.rod((-1.35, 1.0, 2.3), (1.35, 1.0, 2.3), 0.03, p.PALE_WOOD, sides=4)
    for k, tone in enumerate((p.PURPLES[0], p.PURPLES[3])):
        roofs.curtain(b, -1.15 + k * 1.25, -0.1 + k * 1.25, 1.0, 2.3, 1.5, tone, folds=2)


def _fish(_b, i):
    z = 0.56
    for k in range(7):
        goods.fish(i, -0.9 + k * 0.29, -0.45 + (k % 2) * 0.05, z, 0.5, turn=8 + i.rng.uniform(-10, 10))
    goods.basket(i, -1.0, -1.25, 0, 0.55, fill=p.SHELL)
    goods.basket(i, -0.3, -1.3, 0, 0.5, fill=p.FISH)
    goods.jar(i, 1.0, -1.1, 0, 0.9, tilt=-6)
    goods.stool(i, 1.0, 0.45, 0, turn=10)


def _middle(b):
    """A cistern head, and a column with the moon and the sun that travellers see from their ship."""
    basin(b, 0.75, -0.9, 0.02, 1.3, 0.75, 0.55, level=0.16)
    signs.column(b, -0.65, -0.9, 0.02, 3.4, 0.2, sides=8)
    signs.crescent(b, -0.65, -0.88, 3.72, 0.3, thick=0.05)
    b.box(-0.65, -0.85, 3.4, 0.06, 0.07, 0.58, p.BRONZE, bevel=0.0)


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, -3.0, X, YB)
    for part, tall in ((two, 1.1), (three, H - 0.02)):
        ground.yard(part, [(-4.9, -3.4), (4.9, -3.4), (5.0, 4.1), (-5.0, 4.1)], 0.03)
        part.box(0, (YB + YF) / 2 - 0.1, 0, 2 * X + 0.2, YB - YF + 0.5, 0.1, p.SANDSTONE, bevel=0.0)
        fence(part, [(-X + 0.15, YF + 0.5), (-X + 0.15, YB - 0.15), (X - 0.15, YB - 0.15), (X - 0.15, YF + 0.5)], tall, 0.3, color=p.RUBBLE[0])
        for x in (-4.6, -1.55, 1.55, 4.6):
            part.lathe(x, YF, 0.1, [(0.24, 0), (0.24, 0.14), (0.17, 0.18), (0.14, tall - 0.12)], p.LIME, sides=8)
        for x, y, turn in STALLS if part is three else ():
            with part.placed(x, y, 0.025, turn=turn):
                for a in (-1.35, 1.35):
                    roofs.pole(part, a, -1.0, 0, 2.05, 0.05, p.PALE_WOOD)
                    roofs.pole(part, a, 1.0, 0, 2.45, 0.05, p.PALE_WOOD)
    ground.heaps(two, 0.0, -1.4)
    ground.beams(three, -X, YF - 0.2, X, YB, H, planks=0.4)
