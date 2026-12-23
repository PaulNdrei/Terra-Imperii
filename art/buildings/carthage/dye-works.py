"""The purple works: snails from the shore, a stone to crush them, warm vats with lids, and cloth that dries high in the wind."""

from shared import goods, ground, palette as p, roofs, signs, walls
from shared.line import basin, fence

X, Y0, YM, Y1, H = 5.2, -4.4, 0.7, 4.6, 2.9
F = 0.1
HALL = walls.rectangle(-X, YM, X, Y1)
VATS = [(-3.45, p.PURPLES[2]), (-1.15, p.PURPLES[0]), (1.15, p.PURPLES[1]), (3.45, p.PURPLES[3])]
TOP = H + roofs.UP


def build(m):
    b = m.body
    front = [walls.gap(u, 2.0, 2.35, F) for u in (1.75, 4.05, 6.35, 8.65)]
    walls.enclosure(b, HALL, H, [front, [walls.window(2.0)], [walls.window(u) for u in (2.0, 5.2, 8.4)], [walls.window(2.0)]], step=1.7, foot=1.5)
    for u in (2.9, 5.2, 7.5):
        walls.post(b, HALL[0], HALL[1], u, 2.4, wide=0.34)
    for i, u in ((1, 3.0), (2, 3.6), (2, 6.8), (3, 0.9)):
        walls.post(b, HALL[i], HALL[(i + 1) % 4], u, H - 0.35)
    fence(b, [(X - 0.18, YM + 0.05), (X - 0.18, Y0 + 0.2), (1.1, Y0 + 0.2)], 1.05, foot=p.SANDSTONE[1])
    fence(b, [(-1.1, Y0 + 0.2), (-X + 0.18, Y0 + 0.2), (-X + 0.18, YM + 0.05)], 1.05, foot=p.SANDSTONE[1])
    with b.indoors():
        ground.red_floor(b, -X + 0.3, YM + 0.02, X - 0.3, Y1 - 0.3, F, size=1.8, chips=0.65)
        for x, tone in VATS:
            _vat(b, x, 3.1, tone)
    _yard(m)
    _roof(m.roof)
    _hall(m.interior)
    m.marker("Door", 0, Y0 - 1.0, 0)
    m.work((-2.75, -2.15, 0.03, 90), (-1.15, 1.75, F, 180), (3.45, 1.75, F, 180), (2.75, -1.2, 0.03, 180))
    m.marker("Store", 0.0, 1.4, F)
    _site(m.stages)


def _vat(part, x, y, tone):
    """A deep vat in a bench of clay, with a small fire under it that keeps it warm for many days."""
    part.box(x, y, F, 1.85, 1.5, 0.62, p.MUDBRICK, bevel=0.05)
    part.box(x, y - 0.74, F + 0.02, 0.42, 0.08, 0.32, p.SOOT, bevel=0.0)
    part.box(x, y - 0.8, F + 0.02, 0.28, 0.04, 0.1, p.EMBER, bevel=0.0)
    part.lathe(x, y, F + 0.6, [(0.66, 0), (0.7, 0.18), (0.64, 0.24), (0.56, 0.22), (0.55, 0.06)], p.CLAY[1], sides=12, top=False)
    part.lathe(x, y, F + 0.6, [(0.57, 0.12), (0.18, 0.135)], tone, sides=12)


def _yard(m):
    b = m.body
    ground.yard(b, [(-X + 0.3, Y0 + 0.3), (X - 0.3, Y0 + 0.3), (X - 0.3, YM + 0.1), (-X + 0.3, YM + 0.1)], 0.03, soft=0)
    ground.yard(b, [(-1.8, Y0 + 0.2), (-2.0, Y0 - 1.0), (0, Y0 - 1.4), (2.0, Y0 - 1.0), (1.8, Y0 + 0.2)], 0.025, soft=1)
    # The snails arrive in baskets. A worker breaks them on the stone, and the shells go on the heap.
    goods.shells(b, -4.15, -0.75, 0.03, (1.7, 2.1, 0.95), count=26)
    goods.shells(b, -5.62, -3.4, 0.0, (0.95, 1.7, 0.5), count=12)
    b.box(-1.75, -2.15, 0.03, 0.95, 0.75, 0.42, p.SANDSTONE, bevel=0.05)
    b.lathe(-1.75, -2.15, 0.45, [(0.3, 0), (0.28, 0.02)], p.PURPLES[1], sides=9)
    b.lump(-1.68, -2.05, 0.46, (0.24, 0.2, 0.17), p.RUBBLE[1], sides=6, small=True)
    for k in range(4):
        goods.shell(b, -2.0 + k * 0.17, -2.35 + (k % 2) * 0.08, 0.455, 0.17)
    goods.basket(b, -2.95, -3.4, 0.03, 0.62, fill=p.SHELL)
    goods.basket(b, -2.15, -3.55, 0.03, 0.55, fill=p.SHELL)
    # Clean water on the right, to wash the cloth.
    basin(b, 4.15, -3.0, 0.03, 1.7, 1.0, 0.5, turn=90, level=0.14)
    basin(b, 2.75, -2.35, 0.03, 1.3, 0.9, 0.5, level=0.12, fill=p.PURPLES[3])
    goods.pot(b, 3.4, -3.75, 0.03, 0.45, color=p.CLAY)
    # Long cloths hang from high poles. The town sees them from far.
    for x in (-0.55, 1.65, 4.35):
        b.rod((x, -0.55, 0), (x, -0.55, 3.55), 0.065, p.CEDAR, sides=6)
    b.rod((-0.8, -0.55, 3.5), (4.6, -0.55, 3.5), 0.045, p.PALE_WOOD, sides=6)
    for k, (x0, x1, tone) in enumerate(((-0.4, 0.5, p.PURPLES[0]), (0.65, 1.5, p.PURPLES[3]), (1.85, 2.9, p.PURPLES[2]), (3.1, 4.2, p.PURPLES[1]))):
        roofs.curtain(b, x0, x1, -0.55, 3.5, 2.15 + 0.2 * (k % 2), tone, folds=4)


def _roof(r):
    roofs.terrace(r, HALL, H, 0.45, size=2.0, beams=0)
    z = TOP
    # A second line of cloth dries on the roof, and wool lies in the sun.
    for y in (1.7, 3.6):
        for x in (-4.4, -0.9):
            roofs.pole(r, x, y, z, 1.65, 0.045)
        r.rod((-4.55, y, z + 1.6), (-0.75, y, z + 1.6), 0.03, p.PALE_WOOD, sides=5)
    for k, tone in enumerate((p.PURPLES[1], p.LINEN[0], p.PURPLES[0])):
        roofs.curtain(r, -4.25 + k * 1.1, -3.3 + k * 1.1, 3.6, z + 1.6, 1.3, tone, folds=4)
    for k, tone in enumerate((p.PURPLES[2], p.PURPLES[3])):
        roofs.curtain(r, -3.9 + k * 1.4, -2.75 + k * 1.4, 1.7, z + 1.6, 1.2, tone, folds=4)
    goods.rug(r, 2.2, 2.6, z, 2.6, 2.0, turn=-3, color=p.LINEN[1], trim=p.PURPLE, inner=p.LINEN[0])
    # Hanks of wool dry flat after the vat.
    for y in (2.25, 3.0):
        goods.rolls(r, 2.2, y, z + 0.03, [p.PURPLES[0], p.PURPLES[1], p.PURPLES[2], p.PURPLES[3], p.PURPLES[1]], length=0.55, r=0.13)
    goods.jar(r, 4.7, 4.05, z, 0.9, tilt=-8)
    goods.jar(r, 4.25, 4.05, z, 0.95, tilt=-8)
    signs.disc(r, 0, YM - 0.03, TOP + 0.13, 0.24, p.PURPLE, 0.03, sides=12)


def _hall(i):
    # A lid of wood closes one vat, and a stick to stir leans in two others.
    i.lathe(1.15, 3.1, F + 0.84, [(0.72, 0), (0.72, 0.06)], p.CEDAR[2], sides=12, smooth=False, bottom=True)
    i.box(1.15, 3.1, F + 0.9, 0.95, 0.12, 0.07, p.DARK_CEDAR, bevel=0.0)
    i.beam((-3.85, 2.9, F + 0.72), (-3.3, 2.55, F + 1.7), 0.05, 0.05, p.PALE_WOOD)
    i.beam((3.2, 3.3, F + 0.72), (3.75, 2.75, F + 1.65), 0.05, 0.05, p.PALE_WOOD)
    for k, x in enumerate((-2.3, 0.0, 2.3)):
        goods.pot(i, x, 3.95, F, 0.5, color=p.CLAY, fill=p.PURPLES[k])
    goods.shelf(i, -4.65, 1.75, F, w=1.1, h=1.4, turn=90, goods=lambda q, x, y, z, n: goods.cloth(q, x, y, z, 0.3, 0.24, 2))
    goods.table(i, 0.0, 1.98, F, 0.85, 0.5)
    goods.cloth(i, -0.15, 1.98, F + 0.72, 0.36, 0.3, 3)
    goods.basket(i, 4.55, 1.4, F, 0.5, fill=p.LINEN)


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, Y0, X, Y1)
    holes = [(0, u - 1.0, u + 1.0) for u in (1.75, 4.05, 6.35, 8.65)]
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, [(-X - 0.4, Y0 - 0.4), (X + 0.4, Y0 - 0.4), (X + 0.4, Y1 + 0.4), (-X - 0.4, Y1 + 0.4)], 0.03)
        ground.post_walls(part, HALL, H, share, holes, bay=1.7)
        for x in (-2.3, 0.0, 2.3):
            part.box(x, YM + 0.18, 0, 0.3, 0.38, H * min(1, share * 1.4), p.SANDSTONE, bevel=0.0)
        tall = 0.45 if part is two else 0.95
        fence(part, [(X - 0.18, YM + 0.05), (X - 0.18, Y0 + 0.2), (1.1, Y0 + 0.2)], tall, color=p.RUBBLE[0])
        fence(part, [(-1.1, Y0 + 0.2), (-X + 0.18, Y0 + 0.2), (-X + 0.18, YM + 0.05)], tall, color=p.RUBBLE[0])
    ground.heaps(two, 0.6, -2.0)
    for x, _tone in VATS:
        three.box(x, 3.1, 0.03, 1.85, 1.5, 0.55, p.MUDBRICK, bevel=0.0)
        three.lathe(x, 3.1, 0.55, [(0.66, 0), (0.6, 0.12), (0.5, 0.12), (0.5, 0.04)], p.SOOT, sides=10, smooth=False)
    ground.beams(three, -X, YM, X, Y1, H)
    three.rod((1.0, -1.2, 0.1), (4.4, -1.2, 0.1), 0.07, p.CEDAR, sides=6)
