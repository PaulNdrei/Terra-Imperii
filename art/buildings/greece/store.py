"""The store: jars as tall as a person stand in the ground of a yard, and a dry hall behind them holds the grain."""

from shared import columns, goods, palette as g, roofs, site, walls

X, Y0, HALL, Y1 = 5.0, -4.7, 0.2, 4.8  # the street, the front of the hall, and the back
H, LOW, F = 3.0, 1.0, 0.12
GATE = (-0.9, 1.9)
RISE = 1.0
SIZE, SUNK = 1.65, 0.3
JARS = [(3.92, -3.62), (2.72, -2.91), (3.92, -2.2), (2.72, -1.49), (3.92, -0.78)]  # as near as their bellies allow


def build(m):
    b = m.body
    _hall(b)
    _yard(b)
    _roof(m.roof)
    _goods(m.interior)
    m.marker("Door", 0.5, Y0 - 1.1, 0)
    m.work((1.65, -2.6, 0.04, 90), (0.0, 1.5, F, 180))
    m.marker("Store", 0, 3.0, F)
    _site(m.stages)
    # The jars belong on the left, where the first camera of the game looks.
    m.mirror()


def _hall(b):
    ring = walls.rectangle(-X, HALL, X, Y1)
    w = walls.window
    gate = walls.door(X, 2.1, 2.5, F, leaves=2, color=g.WOOD, step=False, open=80)
    vents = [w(1.5, 0.45, 0.6, 1.95), w(3.3, 0.45, 0.6, 1.95)]
    walls.run(b, ring, H, [[w(2.0, z=2.0), gate, w(8.0, z=2.0)], vents, [w(2.0, z=2.0), w(5.0, z=2.0), w(8.0, z=2.0)], vents], closed=True)
    walls.worn(b, ring[3], ring[0], 2.5, 0.95, rows=4)
    walls.worn(b, ring[0], ring[1], 3.0, 1.1)
    with b.indoors():
        site.floor(b, -X + 0.3, HALL + 0.3, X - 0.3, Y1 - 0.3, F, size=1.8)
    b.box(0, HALL - 0.3, 0, 2.9, 0.7, F - 0.012, g.LIMESTONE, bevel=0.03)


def _yard(b):
    """The wall of the yard is low, so the street sees the jars."""
    left, right = [(-X, HALL), (-X, Y0), (GATE[0], Y0)], [(GATE[1], Y0), (X, Y0), (X, HALL)]
    for line in (left, right):
        walls.run(b, line, LOW, [], inside=walls.COURT, cap=(False, True) if line is left else (True, False))
    walls.coping(b, [(-X, HALL), (-X, Y0 + 0.44)], LOW)
    walls.coping(b, [(-X - 0.05, Y0), (GATE[0] - 0.2, Y0)], LOW)
    walls.coping(b, [(GATE[1] + 0.2, Y0), (X + 0.05, Y0)], LOW)
    walls.coping(b, [(X, Y0 + 0.44), (X, HALL)], LOW)
    for x in GATE:
        b.box(x, Y0 + 0.18, 0, 0.5, 0.56, 2.0, g.LIMESTONE, bevel=0.03)
        b.box(x, Y0 + 0.18, 2.0, 0.64, 0.7, 0.13, g.LIMESTONE, bevel=0.0, bottom=True)
        goods.vase(b, x, Y0 + 0.18, 2.13, 0.5)
    site.earth(b, [(-1.6, Y0 + 0.5), (-1.8, Y0 - 1.0), (0.5, Y0 - 1.6), (2.8, Y0 - 1.0), (2.6, Y0 + 0.5)])
    with b.indoors():
        site.cobbles(b, -X + 0.3, Y0 + 0.2, X - 0.3, HALL - 0.02, 0.04, 0.95)
        for n, (x, y) in enumerate(JARS):
            b.lathe(x, y, 0.045, [(0.68, 0), (0.63, 0.05)], g.EARTH[1], sides=10, smooth=False)
            goods.pithos(b, x, y, 0.08, SIZE * (1 - 0.04 * (n % 2)), sunk=SUNK, lid=n not in (1, 2), fill=g.OIL)
    # A ladle and a jug wait beside the open jar.
    goods.vase(b, 1.95, -0.6, 0.04, 0.62, "jug")
    # A block of stone with hollows: the city tests here if a measure is honest.
    b.box(-2.9, -0.8, 0, 1.9, 0.75, 0.72, g.LIMESTONE, bevel=0.03)
    for k, r in enumerate((0.26, 0.2, 0.14)):
        x = -3.45 + k * 0.56
        b.lathe(x, -0.75, 0.72, [(r + 0.05, 0), (r + 0.04, 0.03), (r, 0.03), (r * 0.8, 0.005)], g.MARBLE[0], sides=9, smooth=False, top=False)
        goods.disc(b, x, -0.75, 0.732, r * 0.85, g.GRAIN[k] if k < 2 else g.SOOT, 9)
    for k in range(5):
        goods.jar(b, -4.35, -4.0 + k * 0.48, 0.04, 0.95, turn=90)
    goods.sack(b, -3.4, -4.0, 0.04, 0.7, fill=g.GRAIN[0])
    goods.sack(b, -2.75, -4.05, 0.04, 0.62)
    goods.basket(b, -2.0, -4.0, 0.04, 0.62)


def _roof(r):
    roofs.gable(r, -X, HALL, X, Y1, H, RISE, eave=0.4, side=0.3, tile=(0.7, 1.0))


def _goods(i):
    # Two bins of boards with grain on the left, and wine on the right. The middle stays free for the goods of the game.
    for k, y in enumerate((1.45, 3.35)):
        for s in (-1, 1):
            i.box(-3.85, y + s * 0.82, F, 1.5, 0.1, 1.0, g.WOOD, bevel=0.0)
        for n in range(3):
            i.box(-3.12, y, F + n * 0.3, 0.09, 1.56, 0.28, g.PALE_WOOD, bevel=0.0, bottom=True)
        i.loft([[(-4.62, y - 0.78, F + h), (-3.17, y - 0.78, F + h * 0.8), (-3.17, y + 0.78, F + h * 0.8), (-4.62, y + 0.78, F + h)] for h in (0.0, 0.85)], g.GRAIN[k], smooth=False)
        i.lathe(-3.95, y, F + 0.72, [(0.66, 0), (0.4, 0.2), (0.08, 0.32)], g.GRAIN[k], sides=9, wobble=0.05)
    i.box(3.9, 2.6, F, 0.16, 3.6, 0.32, g.WOOD, bevel=0.0)
    for k in range(7):
        for row in range(2):
            goods.jar(i, 4.38 - row * 0.86, 1.1 + k * 0.5, F, 0.98, turn=90)
    goods.shelf(i, 1.6, 4.25, F, w=1.7, h=1.5, rows=3, goods=lambda p, x, y, z, n: goods.vase(p, x, y, z, 0.3, "oil" if n % 2 else "jug"), step=0.45)
    goods.table(i, -1.5, 4.0, F, 1.0, 0.55, 0.7)
    i.box(-1.5, 4.0, F + 0.7, 0.4, 0.28, 0.03, g.CREAM, bevel=0.0)
    goods.stool(i, -1.5, 3.3, F)
    for x in (-2.4, 2.4):
        columns.post(i, x, 2.5, F, H - F - 0.02, 0.17)


def _site(parts):
    one, two, three = parts
    hall = walls.rectangle(-X, HALL, X, Y1)
    sides = list(zip(hall, hall[1:] + hall[:1]))
    yard = [((-X, HALL), (-X, Y0)), ((-X, Y0), (GATE[0], Y0)), ((GATE[1], Y0), (X, Y0)), ((X, Y0), (X, HALL))]
    door = [(0, X - 1.05, X + 1.05)]
    site.marked(one, -X, Y0, X, Y1)
    site.stones(one, sides + yard, door)
    for part, share in ((two, 0.5), (three, 1.0)):
        site.earth(part, [(-X - 0.3, Y0 - 0.4), (X + 0.3, Y0 - 0.4), (X + 0.3, Y1 + 0.3), (-X - 0.3, Y1 + 0.3)], 0.03, soft=0)
        site.walls(part, sides, H, share, door)
        site.walls(part, yard, LOW, share)
        for n, (x, y) in enumerate(JARS):
            if part is two:
                # Pits for the jars, and the first jar on its side.
                part.lathe(x, y, 0.03, [(0.66, 0), (0.6, 0.12), (0.5, 0.12), (0.46, 0.02)], g.EARTH[2], sides=9, smooth=False)
            else:
                goods.pithos(part, x, y, 0.03, SIZE, sunk=SUNK, lid=False, bands=False)
    with two.placed(-1.5, -2.6, 0.55, turn=30, tilt=90):
        goods.pithos(two, 0, 0, -0.7, 1.4, lid=False)
    site.scaffold(two, (X, Y1), (-X, Y1), H * 0.5)
    middle = (HALL + Y1) / 2
    for s, y in ((1, HALL), (-1, Y1)):
        plane = roofs.Pitch((0, y), 90 * s, RISE / (middle - HALL), H + 0.1)
        site.rafters(three, plane, [(-X - 0.2, y - s * 0.3), (X + 0.2, y - s * 0.3), (X + 0.2, middle), (-X - 0.2, middle)][::s])
    for k in range(4):
        x = -X + 0.3 + (2 * X - 0.6) * k / 3
        three.box(x, middle, H, 0.16, Y1 - HALL, 0.17, g.WOOD, bevel=0.0, bottom=True)
        three.box(x, middle, H + 0.15, 0.14, 0.14, RISE - 0.1, g.WOOD, bevel=0.0)
