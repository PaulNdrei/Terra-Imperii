"""The bakery: a mill with a long bar and a table for the dough in the room, and two round ovens in the court."""

from shared import columns, goods, palette as g, plants, roofs, site, walls

X0, XM, X1, Y0, Y1 = -5.2, 0.3, 5.3, -3.7, 4.2  # the room lies on the left of XM, and the court on its right
H, LOW, F = 3.15, 1.35, 0.12
RISE = 0.98
SHOP, DOOR = 1.75, 4.3  # along the front
GATE = (2.0, 3.5)
OVENS = [(1.95, 2.75, 1.35), (4.0, 2.75, 1.35)]
SHED = 1.35  # the front of the roof over the ovens
BEAM = 2.36  # its height there. The roof stays under the eave of the room.


def build(m):
    b = m.body
    _shell(b)
    _front(m)
    _court(b)
    _roof(m.roof)
    _room(m.interior)
    m.marker("Door", X0 + DOOR, Y0 - 1.0, 0)
    m.work((-3.12, 1.2, F, -90), (-1.75, 0.65, F, 0), (1.95, 0.95, 0.05, 180), (-3.45, -2.75, F, 0))
    m.marker("Store", -1.0, 2.6, F)
    _site(m.stages)
    # The ovens belong on the left, where the first camera of the game looks.
    m.mirror()


def _shell(b):
    w = walls.window
    ring = walls.rectangle(X0, Y0, XM, Y1)
    front = [walls.gap(SHOP, 2.1, 1.2, 0.98), walls.door(DOOR, 1.1, 2.05, F, color=g.BAND)]
    right = [walls.door(3.1, 1.15, 2.1, F, leaves=0, step=False)]
    walls.run(b, ring, H, [front, right, [w(1.6), w(4.0)], [w(1.9), w(5.6)]], closed=True, step=2.6)
    walls.worn(b, ring[3], ring[0], 3.7, 1.0, rows=4)
    walls.run(b, [(XM, Y0), (GATE[0], Y0)], LOW, [], inside=walls.COURT, cap=(False, True))
    walls.run(b, [(GATE[1], Y0), (X1, Y0), (X1, SHED)], LOW, [], inside=walls.COURT, cap=(True, False))
    walls.run(b, [(X1, SHED), (X1, Y1), (XM, Y1)], 2.35, [], inside=walls.COURT, cap=(True, False))
    walls.coping(b, [(XM, Y0), (GATE[0] - 0.02, Y0)], LOW)
    walls.coping(b, [(GATE[1] + 0.02, Y0), (X1 + 0.05, Y0)], LOW)
    walls.coping(b, [(X1, Y0 + 0.44), (X1, SHED)], LOW)
    with b.indoors():
        site.floor(b, X0 + 0.3, Y0 + 0.3, XM - 0.3, Y1 - 0.3, F, size=1.8)


def _front(m):
    """Bread on the counter, and a woman's basket of loaves before it."""
    b, x = m.body, X0 + SHOP
    b.box(x, Y0 + 0.05, 0.9, 2.5, 0.72, 0.1, g.LIMESTONE[1], bevel=0.03, bottom=True)
    b.box(x, Y0 + 0.08, 2.16, 2.6, 0.3, 0.17, g.WOOD, bevel=0.0, bottom=True)
    for k in range(6):
        goods.loaf(b, x - 0.9 + k * 0.36, Y0 - 0.04 + (k % 2) * 0.17, 1.0, 0.32)
    # The shutter of the shop is a light roof when it is open.
    m.roof.beam((x, Y0 - 0.02, 2.36), (x, Y0 - 1.15, 2.12), 2.5, 0.06, g.PALE_WOOD)
    for s in (-1, 1):
        m.roof.beam((x + s * 0.8, Y0 - 0.02, 2.32), (x + s * 0.8, Y0 - 1.18, 2.07), 0.12, 0.08, g.DARK_WOOD)
        m.roof.beam((x + s * 1.1, Y0 - 0.02, 1.5), (x + s * 1.1, Y0 - 1.05, 2.1), 0.05, 0.05, g.DARK_WOOD)
    goods.basket(b, x - 0.7, Y0 - 0.55, 0.015, 0.7, fill=g.BREAD)
    goods.basket(b, x + 0.25, Y0 - 0.6, 0.015, 0.6, fill=g.BREAD)
    goods.vase(b, X0 + DOOR + 0.95, Y0 - 0.35, 0.015, 0.8)
    site.earth(b, [(X0 + 0.2, Y0 + 0.34), (X0 - 0.1, Y0 - 1.2), (-1.5, Y0 - 1.8), (2.8, Y0 - 1.6), (4.6, Y0 - 0.9), (4.4, Y0 + 0.34)])


def _court(b):
    with b.indoors():
        site.cobbles(b, XM + 0.02, Y0 + 0.2, X1 - 0.3, Y1 - 0.3, 0.05, 0.85)
    for x, y, size in OVENS:
        goods.dome_oven(b, x, y, 0.05, size)
        b.lathe(x, y, 0.05 + 0.4 + size * 0.68, [(0.12, 0), (0.1, 0.16)], g.SOOT, sides=7, smooth=False)
    for x in (XM + 0.25, 2.95, X1 - 0.3):
        columns.post(b, x, SHED + 0.02, 0.05, BEAM - 0.2, 0.14)
    b.box((XM + X1) / 2, SHED + 0.02, BEAM - 0.16, X1 - XM - 0.1, 0.16, 0.16, g.WOOD, bevel=0.0, bottom=True)
    for k in range(9):
        y = 0.45 - (k % 5) * 0.2 if k < 5 else 0.35 - (k - 5) * 0.2
        b.rod((4.1, y, 0.13 + (k // 5) * 0.16), (4.95, y + 0.03, 0.13 + (k // 5) * 0.16), 0.09, g.BARK, sides=6, end_color=g.PALE_WOOD)
    goods.bench(b, 0.92, -1.5, 0.05, 1.5, 0.55, 0.74, turn=90)
    for k in range(4):
        goods.loaf(b, 0.92, -2.05 + k * 0.36, 0.79, 0.3)
    # The long shovel for the bread leans on the wall.
    b.beam((0.42, 0.95, 0.06), (0.36, 0.95, 1.9), 0.05, 0.05, g.PALE_WOOD, up=(0, 1, 0))
    b.box(0.36, 0.95, 1.8, 0.05, 0.36, 0.42, g.PALE_WOOD, bevel=0.0, bottom=True)
    plants.olive(b, 4.3, -2.6, 0.05, 1.0, seed=4)


def _roof(r):
    with r.placed((X0 + XM) / 2, 0, 0, turn=-90):
        half = (XM - X0) / 2
        roofs.gable(r, -Y1, -half, -Y0, half, H, RISE, eave=0.35, side=0.32, tile=(0.68, 0.98))
    roofs.leaf(r, (X0 + XM) / 2, Y0 - 0.33, H + RISE + 0.24, 0.44, color=g.TILES, back=g.COVERS[0])
    roofs.pent(r, XM + 0.02, SHED, X1, Y1, BEAM, 0.13, eave=0.3, side=0.0, sides=(False, True, False), tile=(0.7, 1.05), back=0.15)
    r.box((XM + X1) / 2 + 0.04, Y1 - 0.16, BEAM - 0.02, X1 - XM - 0.1, 0.3, 0.43, g.MUD, bevel=0.0, bottom=True)


def _room(i):
    # Grain becomes meal under the long bar, and the dough rests on the table.
    goods.quern(i, -4.45, 1.2, F, turn=90)
    goods.sack(i, -4.35, 2.55, F, 0.68, fill=g.GRAIN[0])
    goods.sack(i, -4.4, 3.35, F, 0.64)
    goods.sack(i, -3.7, 3.4, F, 0.6, fill=g.FLOUR)
    goods.bench(i, -1.75, -0.1, F, 2.1, 0.85, 0.78)
    for k in range(5):
        i.lump(-2.5 + k * 0.36, -0.05 - (k % 2) * 0.22, F + 0.78, (0.27, 0.27, 0.15), g.FLOUR, sides=7, rough=0.05, smooth=True, small=True)
    i.box(-1.0, 0.1, F + 0.78, 0.42, 0.34, 0.02, g.FLOUR, bevel=0.0)
    # A trough for the dough, and racks with loaves that wait for the ovens.
    i.box(-1.75, 1.65, F, 1.45, 0.62, 0.42, g.WOOD, bevel=0.0)
    i.box(-1.75, 1.65, F + 0.42, 1.36, 0.48, 0.05, g.FLOUR, bevel=0.024)
    goods.shelf(i, -2.2, 3.6, F, w=1.9, h=1.75, rows=4, goods=lambda p, x, y, z, n: goods.loaf(p, x, y, z, 0.29), step=0.42)
    for k in range(2):
        goods.jar(i, -0.45, 3.45 - k * 0.45, F, 0.9, turn=90)
    goods.pithos(i, -4.4, -0.55, F, 1.1, lid=False, fill=g.WATER, bands=False)
    goods.basket(i, -4.45, -1.6, F, 0.6, fill=g.BREAD)
    goods.basket(i, -4.4, -2.45, F, 0.55, fill=g.FIGS)
    goods.stool(i, -0.55, -2.6, F, turn=15)


def _site(parts):
    one, two, three = parts
    room = walls.rectangle(X0, Y0, XM, Y1)
    sides = list(zip(room, room[1:] + room[:1]))
    court = [((XM, Y0), (GATE[0], Y0)), ((GATE[1], Y0), (X1, Y0)), ((X1, Y0), (X1, Y1)), ((X1, Y1), (XM, Y1))]
    door = [(0, DOOR - 0.55, DOOR + 0.55), (1, 2.5, 3.7)]
    site.marked(one, X0, Y0, X1, Y1)
    site.stones(one, sides + court, door)
    for part, share in ((two, 0.5), (three, 1.0)):
        site.earth(part, [(X0 - 0.3, Y0 - 0.4), (X1 + 0.3, Y0 - 0.4), (X1 + 0.3, Y1 + 0.3), (X0 - 0.3, Y1 + 0.3)], 0.03, soft=0)
        site.walls(part, sides, H, share, door)
        site.walls(part, court, LOW, share)
        for x, y, size in OVENS:
            part.lathe(x, y, 0.03, [(0.6 * size, 0), (0.6 * size, 0.4)], g.LIMESTONE, sides=10, smooth=False)
    for x, y, size in OVENS:
        three.lathe(x, y, 0.43, [(0.54 * size, 0), (0.5 * size, 0.3 * size), (0.42 * size, 0.3 * size), (0.44 * size, 0.02)], g.WET_CLAY, sides=10, smooth=False)
    site.scaffold(two, (X0, Y1), (X0, Y0), H * 0.5)
    site.bricks(two, -2.6, 0.5)
    middle = (X0 + XM) / 2
    for s, x in ((1, X0), (-1, XM)):
        plane = roofs.Pitch((x, 0), 0 if s > 0 else 180, RISE / (middle - X0), H + 0.1)
        site.rafters(three, plane, [(x - s * 0.3, Y1 + 0.2), (x - s * 0.3, Y0 - 0.2), (middle, Y0 - 0.2), (middle, Y1 + 0.2)][::s])
    for k in range(4):
        y = Y0 + 0.3 + (Y1 - Y0 - 0.6) * k / 3
        three.box(middle, y, H, XM - X0, 0.16, 0.17, g.WOOD, bevel=0.0, bottom=True)
        three.box(middle, y, H + 0.15, 0.14, 0.14, RISE - 0.1, g.WOOD, bevel=0.0)
