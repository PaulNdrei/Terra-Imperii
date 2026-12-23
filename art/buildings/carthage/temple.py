"""A temple: two free pillars at the gate, an open court with an altar and a tree, and the raised room of the holy stone."""

from shared import goods, ground, palette as p, plants, roofs, signs, walls
from shared.line import basin, fence, merlons, parapet

X, Y0, Y1 = 5.3, -8.2, 9.8
PORCH = (-8.0, -5.4)  # the front and the back of the gate house
HP = 3.9  # its height
BASE, HC = 1.25, 3.7  # the floor and the walls of the raised room
CELL = walls.rectangle(-3.1, 4.5, 3.1, 9.5)
F = 0.12


def build(m):
    b = m.body
    _gate(b)
    _court(b)
    _cell(b)
    _roof(m.roof)
    _holy(m.interior)
    m.marker("Door", 0, -10.6, 0)
    m.work((0, 6.35, BASE + 0.02, 180), (0, -2.6, F, 180), (-1.6, 6.0, BASE + 0.02, 180))
    m.marker("Store", 2.0, 5.7, BASE + 0.02)
    _site(m.stages)


def _gate(b, dressed=True):
    y0, y1 = PORCH
    for side in (-1, 1):
        room = walls.rectangle(*((-X, y0, -1.75, y1) if side < 0 else (1.75, y0, X, y1)))
        holes = [[], [walls.gap(1.75, 1.05, 2.05, F)] if side < 0 else [], [walls.window(1.8)], [walls.gap(0.85, 1.05, 2.05, F)] if side > 0 else []]
        walls.enclosure(b, room, HP, holes, step=1.7, foot=1.4)
        with b.indoors():
            ground.red_floor(b, room[0][0] + 0.3, y0 + 0.3, room[1][0] - 0.3, y1 - 0.3, F, chips=0.6)
        signs.tanit(b, side * 3.5, y0, 1.25, 1.4)
        with b.placed(side * 3.5, 0, 0):
            for x in (-0.95, 0.95):
                b.box(x, y0 + 0.01, 0.34, 0.24, 0.12, 3.2, p.SANDSTONE, bevel=0.0)
    ground.red_floor(b, -1.8, y0 - 0.1, 1.8, y1, F, chips=0.5)
    signs.floor_sign(b, 0, -7.0, F, 1.1)
    for x in (-1.2, 1.2):
        signs.column(b, x, y0 + 0.35, F, HP - F - 0.02, 0.22, sides=10)
    b.box(0, y0 - 0.42, 0, 4.0, 0.7, F - 0.015, p.SANDSTONE, bevel=0.03)
    # Two pillars stand free, one of gold and one of green stone, as in the temple of Milqart at Tyre.
    for x, tone in ((-2.05, p.GOLD), (2.05, p.GREEN)):
        y = y0 - 1.15
        b.box(x, y, 0, 0.95, 0.95, 0.4, p.SANDSTONE, bevel=0.05)
        b.lathe(x, y, 0.4, [(0.32, 0), (0.32, 0.12), (0.24, 0.18), (0.2, 4.2), (0.25, 4.34), (0.4, 4.62), (0.46, 4.78), (0.46, 4.9), (0.36, 4.9), (0.3, 4.8)], tone, sides=11, crease={1, 2, 5, 6})
        goods.flames(b, x, y, 5.18, 0.24)
        for level in (1.5, 2.9):
            b.lathe(x, y, 0.4 + level, [(0.245, 0), (0.262, 0.03), (0.262, 0.17), (0.235, 0.2)], p.BRONZE, sides=11, smooth=False, top=False)
    plants.palm(b, -4.4, y0 - 1.0, 0, 4.6, (-0.4, -0.3), seed=5)
    plants.palm(b, 4.5, y0 - 0.9, 0, 4.1, (0.4, -0.3), seed=8)


def _court(b):
    y0, y1 = PORCH[1], CELL[0][1]
    for side in (-1, 1):
        fence(b, [(side * (X - 0.17), y0 - 0.1), (side * (X - 0.17), Y1 - 0.15), (0, Y1 - 0.15)][:: 1 if side > 0 else -1], 2.35, 0.32, foot=p.SANDSTONE[1], step=1.8)
    n = 4
    for i in range(n):
        for j in range(5):
            w, d = 2 * (X - 0.33) / n, (Y1 - 0.3 - y0) / 5
            b.face([(-X + 0.33 + w * i, y0 + d * j, F), (-X + 0.33 + w * (i + 1), y0 + d * j, F), (-X + 0.33 + w * (i + 1), y0 + d * (j + 1), F), (-X + 0.33 + w * i, y0 + d * (j + 1), F)], b.pick(p.SANDSTONE, 0.015))
    # The altar is only for incense and fruit.
    b.box(0, -1.2, F, 1.9, 1.35, 0.22, p.SANDSTONE, bevel=0.03)
    b.box(0, -1.2, F + 0.22, 1.25, 0.8, 0.72, p.LIME, bevel=0.03)
    b.box(0, -1.2, F + 0.94, 1.5, 1.0, 0.13, p.SANDSTONE[0], bevel=0.03, bottom=True)
    for x in (-0.64, 0.64):
        for y in (-1.6, -0.8):
            b.box(x, y, F + 1.07, 0.17, 0.17, 0.2, p.SANDSTONE[0], bevel=0.0, taper=0.5)
    b.lathe(0, -1.2, F + 1.07, [(0.2, 0), (0.33, 0.13), (0.3, 0.15), (0.22, 0.1)], p.BRONZE, sides=10)
    goods.flames(b, 0, -1.2, F + 1.17, 0.26)
    signs.disc(b, 0, -1.6, F + 0.6, 0.2, p.PURPLE, 0.03)
    basin(b, 3.35, 0.9, F, 2.3, 1.25, 0.5, turn=90, level=0.13, color=p.LIME, inside=p.BLUE)
    basin(b, 3.6, -3.7, F, 1.2, 0.7, 0.62, turn=90, level=0.2)
    ground.tree(b, -3.3, 0.6, F, 1.5, tall=1.3)
    b.lathe(-3.3, 0.6, F, [(0.75, 0), (0.72, 0.2), (0.6, 0.22), (0.56, 0.1)], p.SANDSTONE, sides=10, smooth=False, top=False)
    b.lathe(-3.3, 0.6, F, [(0.6, 0.1), (0.2, 0.13)], p.EARTH[1], sides=10)
    b.box(-3.3, -3.6, F, 1.7, 0.5, 0.42, p.LIME, bevel=0.05)
    b.box(-4.55, 3.6, F, 0.6, 1.7, 0.42, p.LIME, bevel=0.05)


def _cell(b):
    x0, x1, y0, y1 = CELL[0][0], CELL[1][0], CELL[0][1], CELL[2][1]
    front = 2.75
    # The podium is one body of stone with a rim, and a stair leads up between two low walls.
    b.box(0, (front + y1) / 2, 0, x1 - x0 + 0.6, y1 - front + 0.15, BASE - 0.18, p.SANDSTONE[1], bevel=0.04)
    b.box(0, (front + y1) / 2, BASE - 0.18, x1 - x0 + 0.76, y1 - front + 0.3, 0.18, p.LIME, bevel=0.04, bottom=True)
    count = 7
    for k in range(count):
        b.box(0, front - 0.08 - 0.28 * (count - k - 0.5), 0, 2.6, 0.285, F + (BASE - F) * (k + 0.5) / count, p.SANDSTONE, bevel=0.0)
    for x in (-1.6, 1.6):
        b.box(x, front - 0.95, 0, 0.55, 1.9, BASE * 0.72, p.LIME, bevel=0.04)
        goods.burner(b, x, front - 1.45, BASE * 0.72, 1.05)
    with b.placed(0, 0, BASE):
        gate = walls.door(3.1, 1.5, 2.6, 0.02, leaves=2, step=False)
        walls.enclosure(b, CELL, HC, [[gate], [walls.window(2.5, z=1.25)], [], [walls.window(2.5, z=1.25)]], inside=[(0.9, p.PURPLE), (1.0, p.GOLD), (9, p.LIME)], step=1.8, foot=False)
        for i in (1, 2, 3):
            for u in (1.6, 3.4) if i != 2 else (2.0, 4.2):
                walls.post(b, CELL[i], CELL[(i + 1) % 4], u, HC - 0.35, z=0.0)
        for x in (-2.75, -1.25, 1.25, 2.75):
            signs.column(b, x, front + 0.35, 0, HC, 0.22, sides=10)
        with b.indoors():
            ground.red_floor(b, x0 + 0.3, y0 + 0.3, x1 - 0.3, y1 - 0.3, 0.02, chips=0.45)


def _roof(r):
    y0, y1 = PORCH
    house = walls.rectangle(-X, y0, X, y1)
    roofs.terrace(r, house, HP, 0.42, size=2.4)
    merlons(r, house, HP + roofs.UP + 0.42, step=1.12, size=0.66, thick=0.22)
    _band(r, X, y0 - 0.03, HP + 0.06)
    signs.crescent(r, 0, y0 - 0.08, HP + 0.28, 0.32, thick=0.06)
    # The room of the god has a hollow edge under its battlements.
    front, back = 2.75, CELL[2][1]
    room = walls.rectangle(-3.2, front - 0.15, 3.2, back + 0.1)
    z = BASE + HC
    roofs.terrace(r, room, z, 0.5, size=2.2)
    for k, out in enumerate((0.06, 0.13)):
        parapet(r, room, z + 0.42 + k * 0.1, z + 0.54 + k * 0.1, color=p.SANDSTONE[0], out=out, thick=0.2)
    merlons(r, room, z + roofs.UP + 0.5, step=1.05, size=0.64, thick=0.22)
    _band(r, 3.2, front - 0.18, z + 0.04)
    signs.crescent(r, 0, front - 0.23, z + 0.23, 0.26, thick=0.05)
    r.box(0, front + 0.15, z + roofs.UP + 0.45, 0.62, 0.5, 0.7, p.LIME, bevel=0.03)
    signs.tanit(r, 0, front - 0.1, z + roofs.UP + 0.55, 0.42, p.GOLD, plate=None)


def _band(r, half, y, z):
    """Lotus buds and discs in blue and purple, as on the stones of the city."""
    count = round(half * 1.8)
    for k in range(-count, count + 1):
        x = k * (half - 0.25) / count
        if abs(x) > 0.42:
            signs.disc(r, x, y, z + 0.18, 0.1, p.BLUE if k % 2 else p.PURPLE, 0.03, sides=6)


def _holy(i):
    z = BASE + 0.02
    # We show no figure of a god: a plain dark stone stands for the holy one.
    i.box(0, 8.35, z, 1.7, 1.1, 0.3, p.SANDSTONE, bevel=0.04)
    i.box(0, 8.4, z + 0.3, 1.15, 0.8, 0.5, p.LIME, bevel=0.03)
    i.lathe(0, 8.4, z + 0.8, [(0.3, 0), (0.33, 0.25), (0.28, 0.75), (0.16, 1.05), (0.04, 1.14)], p.PITCH, sides=10)
    i.lathe(0, 8.4, z + 1.05, [(0.335, 0), (0.355, 0.03), (0.35, 0.13), (0.32, 0.16)], p.GOLD, sides=10, smooth=False, top=False)
    roofs.curtain(i, -1.75, -0.95, 8.95, z + 2.9, 2.7, p.PURPLE, trim=p.GOLD, folds=3)
    roofs.curtain(i, 0.95, 1.75, 8.95, z + 2.9, 2.7, p.PURPLE, trim=p.GOLD, folds=3)
    i.rod((-1.85, 8.95, z + 2.88), (1.85, 8.95, z + 2.88), 0.04, p.BRONZE, sides=6)
    for x in (-1.85, 1.85):
        i.beam((x, 8.95, z), (x, 8.95, z + 2.95), 0.09, 0.09, p.CEDAR, up=(0, 1, 0))
    for x in (-1.15, 1.15):
        goods.burner(i, x, 7.55, z, 1.2)
    goods.rug(i, 0, 6.5, z, 1.5, 1.9, color=p.PURPLE, trim=p.GOLD, inner=p.BLUE)
    goods.table(i, -2.3, 7.2, z, 0.6, 1.3, 0.7)
    goods.bowl(i, -2.3, 6.9, z + 0.7, 0.34, fill=p.FRUIT[0])
    goods.egg(i, -2.3, 7.35, z + 0.7, 0.26, p.PURPLE)
    goods.pot(i, -2.3, 7.65, z + 0.7, 0.3, color=p.GLASS[0])
    goods.chest(i, 2.35, 7.3, z, 0.95, turn=-90)
    goods.jar(i, 2.55, 8.75, z, 0.95, tilt=-6)
    # The two rooms at the gate: lamps and cloth on the left, jars with oil on the right.
    goods.shelf(i, -3.5, PORCH[0] + 0.52, F, w=2.0, h=1.5, turn=180, goods=lambda q, x, y, a, n: goods.cloth(q, x, y, a, 0.28, 0.24, 2, [p.LINEN[0], p.PURPLE]) if n % 2 else goods.bowl(q, x, y, a, 0.24, color=p.BRONZE))
    goods.stool(i, -4.5, -6.2, F, turn=30)
    goods.rack(i, 3.6, -7.3, F, count=5, size=0.95)
    goods.basket(i, 4.55, -6.1, F, 0.5, fill=p.FRUIT)


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, Y0, X, Y1)
    y0, y1 = PORCH
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, [(-X - 0.3, Y0 - 0.3), (X + 0.3, Y0 - 0.3), (X + 0.3, Y1 + 0.3), (-X - 0.3, Y1 + 0.3)], 0.03)
        for a, c in ((-X, -1.75), (1.75, X)):
            ground.post_walls(part, walls.rectangle(a, y0, c, y1), HP, share, [(1, 1.2, 2.3)] if a < 0 else [(3, 0.3, 1.4)], bay=1.8)
        for side in (-1, 1):
            fence(part, [(side * (X - 0.17), y1), (side * (X - 0.17), Y1 - 0.15), (0, Y1 - 0.15)][:: 1 if side > 0 else -1], 0.9 if part is two else 2.2, 0.32, color=p.RUBBLE[0], step=2.2)
        part.box(0, 6.1, 0, 6.8, 6.8, BASE, p.SANDSTONE[1], bevel=0.0)
        for k in range(6):
            part.box(0, 2.65 - 0.3 * (5.5 - k), 0, 2.6, 0.305, BASE * (k + 0.5) / 6, p.SANDSTONE, bevel=0.0)
        for x in (-2.75, -1.25, 1.25, 2.75):
            part.lathe(x, 3.1, BASE, [(0.3, 0), (0.3, 0.18), (0.22, 0.22), (0.19, 1.2 if part is two else HC)], p.LIME, sides=9)
        for x in (-2.05, 2.05):
            part.box(x, y0 - 1.15, 0, 0.95, 0.95, 0.4, p.SANDSTONE, bevel=0.0)
    ground.heaps(two, 0.2, -1.8)
    with three.placed(0, 0, BASE):
        ground.post_walls(three, CELL, HC, 1.0, [(0, 2.2, 4.0)], bay=1.8)
        ground.beams(three, -3.1, 2.8, 3.1, 9.5, HC)
