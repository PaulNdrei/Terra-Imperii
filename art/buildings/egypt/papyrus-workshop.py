"""The workshop of papyrus: green stalks from the pool become strips, sheets that dry in the sun, and rolls."""

from shared import columns, goods, ground, palette as e, plants, roofs, walls
from shared.outline import cornice, surface

X0, X1, Y0, Y1 = -5.8, 1.6, -0.6, 4.4
H, F = 2.75, 0.14
T = walls.THICK
HALL = walls.rectangle(X0, Y0, X1, Y1)
FRESH = [e.rgb("C9CF86"), e.rgb("BFC77A")]  # a sheet that is still wet and green
OPEN = (3.7, 5.7)  # the middle and the width of the open front
POOL = (3.95, 1.6, 3.3, 5.0)  # the middle and the size


def build(m):
    b = m.body
    skirt = [(0.5, e.GREEN), (0.62, e.LIME), (9, e.MUD_PALE)]
    holes = [[walls.gap(OPEN[0], OPEN[1], 2.25, F)], [walls.window(1.5), walls.window(3.5)], [walls.window(u) for u in (1.6, 3.7, 5.8)], [walls.window(1.5), walls.window(3.5)]]
    walls.enclosure(b, HALL, H, holes, skirt, [(0.9, e.MUD_PALE), (0.99, e.GREEN), (9, e.LIME)], step=1.3)
    walls.worn(b, HALL[3], HALL[0], 2.5, 0.9, rows=5, wide=3)
    with b.indoors():
        surface(b, HALL, F, e.FLOOR, inset=0.05)
    b.box((X0 + X1) / 2, Y0 - 0.2, 0, OPEN[1] + 0.7, 0.55, F, e.LIMESTONE, bevel=0.03)
    # Two columns stand in the open front and carry the beam.
    for x in (-3.05, -1.15):
        columns.papyrus(b, x, Y0 + 0.24, F, 2.27, 0.19, sides=12)
    with b.along(HALL[0], HALL[1]):
        b.box(OPEN[0], 0.21, 2.34, OPEN[1] + 0.3, 0.2, 0.12, e.WOOD, bevel=0.0, bottom=True)
        columns.text(b, 0.95, 6.45, 2.45, 0.24, first=1, y=0.17)
    _yard(b)
    _pool(b)
    _roof(m.roof)
    _hall(m.interior)
    m.marker("Door", -1.0, -4.3, 0)
    m.work((-4.0, -2.05, 0.03, 180), (-2.1, 1.35, F, 180), (0.35, -2.1, 0.03, 90), (0.1, 2.5, F, 180))
    m.marker("Store", -4.2, 2.1, F)
    _site(m.stages)


def _bundle(part, x, y, z, turn=0.0, length=1.9, heads=True):
    """Fresh stalks, tied together."""
    with part.placed(x, y, z, turn=turn):
        for k, (dy, dz) in enumerate(((-0.11, 0.1), (0.11, 0.1), (0.0, 0.26))):
            part.rod((-length / 2, dy, dz), (length / 2, dy, dz), 0.105, e.PAPYRUS, sides=6, end_color=e.REED[2])
            if heads:
                part.lump(length / 2 + 0.12, dy * 1.4, dz - 0.08, (0.34, 0.24, 0.24), e.PAPYRUS, sides=6, small=True)
        for dx in (-0.45, 0.4):
            part.box(dx, 0, 0, 0.07, 0.48, 0.4, e.REED, bevel=0.0, taper=0.7)


def _yard(b):
    ground.yard(b, [(-5.9, Y0), (-6.0, -3.6), (-3.0, -4.3), (2.0, -4.3), (5.4, -3.5), (5.5, -0.8), (1.6, Y0)], 0.03)
    # Sheets dry in the sun on boards that lean on trestles.
    for k, (x, y, turn) in enumerate(((2.1, -2.0, -8), (3.45, -2.35, 4), (4.8, -2.1, 9))):
        with b.placed(x, y, 0, turn=turn):
            for side in (-0.45, 0.45):
                b.beam((side, 0.45, 0), (side, 0.25, 1.15), 0.06, 0.06, e.PALM_WOOD)
                b.beam((side, -0.55, 0), (side, 0.32, 1.2), 0.07, 0.07, e.PALM_WOOD)
        with b.placed(x, y - 0.5, 0.1, turn=turn, tilt=54):
            b.box(0, 0.68, 0.0, 1.2, 1.3, 0.05, e.WOOD, bevel=0.0, bottom=True)
            for i in range(2):
                for j in range(2):
                    sheet(b, -0.29 + i * 0.58, 0.36 + j * 0.62, 0.05, 0.5, 0.54, e.SCROLL if (i + j + k) % 3 else FRESH)
    # The man who cuts: he takes off the green skin and slices the white heart.
    goods.table(b, -4.0, -2.85, 0.03, 1.5, 0.65, 0.42)
    for k in range(4):
        b.box(-4.45 + k * 0.17, -2.85, 0.45, 0.1, 0.5, 0.025, e.LINEN[0] if k % 2 else e.PAPYRUS[1], bevel=0.0)
    b.box(-3.55, -2.95, 0.45, 0.3, 0.05, 0.03, e.DARK_STONE, bevel=0.0)
    _bundle(b, -5.0, -1.45, 0.03, turn=80, length=1.6)
    _bundle(b, -2.35, -3.2, 0.03, turn=16)
    _bundle(b, 0.4, -3.35, 0.03, turn=-12)
    # A pot of water, where the strips become soft.
    b.lathe(-2.75, -2.0, 0.03, [(0.3, 0), (0.42, 0.3), (0.45, 0.42), (0.37, 0.42)], e.CLAY[1], sides=10, top=False)
    b.lathe(-2.75, -2.0, 0.36, [(0.38, 0), (0.1, 0.004)], e.WATER, sides=10)
    goods.jar(b, -5.55, Y0 - 0.4, 0.03, 0.85, painted=True)


def sheet(part, x, y, z, w, d, color=e.SCROLL):
    """A sheet: strips across strips, so its edge is uneven."""
    count = 4
    for i in range(count):
        part.box(x + (i - (count - 1) / 2) * w / count, y + part.rng.uniform(-0.015, 0.015), z, w / count - 0.004, d, 0.018, color, bevel=0.0)


def _pool(b):
    """The pool where the papyrus grows behind the house."""
    x, y, w, d = POOL
    b.face([(x - w / 2, y - d / 2, 0.13), (x + w / 2, y - d / 2, 0.13), (x + w / 2, y + d / 2, 0.13), (x - w / 2, y + d / 2, 0.13)], b.pick(e.WATER, 0.02))
    for side in (-1, 1):
        b.box(x + side * w / 2, y, 0, 0.42, d + 0.42, 0.26, [e.MUD_DARK, e.SILT], bevel=0.07)
        b.box(x, y + side * d / 2, 0, w, 0.4, 0.25, e.MUD_DARK, bevel=0.07)
    r = b.rng
    for k, (dx, dy) in enumerate(((-0.95, 1.7), (0.1, 1.85), (1.05, 1.55), (-0.45, 0.8), (0.75, 0.6), (1.1, -0.35), (-1.05, -0.1))):
        plants.papyrus(b, x + dx, y + dy, 0.1, r.uniform(1.8, 2.4), stalks=6, spread=0.36)
    plants.lotus(b, x - 0.55, y - 1.55, 0.13, 0.34)
    plants.lotus(b, x + 0.75, y - 1.4, 0.13, 0.28)


def _roof(r):
    roofs.flat_roof(r, HALL, H, color=e.MUD_PALE, parapet=0.02)
    cornice(r, HALL, H + 0.2, 0.3, 0.17, inset=0.24, colors=[e.GREEN, e.WHITE, e.BLUE, e.WHITE], step=0.42, floor=e.ROOF, sunk=0.3)
    z = H + 0.37
    for k in range(3):
        x = -4.6 + k * 1.5
        goods.rug(r, x, 1.2, z, 1.25, 1.7, border=e.MAT[2])
        for i in range(4):
            sheet(r, x - 0.29 + (i % 2) * 0.58, 0.8 + (i // 2) * 0.75, z + 0.03, 0.48, 0.62)
    roofs.wind_catcher(r, 0.35, 3.0, z, size=0.95)
    goods.jar(r, -5.0, 3.5, z, 0.7)


def _hall(i):
    # A long table, where the strips lie across each other and the mallet joins them.
    goods.table(i, -2.1, 0.62, F, 2.1, 0.8, 0.62)
    for x in (-2.75, -2.05):
        sheet(i, x, 0.62, F + 0.62, 0.56, 0.6)
    i.rod((-1.45, 0.45, F + 0.69), (-1.45, 0.72, F + 0.69), 0.07, e.WOOD, sides=7)
    i.rod((-1.45, 0.72, F + 0.69), (-1.45, 0.98, F + 0.69), 0.03, e.PALM_WOOD, sides=5)
    # Flat stones press the wet sheets.
    for k, x in enumerate((-5.0, -4.2)):
        i.box(x, 3.4, F, 0.7, 0.7, 0.3, e.LIMESTONE, bevel=0.03)
        for n in range(3):
            i.box(x, 3.4, F + 0.3 + n * 0.035, 0.6, 0.6, 0.03, e.SCROLL, bevel=0.0)
        i.box(x, 3.4, F + 0.405, 0.64, 0.62, 0.2 + k * 0.08, e.DARK_STONE, bevel=0.03)
    goods.shelf(i, -2.2, 3.76, F, w=2.3, h=1.75, rows=4, goods=lambda p, x, y, z, n: goods.scroll(p, x, y, z, 0.26, 0.06, turn=90))
    # The scribe tests the new rolls.
    goods.rug(i, 0.15, 2.6, F, 1.3, 1.2, border=e.GREEN)
    goods.table(i, 0.1, 1.9, F, 0.9, 0.42, 0.36)
    goods.scroll(i, -0.05, 1.9, F + 0.36, 0.45, turn=5)
    goods.bowl(i, 0.38, 1.9, F + 0.36, 0.14, fill=e.RED)
    goods.chest(i, 0.35, 3.65, F, 0.9, paint=e.GREEN)
    for k in range(3):
        goods.jar(i, -5.05, 0.6 + k * 0.5, F, 0.75, painted=k == 1)
    goods.basket(i, 0.7, 0.45, F, 0.55, fill=[e.SCROLL[0], e.LINEN[0]])


def _site(parts):
    one, two, three = parts
    x, y, w, d = POOL
    ground.marked(one, X0, -3.6, x + w / 2, Y1)
    one.lathe(x, y, 0.02, [(1.7, 0), (1.55, 0.18), (1.25, 0.18), (1.15, 0.0)], e.SILT, sides=12, smooth=False, top=False)
    door = [(0, OPEN[0] - OPEN[1] / 2, OPEN[0] + OPEN[1] / 2)]
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, [(X0 - 0.4, -4.0), (x + w / 2 + 0.4, -4.0), (x + w / 2 + 0.4, Y1 + 0.4), (X0 - 0.4, Y1 + 0.4)], 0.03)
        ground.brick_walls(part, HALL, H, share, door)
        for side in (-1, 1):
            part.box(x + side * w / 2, y, 0, 0.42, d + 0.42, 0.25, e.WET_BRICKS, bevel=0.0)
            part.box(x, y + side * d / 2, 0, w, 0.4, 0.24, e.WET_BRICKS, bevel=0.0)
        for px in (-3.05, -1.15):
            part.lathe(px, Y0 + 0.24, 0.03, [(0.29, 0), (0.29, 0.12), (0.17, 0.14), (0.18, 0.9 if part is two else H - 0.1)], e.LIMESTONE, sides=8, smooth=False)
    three.face([(x - w / 2, y - d / 2, 0.12), (x + w / 2, y - d / 2, 0.12), (x + w / 2, y + d / 2, 0.12), (x - w / 2, y + d / 2, 0.12)], e.WATER)
    ground.heaps(two, -2.5, 2.0)
    ground.ladder(two, (0.3, 2.2, 0.03), (0.3, 3.9, 1.9))
    three.beam((X0 + 0.3, Y0 + 0.24, H - 0.06), (X1 - 0.3, Y0 + 0.24, H - 0.06), 0.3, 0.16, e.WOOD)
    ground.beams(three, HALL, H, way="y")
