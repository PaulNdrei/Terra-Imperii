"""The market: three low platforms with light roofs around a white square. The goods lie on mats, and nobody has a table."""

import math

from shared import goods, ground, home, outline, palette as p, thatch

F = 0.26
# The stalls: x, y, turn, half of the width, half of the depth.
BACK, LEFT, RIGHT = (0.0, 2.1, 0, 2.2, 1.3), (-3.75, -0.75, 24, 1.55, 1.2), (3.75, -0.75, -24, 1.55, 1.2)
H = 2.15


def build(m):
    b, r, i = m.body, m.roof, m.interior
    _square(b)
    roofs = {}
    for stall in (BACK, LEFT, RIGHT):
        x, y, turn, hx, hy = stall
        with b.placed(x, y, 0, turn=turn):
            _platform(b, hx, hy)
            _posts(b, hx, hy)
        with r.placed(x, y, 0, turn=turn):
            if stall is BACK:
                roofs["back"] = thatch.Roof(hx - 0.1, hy - 0.1, 0.35, F + H + 0.1, pitch=0.95, eave=0.5, end=0.9, cell=0.55, bend=2)
                roofs["back"].straw(r, 4)
            else:
                _cloth(r, hx, hy, p.RED[0] if stall is LEFT else p.BLUE_GREEN)
    _food(i)
    _pottery(i)
    _treasure(i)
    goods.pack(b, -1.55, -2.35, 0.03, 0.6, fill=p.COTTON[1], turn=15)
    goods.pack(b, 1.5, -2.7, 0.03, 0.56, fill=p.CACAO[0], turn=-25)
    m.marker("Door", 0, -3.6, 0)
    places = [(0.0, 2.85, F, 0), _put(LEFT, 0.0, 0.8, 0), _put(RIGHT, -0.1, 0.45, 0), (0.75, 0.15, 0.03, 180), _put(LEFT, 0.2, -1.65, 180, 0.03), _put(RIGHT, -0.2, -1.65, 180, 0.03)]
    m.work(*places)
    m.marker("Store", -0.9, 0.1, 0.03)
    _site(m, roofs["back"])


def _put(stall, u, v, turn, z=F):
    """A place in the frame of a stall."""
    x, y, spin, _, _ = stall
    a = math.radians(spin)
    return (x + math.cos(a) * u - math.sin(a) * v, y + math.sin(a) * u + math.cos(a) * v, z, turn + spin)


def _square(b):
    points = [(-4.4, -3.2), (0, -3.9), (4.4, -3.2), (5.6, -0.6), (4.0, 2.2), (0, 3.8), (-4.0, 2.2), (-5.6, -0.6)]
    ground.yard(b, points, 0.028, color=p.FLOOR, soft=1)


def _platform(part, hx, hy, plaster=True):
    line = outline.rounded(hx, hy, 0.3, bend=2, step=2.4)
    if plaster:
        ground.platform(part, line, F, band=0.11, rings=2)
    else:
        ground.rubble(part, line, F)


def _posts(part, hx, hy, low=0.0):
    for sx in (-1, 1):
        for sy in (-1, 1):
            part.rod((sx * (hx - 0.18), sy * (hy - 0.18), F - low), (sx * (hx - 0.18), sy * (hy - 0.18), F + H), 0.06, p.WOOD, sides=6, end_color=p.CUT_WOOD)
        part.rod((sx * (hx - 0.18), -hy - 0.12, F + H + 0.04), (sx * (hx - 0.18), hy + 0.12, F + H + 0.04), 0.045, p.WOOD, sides=5, end_color=p.CUT_WOOD)
    for sy in (-1, 1):
        part.rod((-hx - 0.1, sy * (hy - 0.18), F + H + 0.11), (hx + 0.1, sy * (hy - 0.18), F + H + 0.11), 0.045, p.WOOD, sides=5, end_color=p.CUT_WOOD)


def _cloth(part, hx, hy, color):
    """A white cotton cloth with a woven border lies over the poles. It sinks a little in the middle, and its edges hang down."""
    stripes, rows, z = 8, 4, F + H + 0.185
    grid = []
    for j in range(rows + 1):
        v = -hy - 0.02 + (2 * hy + 0.04) * j / rows
        # Between the two poles the cloth hangs lower. On a pole it does not.
        sag = 0.1 * max(0.0, 1 - (v / (hy - 0.18)) ** 2)
        grid.append([(-hx - 0.12 + (2 * hx + 0.24) * k / stripes, v, z - sag) for k in range(stripes + 1)])
    tones = [part.pick(color if k in (0, stripes - 1) else p.CREAM, 0.02) for k in range(stripes)]
    part.sheet(grid, lambda _r, k: tones[k])
    border = [part.pick(color, 0.03) for _ in range(stripes)]
    for way, row in ((-1, grid[0]), (1, grid[-1])):
        for k, (a, c) in enumerate(zip(row, row[1:])):
            y = a[1] + way * 0.05
            tip = 0.26
            points = [(a[0], y, z - tip), (c[0], y, z - tip), (c[0], a[1], z), (a[0], a[1], z)]
            part.face(points[::-way], border[k])
            part.face([(q[0], q[1] - way * 0.016, q[2]) for q in points][::way], tuple(v * 0.85 for v in border[k]))


def _food(i):
    """The stall at the back: maize, beans, chili, squash, avocado and hot tamales."""
    x, y, *_ = BACK
    with i.placed(x, y, F):
        home.mat(i, -0.95, -0.55, 0, 2.0, 1.05)
        home.mat(i, 1.1, -0.55, 0, 1.75, 1.05, trim=p.BLUE_GREEN)
        for k, (u, v, fill) in enumerate(((-1.65, -0.78, p.MAIZE), (-1.1, -0.8, p.BEANS), (-0.55, -0.78, p.CHILI), (-1.4, -0.28, p.CACAO), (-0.82, -0.3, p.SQUASH), (0.55, -0.8, p.AVOCADO), (1.05, -0.78, p.MAIZE))):
            goods.basket(i, u, v, 0.02, 0.46, fill=fill, count=4 if fill is p.SQUASH else 6, small=0.42 if fill is p.SQUASH else 0.24)
        goods.tamales(i, 1.58, -0.72, 0.02, 0.46)
        for k in range(4):
            goods.squash(i, 0.55 + k * 0.36, -0.3, 0.02, 0.32, p.SQUASH[k % 3])
        goods.jar(i, 1.75, 0.55, 0, 0.62)
        for u in (-1.3, -0.95, 1.0):
            goods.braid(i, u, 1.12, H + 0.1, 0.7)


def _pottery(i):
    x, y, turn, _, _ = LEFT
    with i.placed(x, y, F, turn=turn):
        home.mat(i, 0, -0.42, 0, 2.5, 1.1, trim=p.BLUE_GREEN)
        for k in range(4):
            goods.bowl(i, -0.95 + k * 0.34, -0.78, 0.02, 0.27, color=p.ORANGE_CLAY if k % 2 else p.CLAY, fill=None)
        goods.vase(i, 0.52, -0.74, 0.02, 0.32)
        goods.vase(i, 0.92, -0.72, 0.02, 0.28, color=p.CLAY[2])
        goods.jar(i, -0.9, -0.26, 0.02, 0.5)
        goods.jar(i, -0.4, -0.24, 0.02, 0.44, band=p.RED[0])
        goods.pot(i, 0.1, -0.26, 0.02, 0.38)
        goods.pot(i, 0.58, -0.24, 0.02, 0.34, color=p.CHARCOAL[1])
        # Blades of black glass from the highlands, and blades of chert.
        for k in range(8):
            with i.placed(0.92 + (k % 4) * 0.075, -0.34 + (k // 4) * 0.2, 0.022, turn=-12 + k * 4):
                i.box(0, 0, 0, 0.035, 0.16, 0.022, p.OBSIDIAN if k < 5 else p.CHERT[0], bevel=0.0)


def _treasure(i):
    """Cloth, jade, feathers and the skin of a jaguar."""
    x, y, turn, hx, hy = RIGHT
    with i.placed(x, y, F, turn=turn):
        home.mat(i, 0, -0.42, 0, 2.5, 1.1)
        home.skin(i, -0.72, -0.44, 0.0135, 0.95, 0.8, turn=12)
        home.cloth(i, 0.05, -0.68, 0.02, 0.44, 0.34, 4)
        home.cloth(i, 0.05, -0.2, 0.02, 0.44, 0.34, 3, (p.BLUE_GREEN, p.COTTON[0], p.OCHRE))
        goods.bowl(i, 0.52, -0.74, 0.02, 0.27, color=p.CREAM, fill=p.JADE)
        goods.bowl(i, 0.9, -0.72, 0.02, 0.25, fill=p.CREAM)
        # Green feathers stand in a pot.
        goods.pot(i, 0.72, -0.2, 0.02, 0.3)
        for k in range(9):
            a = math.radians(-64 + k * 16)
            foot, tip = (0.72 + math.sin(a) * 0.05, -0.2, 0.2), (0.72 + math.sin(a) * 0.34, -0.2 + 0.03 * (k % 2), 0.24 + math.cos(a) * 0.62)
            i.beam(foot, tip, 0.075, 0.018, p.FEATHERS, up=(0, 1, 0))
        for k, (u, tone) in enumerate(((-0.75, p.RED[0]), (0.02, p.BLUE_GREEN), (0.78, p.RED[0]))):
            home.hanging(i, u, hy - 0.18, H + 0.17, 0.62, 1.25 - 0.12 * (k % 2), trim=tone)


def _site(m, roof):
    one, two, three = m.stages
    ground.yard(one, [(-5.4, -3.0), (0, -3.8), (5.4, -3.0), (5.6, 1.6), (0, 3.9), (-5.6, 1.6)], 0.03, soft=1, stones=True)
    for part in m.stages:
        for stall in (BACK, LEFT, RIGHT):
            x, y, turn, hx, hy = stall
            with part.placed(x, y, 0, turn=turn):
                if part is one:
                    ground.pegs(part, outline.rounded(hx, hy, 0))
                else:
                    _platform(part, hx, hy, part is three)
                    _posts(part, hx, hy, low=0.1 if part is two else 0.0)
                if part is three and stall is BACK:
                    roof.frame(part, every=2, battens=3, color=p.PALE_WOOD)
                    roof.straw(part, 4, upto=0.5)
    ground.stones(one, -0.4, 0.2)
    home.wood_pile(one, 1.6, -1.2, 0.03, length=2.0, across=5, rows=3, turn=70)
    ground.plaster_pit(two, 0.1, -1.6, 0.7)
