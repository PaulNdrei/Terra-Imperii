"""The first home: a hut of wood, clay and straw, like the hut of Romulus on the Palatine hill."""

from kit import furniture, joinery, palette as c, props, roofs, stages, walls

W, D, H, CUT = 2.5, 2.0, 2.22, 0.7


def build(m):
    corners = [
        (-W + CUT, -D), (W - CUT, -D), (W, -D + CUT), (W, D - CUT),
        (W - CUT, D), (-W + CUT, D), (-W, D - CUT), (-W, -D + CUT),
    ]  # fmt: skip
    clay = [(0.45, c.EARTH[2]), (9, c.DAUB)]
    door = walls.gap(W - CUT, 1.1, 2.0, 0.05)
    small = dict(shutter=c.PALE_WOOD, sill=False)
    holes = [[door], [], [walls.window(1.3, 0.6, 0.55, 1.1, **small)], [], [], [], [walls.window(1.3, 0.6, 0.55, 1.1, **small)]]
    walls.enclosure(m.body, corners, H, holes, clay, [(9, c.OCHRE)], thick=0.22, step=0.75, cut=c.DARK_WOOD[1])
    _timber(m.body, corners, door)
    roofs.thatch_roof(m.roof, -W, -D, W, D, H + 0.1, 1.95, eave=0.5, layers=6, points=44, ridge_part=0.42)
    _yard(m.body)
    _room(m.interior, corners)
    m.marker("Door", 0, -D - 0.9, 0)
    m.work((0.3, -0.85, 0.05, 180), (-2.1, -D - 1.35, 0, 160))
    m.beds((-1.55, 0.45, 0.05), (1.55, 0.45, 0.05))
    m.marker("Store", 0.1, 1.2, 0.05)
    stages.site(m, -W, -D, W, D, H, rise=1.9)


def _timber(b, corners, door):
    for x, y in corners:
        b.rod((x * 1.005, y * 1.005, 0), (x * 0.99, y * 0.99, H + 0.02), 0.09, c.DARK_WOOD, sides=6)
    with b.placed(-W + CUT, -D, 0):
        joinery.frame(b, door, 0.22, c.DARK_WOOD, wide=0.15, out=0.08)
    # A leaning screen of woven sticks is the door.
    with b.placed(0.62, -D - 0.12, 0.03, turn=12, tilt=7):
        for i in range(6):
            b.box(0.08 + i * 0.17, 0, 0, 0.05, 0.05, 1.75, c.WOOD, bevel=0.0)
        for i in range(7):
            b.box(0.5, -0.03 if i % 2 else 0.03, 0.14 + i * 0.24, 1.02, 0.04, 0.12, c.STRAW, bevel=0.0, bottom=True)
    # The clay fell off here, and the sticks of the wall show.
    for a, b_, u, z in ((corners[7], corners[0], 0.5, 0.5), (corners[2], corners[3], 0.35, 0.35), (corners[4], corners[5], 2.4, 0.8), (corners[0], corners[1], 3.1, 1.2)):
        with b.along(a, b_):
            for row in range(5):
                wide = (0.34, 0.5, 0.56, 0.44, 0.26)[row]
                b.box(u + b.rng.uniform(-0.04, 0.04), 0.0, z + row * 0.085, wide, 0.045, 0.06, c.PALE_WOOD, bevel=0.0, bottom=True)
    for i in range(16):
        x, y = _around(i / 16)
        if abs(x) > 0.9 or y > 0:
            b.lump(x, y, -0.03, (0.42, 0.34, 0.26), c.STONE, sides=5)


def _around(t):
    """A point outside of the walls, for t from 0 to 1."""
    long, short = 2 * W, 2 * D
    s = t * 2 * (long + short)
    for start, way, size in (((-W, -D), (1, 0), long), ((W, -D), (0, 1), short), ((W, D), (-1, 0), long), ((-W, D), (0, -1), short)):
        if s <= size:
            x, y = start[0] + way[0] * s, start[1] + way[1] * s
            return x * (0.95 if abs(y) == D else 1.03), y * (0.93 if abs(x) == W else 1.04)
        s -= size
    return -W, -D


def _yard(b):
    furniture.ground(b, [(-1.0, -D), (-2.9, -3.0), (-2.7, -4.2), (-0.8, -4.4), (1.2, -4.2), (2.6, -3.2), (1.0, -D)], 0.025)
    props.amphora(b, 1.95, -2.35, 0, 0.75)
    props.pot(b, 2.4, -2.15, 0, 0.42)
    b.rod((-2.1, -3.0, 0), (-2.1, -3.0, 0.5), 0.24, c.BARK, sides=8, end_color=c.PALE_WOOD)
    with b.placed(-2.1, -3.0, 0.42, turn=30, tilt=-38):
        b.beam((0, 0, 0), (0, 0, 0.75), 0.045, 0.045, c.PALE_WOOD, up=(0, 1, 0))
        b.box(0.05, 0, 0.0, 0.22, 0.05, 0.16, c.IRON, bevel=0.0, bottom=True)
    props.log_pile(b, -3.05, 0.1, 0, length=1.1, across=4, rows=3, radius=0.1)
    # Fish and herbs dry on a rack.
    for y in (-1.1, 0.7):
        b.rod((3.15, y, 0), (3.15, y, 1.45), 0.045, c.WOOD, sides=5)
    b.rod((3.15, -1.3, 1.4), (3.15, 0.9, 1.4), 0.035, c.PALE_WOOD, sides=5)
    for i in range(6):
        y = -0.9 + i * 0.28
        b.lathe(3.15, y, 0.93 + b.rng.uniform(0, 0.08), [(0.02, 0), (0.09, 0.12), (0.06, 0.36), (0.02, 0.44)], [c.LEAF[i % 4], c.STRAW[0]], sides=5)


def _room(i, corners):
    furniture.ground(i, [(x * 0.97, y * 0.97) for x, y in corners], 0.045, soft=0)
    furniture.hearth(i, 0, 0.05, 0.05, 0.42, stones=8)
    for x in (-0.5, 0.5):
        i.rod((x, 0.05, 0), (x, 0.05, 1.1), 0.03, c.WOOD, sides=5)
    i.rod((-0.62, 0.05, 1.07), (0.62, 0.05, 1.07), 0.028, c.WOOD, sides=5)
    i.lathe(0, 0.05, 0.52, [(0.08, 0), (0.2, 0.1), (0.2, 0.22), (0.23, 0.26)], c.IRON, sides=8, bottom=True)
    furniture.straw_bed(i, -1.55, 0.35, 0.04, blanket=c.RED)
    furniture.straw_bed(i, 1.55, 0.35, 0.04, blanket=c.TEAL)
    furniture.shelf(i, 0.05, 1.58, 0.04, w=1.5, h=1.3, d=0.3, rows=3, goods=lambda p, x, y, z: props.jar(p, x, y, z, 0.27))
    props.basket(i, 1.05, 1.35, 0.04, 0.42)
    props.sack(i, -0.95, 1.4, 0.04, 0.55, open_top=c.GRAIN)
    furniture.stool(i, 0.75, -0.95, 0.04)
    furniture.stool(i, -0.75, -0.9, 0.04)
    props.dolium(i, -1.55, -1.2, 0.04, 0.72)
    for k in range(4):
        i.lathe(1.35 + k * 0.17, -1.5 + k * 0.14, 1.35, [(0.02, 0), (0.08, 0.1), (0.05, 0.32), (0.02, 0.4)], [c.LEAF[k], c.STRAW[0]], sides=5)
    i.rod((1.2, -1.62, 1.76), (2.0, -0.98, 1.76), 0.025, c.WOOD, sides=5)
