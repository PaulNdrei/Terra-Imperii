"""The warehouse of a trader at the harbor: long jars from the whole sea, a beam that lifts them, and a boat on the quay."""

from shared import boats, goods, ground, palette as p, roofs, walls
from shared.line import merlons

X, Y0, Y1, H = 4.7, -3.1, 6.3, 3.5
F = 0.28
CORNERS = walls.rectangle(-X, Y0, X, Y1)
UPPER = walls.rectangle(-X, 0.9, 0.4, Y1)
TOP = H + roofs.UP
QUAY = -7.6


def build(m):
    b = m.body
    air = dict(w=0.5, h=0.6, z=2.3)
    front = [walls.window(1.3, **air), walls.door(3.35, 1.5, 2.45, F, leaves=2), walls.door(6.75, 1.5, 2.45, F, leaves=2)]
    side = [walls.window(u, **air) for u in (1.7, 4.7, 7.7)]
    walls.enclosure(b, CORNERS, H, [front, side, [walls.window(u, **air) for u in (1.7, 4.7, 7.7)], side], inside=[(9, p.LIME)], thick=0.38, step=1.6, foot=1.5)
    for i, us in ((1, (3.2, 6.2)), (2, (3.2, 6.2)), (3, (3.2, 6.2))):
        for u in us:
            walls.post(b, CORNERS[i], CORNERS[(i + 1) % 4], u, H - 0.35)
    with b.indoors():
        for k in range(5):
            for n in range(4):
                w, d = (2 * X - 0.7) / 4, (Y1 - Y0 - 0.7) / 5
                b.face([(-X + 0.35 + w * n, Y0 + 0.35 + d * k, F), (-X + 0.35 + w * (n + 1), Y0 + 0.35 + d * k, F), (-X + 0.35 + w * (n + 1), Y0 + 0.35 + d * (k + 1), F), (-X + 0.35 + w * n, Y0 + 0.35 + d * (k + 1), F)], b.pick(p.SANDSTONE, 0.02))
    _quay(b)
    _roof(m.roof)
    _goods(m.interior)
    m.marker("Door", 2.05, QUAY - 1.0, 0)
    m.work((2.05, Y0 - 1.7, F), (0.0, 1.5, F, 180))
    m.marker("Store", 0.0, 4.6, F)
    _site(m.stages)


def _quay(b, goods_too=True):
    """A quay of long stones along the front, with a boat that rests on wood."""
    deep, count = (Y0 - QUAY) / 3, 5
    for row in range(3):
        for k in range(count):
            w = 2 * X / count
            b.box(-X + w * (k + 0.5), QUAY + deep * (row + 0.5), 0, w - 0.02, deep - 0.02, F, p.SANDSTONE, bevel=0.035)
    if not goods_too:
        return
    b.box(2.05, QUAY - 0.2, 0, 1.6, 0.42, F / 2, p.SANDSTONE, bevel=0.03)
    boats.horse_boat(b, -1.6, -5.85, F, turn=-82, cargo=True)
    for x in (-4.3, 4.3):
        b.lathe(x, QUAY + 0.4, F, [(0.18, 0), (0.13, 0.1), (0.13, 0.36), (0.2, 0.42), (0.17, 0.52)], p.SANDSTONE[1], sides=8, smooth=False)
    goods.rack(b, 3.95, Y0 - 0.75, F, count=3, size=1.0, rows=2)
    goods.ingots(b, 4.1, -5.2, F, turn=12)
    goods.ingots(b, 4.05, -5.85, F, rows=1, color=p.BRONZE, turn=-6)
    goods.basket(b, 3.4, -6.3, F, 0.6, fill=p.FISH)
    goods.rope(b, 3.7, -7.0, F, 0.3)
    goods.jar(b, -4.4, Y0 - 0.38, F, 1.0, tilt=-9)
    goods.jar(b, -3.95, Y0 - 0.38, F, 0.95, tilt=-9)
    # Jars wait at the wall between the doors, and cedar from the mountains lies beside the boat.
    goods.rack(b, 0.35, Y0 - 0.55, F, count=3, size=1.0)
    for k, (y, z) in enumerate(((0, 0), (0.22, 0), (0.44, 0), (0.11, 0.19), (0.33, 0.19), (0.22, 0.38))):
        b.rod((-3.7, -7.48 + y, F + 0.11 + z), (-1.4, -7.48 + y, F + 0.11 + z), 0.11, p.CEDAR, sides=7, end_color=p.PALE_WOOD[1])


def _roof(r):
    # The upper store has a wide door, and a beam over it lifts the goods from the quay.
    hole = dict(w=0.5, h=0.6, z=1.1)
    walls.upper(r, UPPER, H, 2.6, [[walls.window(2.55, 1.3, 1.75, 0.3, bars=0, shutter=p.BLUE)], [walls.window(2.7, **hole)], [walls.window(1.5, **hole), walls.window(3.6, **hole)], [walls.window(1.8, **hole), walls.window(3.6, **hole)]])
    roofs.terrace(r, CORNERS, H, 0.5, beams=0)
    roofs.terrace(r, UPPER, H + 2.6, 0.3)
    merlons(r, UPPER, H + 2.6 + roofs.UP + 0.3, step=1.02, size=0.56, thick=0.22, sides=(0, 1))
    x, z = -2.15, H + 2.42
    r.beam((x, 1.3, z), (x, -4.1, z), 0.17, 0.2, p.CEDAR)
    r.beam((x, 1.3, z - 0.17), (x, -0.9, z - 0.17), 0.13, 0.16, p.DARK_CEDAR)
    r.box(x, -3.85, z - 0.3, 0.12, 0.26, 0.26, p.DARK_CEDAR, bevel=0.0, bottom=True)
    r.beam((x, -3.85, z - 1.15), (x, -3.85, z - 0.25), 0.03, 0.03, p.ROPE, up=(0, 1, 0), ends=False)
    # Two jars hang in a net of rope.
    r.box(x, -3.85, z - 1.2, 0.5, 0.06, 0.06, p.CEDAR, bevel=0.0, bottom=True)
    for side in (-0.2, 0.2):
        goods.jar(r, x + side, -3.85, z - 2.12, 0.95, seal=True)
    floor = TOP
    roofs.canopy(r, 1.1, -2.4, 4.1, 0.6, floor, 1.9, 0.25)
    goods.table(r, 2.6, -0.8, floor, 1.2, 0.7)
    goods.stool(r, 2.6, -0.1, floor)
    goods.rug(r, 2.6, -1.0, floor, 2.3, 1.8)
    for k in range(3):
        goods.jar(r, 4.3, 3.4 + k * 0.42, floor, 0.9, tilt=-7, turn=-90)
    goods.rolls(r, 2.2, 4.4, floor, [p.PURPLE, p.LINEN[0], p.PURPLES[1]], length=1.4, r=0.13)
    high = H + 2.6 + roofs.UP
    goods.rack(r, -2.6, 5.4, high, count=4, size=0.85)
    goods.basket(r, -0.6, 2.0, high, 0.6, fill=p.FIG)
    goods.rope(r, 3.3, 4.9, floor, 0.32)


def _goods(i):
    for y in (0.9, 3.9):
        for x in (-1.75, 1.75):
            i.box(x, y, F, 0.42, 0.42, H - F - 0.02, p.SANDSTONE, bevel=0.03)
    # The strips along the side walls stay free, because the game puts the real goods there.
    goods.rack(i, -1.75, 2.0, F, count=3, size=0.95, turn=90)
    goods.rack(i, 1.75, 2.0, F, count=3, size=0.95, turn=90)
    goods.rack(i, -0.0, 5.5, F, count=6, size=1.0)
    goods.table(i, 0.35, -0.6, F, 0.9, 0.6)
    i.beam((0.35, -0.6, F + 0.72), (0.35, -0.6, F + 1.3), 0.045, 0.045, p.BRONZE, up=(0, 1, 0))
    i.beam((-0.02, -0.6, F + 1.27), (0.72, -0.6, F + 1.27), 0.035, 0.05, p.BRONZE)
    for side in (-0.35, 0.35):
        i.beam((0.35 + side, -0.6, F + 0.96), (0.35 + side, -0.6, F + 1.26), 0.015, 0.015, p.ROPE, up=(0, 1, 0), ends=False)
        goods.bowl(i, 0.35 + side, -0.6, F + 0.88, 0.24, color=p.BRONZE, fill=p.PURPLE if side > 0 else p.SILVER)
    # Coils of rope for the ships.
    for x, y in ((-2.35, -0.6), (-2.3, 0.6), (2.35, 0.7)):
        goods.rope(i, x, y, F, 0.36, rows=4)
    goods.tusk(i, -1.9, 5.35, F, 1.0, turn=12)
    goods.tusk(i, -1.95, 5.6, F, 0.9, turn=4)
    goods.ingots(i, 1.95, 5.45, F, rows=3)
    # A high pile of cloth and rolled sails.
    for row, tones in enumerate(([p.PURPLE, p.LINEN[0], p.PURPLES[1], p.PURPLE], [p.LINEN[1], p.PURPLE, p.LINEN[0]], [p.PURPLE, p.PURPLES[1]])):
        goods.rolls(i, 0.0, 3.6, F + row * 0.23, tones, length=1.05, r=0.14)
    goods.basket(i, -0.75, 2.6, F, 0.55, fill=p.FIG)
    goods.basket(i, 0.8, 2.6, F, 0.55, fill=[p.GRAIN])
    for k in range(3):
        goods.egg(i, -1.75 + 0.0, 0.25 - k * 0.24, F, 0.24, p.RED if k % 2 else p.PURPLE)


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, Y0, X, Y1)
    doors = [(0, 2.5, 4.2), (0, 5.9, 7.6)]
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, [(-X - 0.4, Y0 - 0.3), (X + 0.4, Y0 - 0.3), (X + 0.4, Y1 + 0.4), (-X - 0.4, Y1 + 0.4)], 0.03)
        _quay(part, goods_too=False)
        ground.post_walls(part, CORNERS, H, share, doors, thick=0.38, bay=1.6)
    ground.heaps(two, 0.4, 0.8)
    ground.scaffold(two, CORNERS[1], CORNERS[2], 1.7)
    ground.beams(three, -X, Y0, X, Y1, H, planks=0.45)
