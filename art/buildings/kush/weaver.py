"""The weavers: a white workshop with standing looms, a yard with jars of blue dye, and cotton that dries in the wind.

No dig found a building only for weaving. The looms and their weights are real, and the workshop around them is our choice.
"""

from shared import goods, ground, paint, palette as e, plants, roofs, straw, walls, weaving
from shared.outline import rim, surface

X0, X1, Y0, Y1, H, F = -5.6, 1.0, -0.6, 4.4, 2.85, 0.1
CORNERS = walls.rectangle(X0, Y0, X1, Y1)
YARD = walls.rectangle(X0 + 0.1, -5.0, 5.8, Y1 - 0.1)
DOOR = 3.3
STORE = (3.75, 2.25, 1.45)  # the round hut for the cotton
WHITE = [(0.62, e.HEMATITE), (0.72, e.OCHRE), (9, e.LIME)]


def build(m):
    b = m.body
    window = lambda u: walls.window(u, 0.75, 0.6, 1.55)  # noqa: E731
    walls.enclosure(b, CORNERS, H, [[window(1.4), walls.door(DOOR, 1.25, 2.1, F), window(5.2)], [window(3.0)], [window(1.6), window(5.0)], [window(1.5), window(3.6)]], WHITE, [(0.9, e.HEMATITE), (1.0, e.BLUE), (9, e.LIME)], step=1.3)
    # A hem of diamonds goes around the house, as on the cloth of Kush.
    for n in range(4):
        a, c = CORNERS[n], CORNERS[(n + 1) % 4]
        length = abs(a[0] - c[0]) + abs(a[1] - c[1])
        with b.along(a, c), b.placed(0, 0, 0, tilt=-2.29):
            paint.stripe(b, 0.45, length - 0.45, H - 0.42, 0.07, e.BLUE)
            count = round((length - 1) / 0.42)
            for i in range(count):
                u = 0.5 + (length - 1) * (i + 0.5) / count
                if n or abs(u - DOOR) > 1.1:
                    walls.diamond(b, u, H - 0.2, 0.12, e.DEEP_BLUE if i % 2 else e.RED)
    with b.indoors():
        surface(b, CORNERS, F, e.FLOOR, inset=walls.THICK - 0.02)
    _yard(m)
    _roof(m.roof)
    _room(m.interior)
    m.marker("Door", 2.4, -6.0, 0)
    m.work((-4.0, 2.6, F, 180), (-0.6, 2.6, F, 180), (-2.95, -2.7, 0.03, -90), (3.65, -0.5, 0.03, 0), (0.2, -2.75, 0.03, 180))
    m.marker("Store", -2.3, 1.1, F)
    _site(m.stages)


def _yard(m):
    b, r = m.body, m.roof
    ground.yard(b, [(X0 + 0.25, -4.8), (5.6, -4.8), (5.6, Y0 + 0.1), (X0 + 0.25, Y0 + 0.1)], 0.03, soft=0)
    ground.yard(b, [(X1 - 0.1, Y0 + 0.1), (5.6, Y0 + 0.1), (5.6, Y1 - 0.2), (X1 - 0.1, Y1 - 0.2)], 0.03, soft=0)
    ground.yard(b, [(1.3, -4.8), (0.9, -5.8), (2.4, -6.3), (3.9, -5.8), (3.5, -4.8)], 0.022)
    # The wall of the yard ends at the house.
    rim(b, YARD, 0, 1.2, e.LIME, thick=0.24, lean=0.03, gaps=[(0, 7.0, 8.8), (2, 4.95, 11.1), (3, 0.05, 4.75)], bands=[(0.42, e.HEMATITE)], cap=e.HEMATITE, step=1.7)
    for x in (1.35, 3.45):
        b.box(x, -4.84, 0, 0.46, 0.46, 1.75, e.LIME, bevel=0.04)
        b.box(x, -4.84, 0, 0.5, 0.5, 0.45, e.HEMATITE, bevel=0.0)
        b.box(x, -4.84, 1.72, 0.58, 0.58, 0.14, e.HEMATITE, bevel=0.03, bottom=True)
    x, y, size = STORE
    straw.withies(b, x, y, size, 2.05, gate=1.0, rows=3, sticks=20)
    straw.dome(r, x, y, 2.1, size, 1.7, eave=0.36, layers=4, points=20, bulge=0.45, bands=2, tip="knot")
    with b.indoors():
        ground.round_yard(b, x, y, size - 0.05, 0.05, color=e.FLOOR, soft=0, count=14)
    ground.side_ladder(b, X1, 0.76, H + roofs.UP + roofs.EDGE)
    # Two jars of blue dye, and one of red.
    for px, py, tone, s in ((-3.9, -2.55, e.BLUE, 0.95), (-4.55, -3.6, e.DEEP_BLUE, 0.95), (-3.5, -3.75, e.RED, 0.8)):
        weaving.dye_jar(b, px, py, 0.03, tone, s)
    weaving.line(b, (-2.4, -2.05), (1.6, -2.05), 2.05, [(0.2, 1.15, 1.45, e.BLUE, e.COTTON[0]), (0.52, 1.1, 1.3, e.COTTON[0], e.BLUE), (0.83, 1.0, 1.45, e.BLUE, e.COTTON[0])])
    weaving.line(b, (-1.9, -4.15), (0.9, -4.15), 1.8, [(0.28, 1.0, 1.2, e.COTTON[1], e.RED), (0.72, 1.0, 1.25, e.BLUE, e.COTTON[0])])
    # Raw cotton from the field, and a few plants of it.
    goods.mat(b, 3.7, -1.55, 0.03, 1.7, 1.2)
    goods.heap(b, 3.6, -1.5, 0.05, 1.05, e.COTTON, rough=0.12)
    for k, (px, py) in enumerate(((4.95, -2.9), (4.4, -3.5), (5.1, -4.0))):
        goods.basket(b, px, py, 0.03, 0.62, fill=e.COTTON, count=8)
    for px in (1.7, 2.35):
        plants.cotton(b, px, 3.55, 0.03, 0.85)
    goods.jar(b, -5.0, -1.15, 0.03, 0.9)
    goods.jar(b, 0.55, -1.0, 0.03, 0.75, painted=True)


def _roof(r):
    roofs.flat_roof(r, CORNERS, H, color=e.LIME, cap=e.HEMATITE)
    z = H + roofs.UP
    weaving.line(r, (-4.7, 2.9), (-0.9, 2.9), z + 1.5, [], post=False)
    for x in (-4.7, -0.9):
        r.rod((x, 2.9, z), (x, 2.9, z + 1.62), 0.05, e.ACACIA, sides=6)
    for k, (tone, stripe) in enumerate(((e.COTTON[0], e.BLUE), (e.RED, e.COTTON[0]), (e.COTTON[1], e.BLUE))):
        goods.hanging(r, -3.95 + k * 1.15, 2.9, z + 1.52, 0.95, 1.05, tone, stripe)
    goods.mat(r, -2.2, 1.0, z, 2.2, 1.2, border=e.BLUE)
    for k in range(3):
        goods.cloth(r, -2.9 + k * 0.7, 1.0, z + 0.02, layers=2 + k % 2)
    goods.jar(r, 0.1, 0.4, z, 0.65)


def _room(i):
    for k, (x, tone, stripe, done) in enumerate(((-4.0, e.COTTON[0], e.BLUE, 0.5), (-2.3, e.BLUE, e.COTTON[0], 0.32), (-0.6, e.COTTON[1], e.RED, 0.62))):
        weaving.loom(i, x, 3.35, F, cloth=tone, stripe=stripe, done=done)
    weaving.spindles(i, -3.2, 2.75, F)
    weaving.spindles(i, -1.45, 2.8, F, turn=40)
    goods.shelf(i, -5.07, 0.9, F, w=1.6, h=1.3, rows=3, turn=90, goods=lambda p, x, y, z, n: goods.cloth(p, x, y, z, 0.28, 0.24, 2, [(e.BLUE, e.COTTON[0]), (e.COTTON[1], e.RED), (e.DEEP_BLUE, e.BLUE)][n % 3]))
    goods.table(i, 0.1, 0.85, F, 0.6, 1.4, 0.5)
    goods.cloth(i, 0.1, 0.55, F + 0.5, layers=3)
    goods.cup(i, 0.1, 1.2, F + 0.5, 0.2, fill=e.BLUE)
    goods.mat(i, -2.3, 0.7, F, 1.7, 0.9, border=e.BLUE)
    goods.stool(i, -3.7, 0.15, F)
    # The hut is full of cotton.
    x, y, _ = STORE
    for dx, dy, s in ((-0.6, 0.55, 1.15), (0.55, 0.45, 1.25), (0.0, 0.85, 1.0)):
        goods.heap(i, x + dx, y + dy, 0.05, s, e.COTTON, rough=0.1)
    goods.basket(i, x + 0.85, y - 0.4, 0.05, 0.5, fill=e.COTTON)


def _site(parts):
    one, two, three = parts
    ground.marked(one, X0, -5.0, 5.8, Y1)
    door = [(0, DOOR - 0.7, DOOR + 0.7)]
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, [(X0 - 0.4, -5.4), (6.2, -5.4), (6.2, Y1 + 0.4), (X0 - 0.4, Y1 + 0.4)], 0.03)
        ground.brick_walls(part, CORNERS, H, share, door)
        straw.withies(part, *STORE, 1.95 * (0.55 if share < 1 else 1), gate=1.0, rows=2, sticks=16)
    ground.stack(two, 2.4, -2.6)
    ground.drying(two, -2.6, -3.0, 6, 3)
    ground.beams(three, CORNERS, H)
    straw.ribs(three, STORE[0], STORE[1], 1.95, STORE[2], 1.7, count=10, rings=2)
    ground.brick_walls(three, YARD, 1.05, 1.0, [(0, 7.0, 9.0), (2, 0, 11.3), (3, 0, 9.3)], wide=1.7, thick=0.32)
