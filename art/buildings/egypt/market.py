"""The market at the river: sellers sit on their mats in the shade, around a palm and a large balance."""

import math

from shared import goods, ground, palette as e, plants, roofs


def build(m):
    b = m.body
    points = [(-4.8, -3.4), (0, -4.1), (4.8, -3.3), (5.2, 0.2), (4.7, 3.7), (0, 4.2), (-4.8, 3.6), (-5.2, 0)]
    ground.yard(b, points, 0.025)
    # (x, y, turn, width, colors of the cloth or None for palm leaves, goods). A stall looks to -y before its turn.
    stalls = [
        (-2.7, 2.3, 5, 2.9, None, _greens),
        (2.6, 2.4, -6, 2.9, [e.RED, e.LINEN[0]], _pots),
        (-3.6, -1.35, 80, 2.5, [e.BLUE, e.LINEN[0]], _cloth),
        (3.7, -1.2, -84, 2.5, None, _fish),
    ]
    for x, y, turn, width, cloth, sell in stalls:
        with b.placed(x, y, 0, turn=turn), m.roof.placed(x, y, 0, turn=turn), m.interior.placed(x, y, 0.025, turn=turn):
            _posts(b, width)
            _cover(m.roof, width, cloth)
            sell(b, m.interior, width)
    _middle(b)
    _site(m.stages, stalls)
    m.marker("Door", 0, -3.9, 0)
    seats = []
    for x, y, turn, *_ in stalls:
        # The seller stands between the goods and the back of the stall.
        a = math.radians(turn)
        seats.append((x - math.sin(a) * 0.42, y + math.cos(a) * 0.42, 0.025, turn))
    m.work(*seats)
    m.marker("Store", 0.2, 3.3, 0.025)


def _posts(b, w):
    for x in (-w / 2, w / 2):
        b.rod((x, -0.85, 0), (x, -0.85, 2.1), 0.05, e.PALM_WOOD, sides=6)
        b.rod((x, 1.0, 0), (x, 1.0, 2.55), 0.05, e.PALM_WOOD, sides=6)
        b.rod((x, -1.0, 2.07), (x, 1.12, 2.56), 0.042, e.PALM_WOOD, sides=5)
    b.rod((-w / 2 - 0.12, -0.85, 2.15), (w / 2 + 0.12, -0.85, 2.15), 0.042, e.PALM_WOOD, sides=5)
    b.rod((-w / 2 - 0.12, 1.0, 2.58), (w / 2 + 0.12, 1.0, 2.58), 0.042, e.PALM_WOOD, sides=5)


def _cover(r, w, cloth):
    x0, x1, y0, y1, z0, z1 = -w / 2 - 0.2, w / 2 + 0.2, -1.2, 1.2, 2.15, 2.68
    if cloth is None:
        roofs.mat(r, x0, y0, x1, y1, z0, z1)
        for k in range(5):
            with r.placed(x0 + (x1 - x0) * (k + 0.5) / 5, y1 + 0.12, z1 + 0.13, turn=180 + r.rng.uniform(-9, 9), tilt=-12.5):
                roofs.leaf(r, 2.6 + r.rng.uniform(-0.15, 0.1), 0.52, e.FROND if k % 2 else e.DRY_FROND)
        return
    count = 9
    grid = [[(x0 + (x1 - x0) * i / count, y0 + (y1 - y0) * t, z0 + (z1 - z0) * t - 0.11 * math.sin(math.pi * t)) for i in range(count + 1)] for t in (0, 0.33, 0.67, 1)]
    tones = [r.pick(cloth[i % 2], 0.02) for i in range(count)]
    with r.solid():
        r.sheet(grid, lambda _r, i: tones[i], thick=0.04)
    for i in range(count):
        a, b = grid[0][i], grid[0][i + 1]
        flap = [(a[0], y0 - 0.02, z0), (a[0], y0 - 0.02, z0 - 0.2), (b[0], y0 - 0.02, z0 - 0.2), (b[0], y0 - 0.02, z0)]
        r.face(flap, tones[i])
        r.face([(p[0], p[1] + 0.02, p[2]) for p in flap][::-1], tuple(v * 0.85 for v in tones[i]))


def _bench(b, w, h=0.4):
    """A low table of mud brick with a mat. The seller sits behind it."""
    b.box(0, -0.45, 0, w - 0.3, 0.85, h, e.MUD_PALE, bevel=0.05)
    goods.rug(b, 0, -0.45, h, w - 0.4, 0.75, border=e.MAT[1])
    return h + 0.026


def _greens(b, i, w):
    z = _bench(b, w)
    for k, fill in enumerate((e.DATES, [e.FROND[2], e.FROND[0]], [e.YELLOW], [e.RED, e.DATES[1]])):
        goods.basket(b, -0.95 + k * 0.63, -0.45, z, 0.56, fill=fill, count=7)
    for k in range(4):
        # Leeks and onions in bundles.
        i.rod((-w / 2 - 0.15 + k * 0.17, -1.35, 0.07), (-w / 2 - 0.1 + k * 0.17, -0.95, 0.07), 0.06, [e.LINEN[0], e.FROND[2]], sides=5, end_color=e.LINEN[2])
    goods.basket(i, w / 2 - 0.2, -1.35, 0, 0.55, fill=[e.FROND[1], e.FROND[2]])
    goods.stool(i, 0.95, 0.5, 0)


def _pots(b, i, w):
    z = _bench(b, w)
    for k, (x, y, size, painted) in enumerate(((-1.0, -0.4, 0.6, True), (-0.5, -0.6, 0.4, False), (-0.1, -0.35, 0.55, False), (0.4, -0.6, 0.42, True), (0.85, -0.4, 0.62, False))):
        goods.jar(b, x, y, z, size, color=[None, e.BLUE, None, None, e.CLAY[2]][k], painted=painted, sides=7)
    goods.jar(i, -w / 2 - 0.25, -1.1, 0, 0.95, painted=True)
    goods.jar(i, w / 2 + 0.25, -1.0, 0, 0.9)
    goods.seal(i, w / 2 + 0.05, -1.45, 0, 0.8)
    goods.stool(i, -0.95, 0.5, 0)


def _cloth(b, i, w):
    z = _bench(b, w)
    for k, colors in enumerate((e.LINEN, [e.BLUE, e.LINEN[0]], [e.LINEN[0], e.RED], [e.GREEN])):
        goods.cloth(b, -0.8 + k * 0.53, -0.45, z, 0.44, 0.5, layers=2 + (k * 2) % 3, colors=colors)
    # Long cloths hang from the back pole.
    for k, tone in enumerate((e.LINEN[0], e.RED, e.LINEN[2])):
        b.box((k - 1) * 0.72, 1.0, 1.15, 0.6, 0.1, 1.42, tone, bevel=0.0, bottom=True)
        b.box((k - 1) * 0.72, 1.0, 1.25, 0.61, 0.12, 0.08, e.BLUE, bevel=0.0, bottom=True)
    goods.basket(i, w / 2 + 0.1, -1.2, 0, 0.55, fill=e.LINEN)
    goods.stool(i, 0.85, 0.4, 0)


def _fish(b, i, w):
    z = _bench(b, w)
    for k in range(7):
        goods.fish(b, -0.9 + k * 0.3, -0.45 + (k % 2) * 0.06, z, 0.5, turn=8 + b.rng.uniform(-12, 12), color=(0.62, 0.70, 0.72) if k % 3 else (0.80, 0.64, 0.50))
    for k in range(4):
        # Split fish dry on a line under the roof.
        b.box(-0.75 + k * 0.5, 1.0, 1.75, 0.2, 0.1, 0.56, (0.84, 0.70, 0.56), bevel=0.0, bottom=True, taper=0.75)
    b.rod((-w / 2, 1.0, 2.28), (w / 2, 1.0, 2.28), 0.02, e.LINEN[1], sides=4)
    goods.basket(i, -w / 2 - 0.1, -1.25, 0, 0.6, fill=[(0.62, 0.70, 0.72)])
    goods.jar(i, w / 2 + 0.15, -1.15, 0, 0.8)


def _middle(b):
    """A palm in a ring of mud, where people sit, and the balance of the market."""
    b.lathe(-0.35, 0.35, 0, [(0.95, 0), (0.9, 0.36), (0.82, 0.42), (0.6, 0.42), (0.56, 0.3)], e.MUD_PALE, sides=12, smooth=False)
    plants.palm(b, -0.35, 0.35, 0.25, 4.6, (0.45, -0.35), leaves=10, seed=6)
    x, y = 1.1, -1.75
    b.lathe(x, y, 0.02, [(0.3, 0), (0.24, 0.12), (0.07, 0.16), (0.055, 1.75)], e.WOOD, sides=8, smooth=False)
    b.lathe(x, y, 1.76, [(0.05, 0), (0.1, 0.07), (0.02, 0.18)], e.GOLD, sides=7)
    b.beam((x - 0.75, y, 1.66), (x + 0.75, y, 1.72), 0.06, 0.07, e.RED)
    for side, z, fill in ((-1, 0.72, e.GOLD), (1, 0.8, e.GRAIN[1])):
        px, top = x + side * 0.72, 1.66 if side < 0 else 1.7
        for dx in (-0.2, 0.2):
            b.beam((px + dx, y, z + 0.08), (px, y, top), 0.02, 0.02, e.LINEN[1], ends=False)
        b.lathe(px, y, z, [(0.1, 0), (0.26, 0.08)], e.CLAY[2], sides=9, bottom=True, top=False)
        b.lathe(px, y, z + 0.06, [(0.22, 0), (0.06, 0.1)], fill, sides=8)


def _site(parts, stalls):
    one, two, three = parts
    ground.marked(one, -4.2, -2.8, 4.2, 3.2, bricks=False)
    ground.drying(one, 0.3, 0.2, 5, 4)
    for part in (two, three):
        ground.yard(part, [(-4.8, -3.4), (4.8, -3.4), (4.8, 3.6), (-4.8, 3.6)], 0.03)
    for x, y, turn, width, *_ in stalls:
        for k in range(3):
            with one.placed(x * 1.02, y * 0.95, 0.03, turn=turn + 70):
                one.rod((-1.0, k * 0.16, 0.05), (1.0, k * 0.17, 0.05), 0.05, e.PALM_WOOD, sides=5, end_color=e.REED[1])
        for part in (two, three):
            with part.placed(x, y, 0, turn=turn):
                if part is two:
                    for px in (-width / 2, width / 2):
                        for py, top in ((-0.85, 2.1), (1.0, 2.55)):
                            part.rod((px, py, 0), (px, py, top), 0.05, e.PALM_WOOD, sides=6)
                else:
                    _posts(part, width)
                    part.box(0, -0.45, 0, width - 0.3, 0.85, 0.4, e.BRICKS, bevel=0.0)
    ground.heaps(two, 0.0, 0.4)
    three.lathe(-0.35, 0.35, 0, [(0.95, 0), (0.9, 0.36), (0.82, 0.42), (0.6, 0.42), (0.56, 0.1)], e.BRICKS, sides=12, smooth=False)
