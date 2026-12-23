"""The bakery and brewery: three round ovens under a high roof for the smoke, wide jars for the beer, and a deep porch for the hungry."""

from shared import columns, goods, ground, palette as p, roofs, walls

X, Y0, Y1, H = 4.5, -1.1, 3.6, 2.75
F = 0.14
PORCH = -2.95
CORNERS = walls.rectangle(-X, Y0, X, Y1)
POSTS = [(x, PORCH) for x in (-4.1, -1.37, 1.37, 4.1)]
WALL = 0.75  # between the bread and the beer
VENT = walls.rectangle(-4.35, 1.05, 0.15, 3.45)


def build(m):
    b = m.body
    front = [walls.gap(2.45, 2.7, 2.25, F), walls.door(5.4), walls.gap(7.4, 1.9, 1.35, 1.0)]
    walls.enclosure(b, CORNERS, H, [front, [walls.window(1.2), walls.window(3.3)], [walls.window(1.4), walls.window(3.0)], [walls.window(1.5)]])
    b.box(-2.05, Y0 + 0.18, F + 2.22, 3.3, 0.5, 0.2, p.CEDAR, bevel=0.024, bottom=True)
    b.box(2.9, Y0 + 0.18, 2.33, 2.5, 0.5, 0.17, p.CEDAR, bevel=0.024, bottom=True)
    b.box(2.9, Y0 - 0.02, 0.92, 2.3, 0.62, 0.09, p.PALE_WOOD, bevel=0.024, bottom=True)  # people get their beer here
    with b.indoors():
        roofs.floor(b, -X + 0.35, Y0 + 0.02, X - 0.35, Y1 - 0.35, F, p.EARTH)
        walls.partition(b, (WALL - 0.4, 0.95), (WALL - 0.4, Y1 - 0.3), H - 0.012)
    _porch(b)
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", 0.9, PORCH - 1.4, 0)
    m.work((-2.35, 1.15, F, 180), (2.75, 1.25, F, 180), (-2.75, -0.55, F, 180), (2.9, -0.2, F, 0))
    m.marker("Store", 0.9, 0.2, F)
    _site(m.stages)


def _porch(b):
    ground.yard(b, [(-X, Y0), (-X, -3.6), (-2, -4.1), (2, -4.1), (X, -3.6), (X, Y0)], soft=1)
    b.box(0, (PORCH + Y0) / 2 - 0.15, 0, 2 * X, Y0 - PORCH + 0.72, 0.13, p.MUD_PALE, bevel=0.03)
    for x, y in POSTS:
        columns.column(b, x, y, 0.13, 2.3, 0.105, sides=8)
    # Loaves on a table for the workers, and what the mill sent.
    goods.table(b, -3.3, -2.0, 0.13, 1.5, 0.62, 0.72)
    for k in range(5):
        goods.loaf(b, -3.86 + k * 0.28, -2.0 + (k % 2) * 0.2 - 0.1, 0.85, 0.27, kind=k)
    for k, (x, y) in enumerate(((-0.75, -1.5), (-0.2, -1.6))):
        goods.sack(b, x, y, 0.13, 0.62, open_top=p.LINEN[2] if k else None)
    for k in range(3):
        goods.jar(b, 2.2 + k * 0.62, -2.35, 0.13, 0.82, seal=k != 1)
    goods.jar(b, 5.0, 0.4, 0, 0.95, color=p.CLAY)
    goods.jar(b, 5.0, 1.15, 0, 0.85)
    for row in range(3):  # wood for the ovens, along the wall
        for k in range(5 - row):
            b.rod((-4.78, 0.2 + (k + row * 0.5) * 0.27, 0.13 + row * 0.23), (-5.45, 0.2 + (k + row * 0.5) * 0.27, 0.13 + row * 0.23), 0.125, p.BARK, sides=6, end_color=p.PALE_WOOD[1])


def _roof(r):
    roofs.flat(r, -X, Y0, X, Y1, H, (1, 1, 1, 1))
    top = H + roofs.UP
    # The smoke leaves through many slits.
    slits = [walls.window(u, 0.26, 0.5, 0.24, bars=0) for u in (0.55, 1.4, 2.25, 3.1, 3.95)]
    side = [walls.window(u, 0.26, 0.5, 0.24, bars=0) for u in (0.65, 1.75)]
    walls.upper(r, VENT, top - 0.01, 0.95, [slits, side, slits, side])
    x0, y0, x1, y1 = *VENT[0], *VENT[2]
    roofs.flat(r, x0, y0, x1, y1, top + 0.94, out=0.34)
    for k in range(3):
        x = -3.55 + k * 1.45
        r.lathe(x, 2.3, top + 0.94 + roofs.UP, [(0.24, 0), (0.2, 0.3), (0.25, 0.36), (0.25, 0.44), (0.17, 0.44)], p.CLAY, sides=8, smooth=False, top=False)
        r.lathe(x, 2.3, top + 0.94 + roofs.UP, [(0.19, 0.36), (0.04, 0.37)], p.SOOT, sides=8)
    columns.beam(r, (-X, PORCH), (X, PORCH), 2.445, 0.22, 0.18)
    y = Y0 - 0.44
    for k in range(9):
        x = -4.3 + k * 1.075
        r.beam((x, PORCH - 0.4, 2.68), (x, Y0, 2.68), 0.1, 0.11, p.CEDAR)
    r.box(0, (PORCH - 0.45 + y) / 2, 2.735, 2 * X + 0.3, y - PORCH + 0.45, 0.09, p.REED[1], bevel=0.0, bottom=True)
    roofs.floor(r, -X - 0.13, PORCH - 0.43, X + 0.13, y - 0.01, 2.832, p.REED, 0.55)
    # Malt dries on a mat, and jars wait for the next beer.
    r.box(2.6, 2.3, top, 2.2, 1.5, 0.05, p.REED, bevel=0.0)
    goods.heap(r, 2.6, 2.3, top + 0.05, 1.9, 1.2, 0.15)
    for k in range(3):
        goods.jar(r, 1.5 + k * 0.62, 0.0, top, 0.72, seal=False, color=p.CLAY)


def _rooms(i):
    for k in range(3):
        goods.dome_oven(i, -3.45 + k * 1.27, 2.55, F, 1.16)
    goods.table(i, -2.9, 0.15, F, 1.9, 0.62)
    for k in range(4):
        i.lump(-3.55 + k * 0.42, 0.15, F + 0.7, (0.26, 0.26, 0.15), p.LINEN[1], sides=7, rough=0.05, small=True)
    i.rod((-2.0, -0.08, F + 0.76), (-2.0, 0.37, F + 0.76), 0.055, p.CEDAR, sides=6)
    goods.shelf(i, -3.95, 1.0, F, 1.5, 1.35, turn=90, goods=lambda q, x, y, z, n: goods.loaf(q, x, y, z, 0.29, kind=n))
    # The beer: wet barley in wide jars on a bench, and the thin beer drips into the jars below.
    i.box(2.55, 2.75, F, 3.1, 0.8, 0.6, p.MUD, bevel=0.04)
    for k, tone in enumerate((p.GRAIN[1], p.BREAD[0], p.GRAIN[0])):
        goods.vat(i, 1.55 + k * 1.0, 2.75, F + 0.6, 0.9, fill=tone)
        goods.jar(i, 1.55 + k * 1.0, 2.05, F, 0.6, seal=False)
        i.rod((1.55 + k * 1.0, 2.4, F + 0.78), (1.55 + k * 1.0, 2.08, F + 0.68), 0.045, p.CLAY[1], sides=5)
    for k in range(3):
        goods.jar(i, 3.85, -0.3 + k * 0.66, F, 0.85)
    i.beam((1.0, 2.6, F), (0.72, 2.75, F + 1.7), 0.05, 0.05, p.PALE_WOOD)  # a paddle that leans on the wall
    i.box(0.98, 2.62, F, 0.24, 0.06, 0.36, p.PALE_WOOD, bevel=0.0)
    goods.basket(i, 1.35, 1.0, F, 0.5, fill=p.FIG)


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, PORCH, X, Y1, POSTS, 0.105)
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, ground.around(-X, PORCH - 0.4, X, Y1, 0.3), 0.03)
        ground.brick_walls(part, CORNERS, H, share, [(0, 1.1, 3.8), (0, 4.85, 5.95)])
        ground.brick_walls(part, [(WALL - 0.4, 0.95), (WALL - 0.4, Y1 - 0.4)], H, share, closed=False, thick=0.28)
        for x, y in POSTS:
            (columns.column(part, x, y, 0.03, 2.3, 0.105, sides=8) if share == 1 else columns.base(part, x, y, 0.03, 0.105))
    goods.dome_oven(two, -3.2, 2.5, 0.03, 1.16)
    ground.scaffold(two, (X, Y0), (X, Y1), 1.4)
    ground.heaps(two, 1.8, 0.4)
    ground.beams(three, -X, Y0, X, Y1, H)
    columns.beam(three, (-X, PORCH), (X, PORCH), 2.33, 0.22, 0.18)
