"""The olive press: a mill of two round stones in the yard, and a long beam with heavy stones that presses the oil."""

from shared import columns, goods, palette as g, plants, roofs, site, walls

X, Y0, Y1 = 5.4, -4.3, 4.3
OPEN = -0.1  # the front of the hall, where only posts stand
H, LOW, F = 2.75, 1.15, 0.12
PITCH = 0.27
BED = (-1.75, 2.35)
MILL = (-2.7, -2.35)


def build(m):
    b = m.body
    _shell(b)
    _mill(b)
    _yard(b)
    # The open front shows the press, so it stays when the game hides Interior.
    with b.indoors():
        _press(b)
    roofs.pent(m.roof, -X, OPEN, X, Y1, H, PITCH, eave=0.45, tile=(0.7, 1.05))
    _goods(m.interior)
    m.marker("Door", 1.1, Y0 - 1.0, 0)
    m.work((-1.2, -2.35, 0.05, 90), (1.75, 1.35, F, 180), (3.55, 2.35, F, -90))
    m.marker("Store", 3.3, 0.8, F)
    _site(m.stages)


def _shell(b):
    w = walls.window
    line = [(X, OPEN), (X, Y1), (-X, Y1), (-X, OPEN)]
    walls.run(b, line, H, [[w(2.4)], [w(2.0), w(5.4), w(8.8)], [w(2.0)]])
    walls.worn(b, line[2], line[3], 3.2, 0.95)
    for x in (-2.75, 0.45, 3.0):
        columns.post(b, x, OPEN + 0.12, F, H - F - 0.2, 0.2)
    b.box(0, OPEN + 0.12, H - 0.21, 2 * X - 0.7, 0.22, 0.22, g.WOOD, bevel=0.0, bottom=True)
    b.box(0, (OPEN + Y1) / 2 - 0.15, 0, 2 * X - 0.66, Y1 - OPEN - 0.05, F, g.EARTH[1], bevel=0.0)
    yard = [(-X, OPEN), (-X, Y0), (0.05, Y0)]
    walls.run(b, yard, LOW, [], inside=walls.COURT, cap=(False, True))
    walls.coping(b, [(-X, OPEN), (-X, Y0 + 0.44)], LOW)
    walls.coping(b, [(-X - 0.05, Y0), (0.07, Y0)], LOW)
    walls.run(b, [(X, Y0 + 1.4), (X, OPEN)], LOW, [], inside=walls.COURT, cap=(True, False))
    walls.coping(b, [(X, Y0 + 1.38), (X, OPEN)], LOW)


def _mill(b):
    """A bowl of lava with two half round stones on a bar. A worker walks around it and pushes."""
    x, y = MILL
    b.lathe(x, y, 0.04, [(0.98, 0), (0.98, 0.2)], g.LIMESTONE, sides=12, smooth=False)
    b.lathe(x, y, 0.24, [(0.5, 0), (0.78, 0.18), (0.84, 0.46), (0.72, 0.46), (0.6, 0.2)], g.LAVA, sides=14, smooth=False)
    b.lathe(x, y, 0.4, [(0.66, 0), (0.2, 0.05)], g.OLIVES[0], sides=12)
    b.lathe(x, y, 0.42, [(0.17, 0), (0.15, 0.56)], g.LAVA, sides=8, smooth=False)
    b.box(x, y, 0.95, 0.16, 0.16, 0.42, g.WOOD, bevel=0.0)
    with b.placed(x, y, 0, turn=14):
        b.rod((-1.0, 0, 1.0), (1.75, 0, 1.0), 0.055, g.PALE_WOOD, sides=6)
        for s in (-1, 1):
            # Each stone is flat on the inside and round on the outside.
            with b.placed(s * 0.24, 0, 0.85, roll=90 * s):
                b.lathe(0, 0, 0, [(0.36, 0), (0.34, 0.12), (0.22, 0.24), (0.08, 0.28)], g.LAVA, sides=12, bottom=True)


def _press(b):
    """The beam sits in the wall on the left. Bags with crushed olives lie under it, and stones hang from its other end."""
    x, y = BED
    # The bed of stone with a channel and a lip, and the jar in the ground that takes the oil.
    b.box(x, y, F, 1.7, 1.5, 0.42, g.LIMESTONE, bevel=0.03)
    b.lathe(x, y, F + 0.42, [(0.64, 0), (0.64, 0.05), (0.54, 0.05), (0.52, 0.01)], g.LIMESTONE[2], sides=14, smooth=False)
    b.box(x, y - 0.85, F + 0.3, 0.26, 0.36, 0.1, g.LIMESTONE, bevel=0.0, bottom=True)
    b.box(x, y - 0.86, F + 0.4, 0.12, 0.38, 0.012, g.OIL, bevel=0.0)
    goods.pithos(b, x, y - 1.22, F, 0.85, sunk=0.55, lid=False, fill=g.OIL, bands=False)
    for k in range(5):
        b.lathe(x, y, F + 0.45 + k * 0.13, [(0.4, 0), (0.44, 0.06), (0.4, 0.125)], g.STRAW[k % 3], sides=11, wobble=0.02)
    b.box(x, y, F + 1.1, 0.8, 0.6, 0.12, g.PALE_WOOD, bevel=0.0, bottom=True)
    a, e = (-X + 0.2, y, 1.42), (2.5, y, 1.32)
    b.beam(a, e, 0.3, 0.32, g.WOOD, bevel=0.05)
    # Two strong posts hold the end in the wall.
    for s in (-1, 1):
        b.box(-X + 0.62, y + s * 0.28, F, 0.24, 0.22, 1.95, g.DARK_WOOD, bevel=0.0)
    b.box(-X + 0.62, y, 1.98, 0.3, 0.9, 0.2, g.DARK_WOOD, bevel=0.0, bottom=True)
    for k, px in enumerate((1.3, 1.95)):
        b.beam((px, y, 0.85), (px, y, 1.6), 0.06, 0.42, g.STRAW[1], up=(0, 1, 0), ends=False)
        with b.placed(px, y, F + 0.2, turn=4 * k):
            b.box(0, 0, 0, 0.52, 0.56, 0.62, g.LIMESTONE[2 * k], bevel=0.06, bottom=True, taper=0.82)
    for px in (2.45,):
        b.beam((px, y, 0.75), (px, y, 1.4), 0.035, 0.035, g.STRAW[1], up=(0, 1, 0), ends=False)


def _yard(b):
    site.earth(b, [(-X + 0.05, OPEN + 0.9), (-X + 0.05, Y0 + 0.02), (-0.5, Y0 - 0.2), (0.2, Y0 - 1.2), (2.2, Y0 - 1.4), (X - 0.4, Y0 + 0.6), (X - 0.3, OPEN + 0.1)], 0.03, rings=2)
    plants.olive(b, 3.7, -2.6, 0.02, 1.35, seed=9)
    for x, y, size, fill in ((-0.35, -3.55, 0.75, g.OLIVES), (-4.65, -1.0, 0.7, g.OLIVES), (-4.5, -3.6, 0.7, g.OLIVES[1:2]), (0.95, -0.75, 0.62, g.OLIVES)):
        goods.basket(b, x, y, 0.035, size, fill=fill, count=6)
    for k in range(4):
        goods.jar(b, 4.82, -0.75 - k * 0.42, 0.03, 0.9, turn=90)


def _goods(i):
    # Settling basins: the oil swims on the water, and somebody takes it with a ladle.
    for k in range(2):
        goods.pithos(i, 4.4, 1.95 + k * 1.1, F, 1.05, lid=False, fill=g.OIL if k else g.WATER)
    goods.pithos(i, 4.4, 0.8, F, 1.2)
    goods.shelf(i, 1.6, 3.76, F, w=2.4, h=1.55, rows=3, goods=lambda p, x, y, z, n: goods.vase(p, x, y, z, 0.32, "oil" if n % 3 else "jug"), step=0.42)
    for k in range(4):
        i.lathe(-4.4, 0.75, F + k * 0.09, [(0.4, 0), (0.42, 0.04), (0.38, 0.085)], g.STRAW[k % 3], sides=10, wobble=0.03)
    goods.vase(i, -3.55, 0.75, F, 0.6, "jug")
    goods.basket(i, -4.4, 3.5, F, 0.7, count=6)
    for k in range(3):
        goods.jar(i, 3.08 + k * 0.46, 3.7, F, 0.95)
    i.beam((-3.3, 3.8, F), (-3.2, 3.88, F + 1.6), 0.05, 0.05, g.PALE_WOOD, up=(0, 1, 0))
    i.box(-3.3, 3.78, F, 0.32, 0.05, 0.3, g.PALE_WOOD, bevel=0.0)


def _site(parts):
    one, two, three = parts
    lines = [((X, OPEN), (X, Y1)), ((X, Y1), (-X, Y1)), ((-X, Y1), (-X, OPEN))]
    low = [((-X, OPEN), (-X, Y0)), ((-X, Y0), (0.05, Y0)), ((X, Y0 + 1.4), (X, OPEN))]
    site.marked(one, -X, Y0, X, Y1)
    site.stones(one, lines + low)
    for part, share in ((two, 0.5), (three, 1.0)):
        site.earth(part, [(-X - 0.3, Y0 - 0.4), (X + 0.3, Y0 - 0.4), (X + 0.3, Y1 + 0.3), (-X - 0.3, Y1 + 0.3)], 0.03, soft=0)
        site.walls(part, lines, H, share)
        site.walls(part, low, LOW, share)
        part.box(*BED, 0.03, 1.7, 1.5, 0.5, g.LIMESTONE, bevel=0.0)
        part.lathe(*MILL, 0.03, [(0.98, 0), (0.98, 0.2)], g.LIMESTONE, sides=12, smooth=False)
    site.scaffold(two, (X, Y1), (-X, Y1), H * 0.5)
    site.bricks(two, 2.8, 1.8)
    two.beam((-1.5, -1.0, 0.2), (3.4, -1.6, 0.2), 0.3, 0.32, g.WOOD, bevel=0.05)
    for x in (-2.75, 0.45, 3.0):
        columns.post(three, x, OPEN + 0.12, 0.03, H - 0.23, 0.2)
    three.box(0, OPEN + 0.12, H - 0.21, 2 * X - 0.7, 0.22, 0.22, g.WOOD, bevel=0.0, bottom=True)
    plane = roofs.Pitch((-X, OPEN), 90, PITCH, H + 0.1)
    site.rafters(three, plane, [(-X - 0.2, OPEN - 0.4), (X + 0.2, OPEN - 0.4), (X + 0.2, Y1 + 0.2), (-X - 0.2, Y1 + 0.2)], battens=3, wall=H)
