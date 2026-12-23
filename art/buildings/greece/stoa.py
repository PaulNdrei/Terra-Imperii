"""The market of a Greek city: a long porch (stoa) where people talk in the shade, small rooms behind it, and the square
with its tables before it."""


from shared import columns, goods, palette as g, plants, roofs, site, walls

X = 10.2
FRONT, MIDDLE, BACK = -1.5, 2.0, 4.9  # the columns, the wall of the rooms, and the back wall
F, TALL = 0.4, 3.1
H = F + TALL  # the foot of the beam
COUNT = 12
AT = [-X + 0.42 + (2 * X - 0.84) * k / (COUNT - 1) for k in range(COUNT)]
ROOMS = [-X + 0.2, -5.1, 0.0, 5.1, X - 0.2]
STALLS = [(-6.3, -4.6, 4, 2.7, g.PURPLE), (5.9, -4.8, -5, 2.7, g.BAND)]
RISE = 1.15


def build(m):
    b = m.body
    _floor(b)
    _shell(b)
    for x in AT[1:-1]:
        columns.doric(b, x, FRONT, F, TALL, 0.235, fine=False, stone=g.LIMESTONE[1], sides=8)
    _roof(m.roof)
    _square(b)
    for x, y, turn, wide, tone in STALLS:
        with b.placed(x, y, 0, turn=turn), m.roof.placed(x, y, 0, turn=turn), m.interior.placed(x, y, 0, turn=turn):
            _stall(b, m.roof, wide, tone)
            (_pots if x < 0 else _food)(b, m.interior, wide)
    _changer(b, m.interior)
    _rooms(m.interior)
    m.marker("Door", 0, -6.2, 0)
    m.work((-6.3, -3.75, 0.02, 4), (5.9, -3.95, 0.02, -5), (2.35, 0.75, F, 0), (-2.6, 0.75, F, 0))
    m.marker("Store", 2.5, 3.2, F)
    _site(m.stages)


def _floor(b):
    b.box(0, (FRONT + BACK) / 2 - 0.35, 0, 2 * X + 0.3, BACK - FRONT + 1.4, F / 2, g.LIMESTONE[2], bevel=0.03)
    b.box(0, (FRONT + BACK) / 2 - 0.15, F / 2 - 0.02, 2 * X + 0.1, BACK - FRONT + 0.75, F / 2 + 0.02, g.LIMESTONE[1], bevel=0.03)


def _shell(b):
    """Walls on three sides. The ends of the porch are walls too, so the sun comes only from the front."""
    points = [(X, FRONT - 0.2), (X, BACK), (-X, BACK), (-X, FRONT - 0.2)]
    outside = [(0.7, g.LIMESTONE[0]), (9, g.MUD_PALE)]
    inside = [(1.0, g.BAND), (1.1, g.CREAM), (9, g.PLASTER)]
    w = walls.window
    with b.placed(0, 0, F):
        walls.run(b, points, TALL + 0.35, [[], [w(2.6, z=2.0), w(7.7, z=2.0), w(12.8, z=2.0), w(17.8, z=2.0)], []], outside, inside, step=5.2)
        for s in (-1, 1):
            b.box(s * (X - 0.18), FRONT - 0.2, 0, 0.46, 0.44, TALL - 0.24, g.LIMESTONE[1], bevel=0.0)
            b.box(s * (X - 0.18), FRONT - 0.2, TALL - 0.26, 0.6, 0.56, 0.26, g.LIMESTONE[1], bevel=0.0, bottom=True)
        doors = [walls.door(x - ROOMS[0] - 0.12, 1.05, 2.15, 0.0, leaves=0, step=False, trim=g.WOOD) for x in (-8.4, -3.3, 1.9, 6.9)]
        walls.inner(b, (ROOMS[0] + 0.12, MIDDLE), (ROOMS[-1] - 0.12, MIDDLE), TALL + 0.33, doors, inside, step=3.4)
        for x in ROOMS[1:-1]:
            walls.inner(b, (x, MIDDLE + 0.1), (x, BACK - 0.3), TALL + 0.31, [], walls.PLAIN, step=3)


def _roof(r):
    y = FRONT
    r.box(0, y, H, 2 * X + 0.12, 0.5, 0.33, g.LIMESTONE[1], bevel=0.0, bottom=True)
    r.box(0, y, H + 0.31, 2 * X + 0.2, 0.6, 0.08, g.BAND, bevel=0.0, bottom=True)
    r.box(0, y, H + 0.37, 2 * X + 0.1, 0.48, 0.36, g.CREAM, bevel=0.0)
    for k in range(COUNT * 2 - 1):
        x = AT[0] + (AT[-1] - AT[0]) * k / (COUNT * 2 - 2)
        r.box(x, y - 0.24, H + 0.37, 0.3, 0.1, 0.33, g.BLUE, bevel=0.0)
    z = H + 0.73
    front, back = roofs.gable(r, -X, FRONT - 0.2, X, BACK, z, RISE, eave=0.35, side=0.25, wall=None, tile=(0.98, 1.7), tails=0)
    for s in (-1, 1):
        a, e = ((X, FRONT - 0.2), (X, BACK)) if s > 0 else ((-X, BACK), (-X, FRONT - 0.2))
        roofs.upper(r, [front, back], a, e, H + 0.35, color=g.MUD_PALE, step=3.4)
        roofs.leaf(r, s * (X + 0.26), (FRONT - 0.2 + BACK) / 2, z + RISE + 0.24, 0.5, turn=90 * s)
    roofs.upper(r, back, (X, BACK), (-X, BACK), H + 0.35, color=g.MUD_PALE, step=5)
    low = front.z(0, FRONT - 0.55) + 0.09
    for k in range(COUNT):
        roofs.leaf(r, AT[k], FRONT - 0.58, low, 0.34, color=g.CREAM, back=g.BAND if k % 2 else g.BLUE, fine=False)


def _ground(part):
    site.earth(part, [(-X + 0.2, FRONT - 0.6), (-X, -5.6), (-5, -6.6), (0, -6.9), (5, -6.6), (X, -5.6), (X - 0.2, FRONT - 0.6)], 0.02)


def _square(b):
    _ground(b)
    columns.altar(b, -1.2, -4.3, 0.02, 0.85, 0.65, 0.85, fire=False)
    columns.basin(b, 1.5, -4.4, 0.02, 0.85, 0.44)
    plants.olive(b, 9.0, -4.0, 0.02, 1.15, seed=11)
    columns.herm(b, -9.3, -3.0, 0.02)


def _stall(b, r, w, tone):
    """A table under a cloth of wool with a colored edge."""
    for x in (-w / 2, w / 2):
        b.box(x, -0.75, 0, 0.09, 0.09, 2.1, g.WOOD, bevel=0.0)
        b.box(x, 0.95, 0, 0.09, 0.09, 2.4, g.WOOD, bevel=0.0)
    b.box(0, -0.2, 0.74, w - 0.2, 0.85, 0.08, g.PALE_WOOD, bevel=0.0, bottom=True)
    for x in (-1, 1):
        b.box(x * (w / 2 - 0.35), -0.2, 0, 0.1, 0.7, 0.75, g.WOOD, bevel=0.0)
    marks = [-w / 2 - 0.2, -w / 2 + 0.12, 0, w / 2 - 0.12, w / 2 + 0.2]
    rows = [(-1.05, 2.05), (-0.8, 2.12), (0.1, 2.2), (1.15, 2.46)]
    cream = r.pick(g.WOOL, 0.02)
    r.sheet([[(x, y, z - (0.07 if 0 < n < 4 and k == 2 else 0)) for n, x in enumerate(marks)] for k, (y, z) in enumerate(rows)], lambda k, n: tone if n in (0, 3) or k == 0 else cream, thick=0.03)


def _pots(b, i, w):
    for k, (x, kind, size) in enumerate(((-0.95, "amphora", 0.62), (-0.5, "jug", 0.42), (-0.05, "krater", 0.5), (0.45, "oil", 0.42), (0.9, "amphora", 0.55))):
        goods.vase(i, x, -0.25 + (k % 2) * 0.12, 0.82, size, kind)
    goods.vase(b, w / 2 + 0.55, -0.55, 0.02, 0.85, "krater")
    goods.vase(i, -w / 2 - 0.35, -0.6, 0.02, 1.0)


def _food(b, i, w):
    for k, fill in enumerate((g.FIGS, g.OLIVES, g.BREAD)):
        goods.basket(i, -0.82 + k * 0.8, -0.2, 0.82, 0.56, fill=fill)
    goods.jar(b, w / 2 + 0.3, -0.5, 0.02, 0.95)
    goods.basket(i, -w / 2 - 0.35, -0.55, 0.02, 0.62, fill=g.FIGS, count=4)


def _changer(b, i):
    """The table of the man who changes silver, and the table of the officials who test weights and measures."""
    for x in (2.35, -2.6):
        b.box(x, 0.0, F + 0.7, 1.7, 0.66, 0.08, g.WOOD if x > 0 else g.MARBLE, bevel=0.0, bottom=True)
        for s in (-1, 1):
            b.box(x + s * 0.65, 0.0, F, 0.12, 0.56, 0.71, g.DARK_WOOD if x > 0 else g.LIMESTONE, bevel=0.0)
    for k in range(6):
        i.lathe(1.75 + (k % 3) * 0.16, -0.1 + (k // 3) * 0.17, F + 0.78, [(0.055, 0), (0.05, 0.05 + 0.03 * (k % 3))], (g.GRAY, g.BRONZE)[k % 2], sides=6, smooth=False)
    goods.chest(i, 3.5, 0.55, F, 0.7, turn=-90)
    # A balance with two bowls.
    i.rod((2.85, 0, F + 0.78), (2.85, 0, F + 1.4), 0.025, g.BRONZE, sides=5)
    i.beam((2.55, 0, F + 1.36), (3.15, 0, F + 1.4), 0.035, 0.035, g.BRONZE)
    for s, z in ((-1, 0.98), (1, 1.02)):
        i.beam((2.85 + s * 0.29, 0, F + z), (2.85 + s * 0.29, 0, F + 1.38), 0.015, 0.015, g.WOOL, ends=False)
        i.lathe(2.85 + s * 0.29, 0, F + z - 0.04, [(0.04, 0), (0.13, 0.05)], g.BRONZE, sides=7, bottom=True, top=True)
    for k in range(4):
        i.box(-3.15 + k * 0.32, 0, F + 0.78, 0.13 + 0.035 * k, 0.13 + 0.035 * k, 0.1 + 0.02 * k, g.LAVA, bevel=0.0)
    goods.vase(i, -1.95, 0.05, F + 0.78, 0.3, "jug")
    # The benches stand between the doors of the rooms.
    for x in (-5.85, 4.4):
        b.box(x, 1.55, F, 2.6, 0.42, 0.42, g.LIMESTONE[0], bevel=0.0)


def _rooms(i):
    z = F + 0.004
    # The officials of the city eat together: couches along the walls.
    for x, y, turn, tone in ((-9.35, 3.45, 0, g.PURPLE), (-7.6, 4.05, 90, g.GREEN), (-5.72, 3.45, 0, g.BAND)):
        goods.couch(i, x, y, z, turn=turn, blanket=tone)
    goods.table(i, -7.7, 3.2, z, 0.8, 0.42, 0.46)
    goods.vase(i, -7.6, 3.2, z + 0.46, 0.3, "krater")
    goods.cup(i, -7.95, 3.2, z + 0.46)
    # The room of the records.
    goods.table(i, -2.0, 3.6, z, 1.3, 0.6, 0.7)
    goods.chair(i, -2.0, 4.15, z)
    i.box(-2.1, 3.6, z + 0.7, 0.42, 0.3, 0.03, g.CREAM, bevel=0.0)
    goods.shelf(i, -4.0, 4.3, z, w=1.5, h=1.5, rows=3, goods=_scroll, step=0.3)
    goods.chest(i, -0.7, 2.6, z, 0.9, turn=-90)
    # The store of the market: the middle stays free for goods.
    for k in range(3):
        goods.jar(i, 4.5, 2.7 + k * 0.5, z, 0.95, turn=90)
    goods.sack(i, 0.7, 4.2, z, 0.65, fill=g.GRAIN[0])
    goods.sack(i, 1.25, 4.25, z, 0.6)
    goods.basket(i, 0.65, 3.5, z, 0.55, fill=g.FIGS)
    # The shop of the vases.
    goods.shelf(i, 7.7, 4.3, z, w=2.6, h=1.6, rows=3, goods=lambda p, x, y, h, n: goods.vase(p, x, y, h, 0.3, ("jug", "oil", "cup")[n % 3]) if n % 3 < 2 else goods.cup(p, x, y, h, 0.24), step=0.5)
    goods.vase(i, 5.8, 4.1, z, 0.95)
    goods.vase(i, 9.4, 3.0, z, 0.9, "krater")
    goods.stool(i, 8.4, 3.1, z)


def _scroll(p, x, y, z, n):
    p.rod((x, y - 0.13, z + 0.05), (x, y + 0.13, z + 0.05), 0.05, g.CREAM, sides=5, end_color=g.WOOD[0])


def _site(parts):
    one, two, three = parts
    site.marked(one, -X, FRONT - 1.2, X, BACK)
    lines = [((X, FRONT - 0.2), (X, BACK)), ((X, BACK), (-X, BACK)), ((-X, BACK), (-X, FRONT - 0.2))]
    site.stones(one, [((-X, FRONT - 0.6), (X, FRONT - 0.6)), *lines])
    for part, share in ((two, 0.45), (three, 1.0)):
        _ground(part)
        _floor(part)
        site.walls(part, lines, TALL + 0.35, share, wide=2.4, z=F)
        site.walls(part, [((-X + 0.4, MIDDLE), (X - 0.4, MIDDLE))], TALL + 0.3, share, [(0, x + X - 0.95, x + X + 0.15) for x in (-8.4, -3.3, 1.9, 6.9)], thick=0.26, wide=2.2, z=F)
        for n, x in enumerate(AT[1:-1]):
            tall = TALL if part is three else 0.55 * (1 + n * 5 % 3)
            part.lathe(x, FRONT, F, [(0.235, 0), (0.235 - 0.018 * tall, tall)], g.LIMESTONE, sides=8, smooth=False)
    site.bricks(two, -4.0, -3.6)
    columns.altar(three, -1.2, -4.3, 0.02, 0.85, 0.65, 0.85, fire=False)
    three.box(0, FRONT, H, 2 * X + 0.12, 0.5, 0.33, g.LIMESTONE[1], bevel=0.0, bottom=True)
    middle = (FRONT - 0.2 + BACK) / 2
    pitch = RISE / (middle - FRONT + 0.2)
    for s, y in ((1, FRONT - 0.2), (-1, BACK)):
        plane = roofs.Pitch((0, y), 90 * s, pitch, H + 0.45)
        site.rafters(three, plane, [(-X, y), (X, y), (X, middle), (-X, middle)][::s], 1.7)
    for k in range(6):
        x = -X + 0.3 + (2 * X - 0.6) * k / 5
        three.box(x, middle, H + 0.33, 0.18, BACK - FRONT, 0.18, g.WOOD, bevel=0.0, bottom=True)
        three.box(x, middle, H + 0.5, 0.15, 0.15, RISE - 0.2, g.WOOD, bevel=0.0)
