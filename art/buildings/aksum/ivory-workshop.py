"""The ivory workshop: two great tusks make a gate before the door. Carvers cut, turn and polish, and boxes go out to the sea."""

from kit import furniture

from shared import goods, ground, palette as p, roofs, walls

H, F = 2.72, 0.14
X, Y0, Y1 = 4.0, -1.5, 3.7
CORNERS = walls.rectangle(-X, Y0, X, Y1)
PORCH = (1.15, 4.0, -3.45)  # from, to, and its front
MUD = [p.MUD_PALE, p.MUD]
LIGHT = walls.rectangle(-2.7, 0.4, 2.7, 2.1)
LH = 0.95
GATE = 1.56  # here the tips of the tusks meet


def build(m):
    b = m.body
    ground.yard(b, [(-4.4, Y0), (-4.2, -3.6), (-1.6, -4.5), (2.0, -4.8), (4.6, -4.8), (4.5, 4.0), (-4.4, 4.0)], 0.022, soft=1)
    walls.foot(b, CORNERS, [(0.09, 0.42)], stones=p.RUBBLE, top=p.GRAY, doors=[(0, 3.23, 4.77)])
    walls.enclosure(b, CORNERS, H, [[walls.window(1.55, 1.5, 0.95, 1.1, bars=False), walls.door(4.0, 1.2, leaves=2), walls.window(6.4)], [walls.window(2.6)], [walls.window(2.0), walls.window(6.0)], [walls.window(2.6)]], stones=MUD, beams=(2.36,), heads=0.72, stone=2.4, course=0.75, corner=MUD, inside=[(9, p.LIME)])
    with b.indoors():
        roofs.floor(b, -X + 0.35, Y0 + 0.35, X - 0.35, Y1 - 0.35, F, p.FLOOR)
    _front(b)
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", 0, -4.95, 0)
    m.work((2.55, -2.86, 0.1, 180), (-1.35, 1.2, F, 0), (1.6, 1.2, F, 0))
    m.marker("Store", 0, 2.45, F)
    _site(m.stages)


def _front(b):
    for s in (-1, 1):  # the gate of two tusks, each in a socket of stone
        b.box(s * GATE, -4.0, 0, 0.62, 0.62, 0.42, p.GRAY, bevel=0.04)
        b.box(s * GATE, -4.0, 0.41, 0.46, 0.46, 0.14, p.PALE_GRAY, bevel=0.03)
        goods.tusk(b, s * GATE, -4.0, 0.5, 3.0, turn=0 if s < 0 else 180, bend=66, thick=0.15, lie=False, sides=9, pieces=8)
        b.lathe(s * GATE, -4.0, 0.545, [(0.19, 0), (0.2, 0.05), (0.175, 0.13)], p.GOLD, sides=9, smooth=False, top=False)
    b.box(0, Y0 - 0.3, 0, 1.9, 0.62, 0.1, p.FLAG, bevel=0.03)
    # The lathe stands in the shade of the porch.
    x0, x1, y = PORCH
    b.box((x0 + x1) / 2, (y + Y0) / 2 - 0.03, 0, x1 - x0, Y0 - y - 0.1, 0.09, p.MUD_PALE, bevel=0.03)
    for x in (x0 + 0.15, x1 - 0.12):
        furniture.post(b, x, y + 0.15, 0.05, 2.2, 0.15, color=p.BEAM, stone=False)
        b.box(x, y + 0.15, 0.08, 0.32, 0.32, 0.12, p.GRAY, bevel=0.03)
    b.beam((x0 - 0.1, y + 0.15, 2.28), (x1 + 0.1, y + 0.15, 2.28), 0.15, 0.15, p.BEAM)
    goods.lathe(b, 2.55, -2.45, 0.09)
    goods.stool(b, 2.55, -3.16, 0.09, h=0.3)
    goods.basket(b, 3.55, -2.65, 0.09, 0.46, fill=p.IVORY[1])
    # The counter under the wide window shows what they sell.
    b.box(-2.45, Y0 - 0.36, 0, 2.1, 0.62, 0.8, p.RUBBLE, bevel=0.03)
    b.box(-2.45, Y0 - 0.36, 0.795, 2.24, 0.74, 0.07, p.WOOD, bevel=0.0, bottom=True)
    b.box(-2.45, Y0 - 0.36, 0.863, 1.9, 0.5, 0.014, p.RED, bevel=0.0)
    for k, (x, turn) in enumerate(((-3.1, 6), (-2.5, -5), (-1.85, 4))):
        goods.box(b, x, Y0 - 0.36, 0.876, 0.44 - 0.05 * (k == 1), 0.3, 0.24, turn, kind=k, open=k == 1)
    # New tusks from the camp, on two beams. They leave the way to the counter free.
    with b.placed(3.2, -4.15, 0, turn=90):
        for y in (-0.4, 0.4):
            b.box(0, y, 0.0, 1.1, 0.14, 0.13, p.BEAM, bevel=0.0)
        goods.tusk_pile(b, 0, 0, 0.128, rows=(4, 3, 2), length=1.6, thick=0.1)


def _roof(r):
    roofs.flat(r, [(-X, Y0, X, Y1)], CORNERS, H, heads=0.62, spouts=((1, 1.0), (3, 1.0)))
    top = H + roofs.UP
    # A higher part with a row of windows brings the light to the benches.
    holes = [[walls.window(0.75 + k * 1.3, 0.72, 0.46, 0.24, bars=False) for k in range(4)], [], [walls.window(1.3 + k * 1.4, 0.6, 0.42, 0.26, bars=False) for k in range(3)], []]
    with r.placed(0, 0, top):
        walls.enclosure(r, LIGHT, LH, holes, stones=MUD, beams=(), heads=0, stone=2.0, course=0.9, thick=0.16, corner=MUD, inside=False)
        r.box(0, 1.25, 0.02, 4.9, 1.2, LH - 0.1, p.SOOT, bevel=0.0)
    roofs.flat(r, [(*LIGHT[0], *LIGHT[2])], LIGHT, top + LH, heads=0.6, ceiling=False)
    x0, x1, y = PORCH
    roofs.lean(r, x0 - 0.15, y - 0.25, x1 + 0.25, Y0 - 0.02, 2.4, 2.72, rows=3)
    goods.mat(r, -2.6, -0.55, top, 1.5, 0.9, stripe=p.BLUE)
    goods.jar(r, 3.2, -0.6, top, 0.62, lid=True)


def _rooms(i):
    goods.table(i, -2.0, 0.35, F, 2.3, 0.78, 0.72)
    for k, x in enumerate((-2.85, -2.3)):
        goods.box(i, x, 0.4, F + 0.72, 0.4, 0.28, 0.22, turn=8 - k * 14, kind=k)
    with i.placed(-1.6, 0.3, F + 0.72):  # a tusk between two wedges, and the saw in its cut
        goods.tusk(i, 0.0, -0.3, 0.0, 0.62, 0, 26, 0.075, pieces=3)
        for s in (-1, 1):
            i.box(s * 0.13, -0.05, 0, 0.09, 0.16, 0.1, p.PALE_WOOD, bevel=0.0)
    i.beam((-1.95, 0.08, F + 0.735), (-1.95, 0.58, F + 0.735), 0.1, 0.025, p.IRON)
    i.beam((-1.95, -0.02, F + 0.74), (-1.95, 0.1, F + 0.74), 0.06, 0.045, p.PALE_WOOD)
    goods.table(i, 2.1, 0.35, F, 2.0, 0.78, 0.72)
    for k, x in enumerate((1.4, 1.75, 2.1)):
        goods.rolled_leg(i, x, 0.42 - 0.08 * (k % 2), F + 0.72, 0.52)
    for k in range(4):
        i.box(2.55 + (k % 2) * 0.24, 0.3 + (k // 2) * 0.22, F + 0.72, 0.2, 0.17, 0.03, p.IVORY, bevel=0.0)
    goods.pot(i, 2.85, 0.12, F + 0.72, 0.18, color=p.CLAY)
    for x, y, turn in ((-3.38, 2.35, 90), (3.38, 2.35, -90)):
        goods.shelf(i, x, y, F, 1.5, 1.4, goods=lambda q, x, y, z, n: goods.box(q, x, y, z, 0.3, 0.2, 0.17, kind=n) if n % 3 else goods.rolled_leg(q, x, y, z, 0.38), turn=turn)
    # The store: tusks on the floor, and chests that wait for the donkeys.
    i.box(-1.6, 3.0, F, 1.5, 0.12, 0.1, p.BEAM, bevel=0.0)
    with i.placed(-1.6, 3.05, F, turn=90):
        goods.tusk_pile(i, 0.0, 0.0, 0.0, rows=(3, 2), length=1.5, thick=0.09)
    goods.chest(i, 1.35, 3.0, F, 0.85)
    goods.chest(i, 2.4, 3.02, F, 0.8)
    goods.stool(i, -2.55, 1.2, F, turn=30)
    goods.stool(i, 2.6, 1.2, F, turn=70)
    for k in range(9):  # chips of ivory lie under the benches
        i.box(-2.6 + k * 0.61 + i.rng.uniform(-0.1, 0.1), 0.85 + i.rng.uniform(-0.1, 0.25), F, 0.09, 0.05, 0.015, p.IVORY_DARK, bevel=0.0)


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, Y0, X, Y1, pile=(1.9, 1.8), beams=(-1.9, 1.2))
    for s in (-1, 1):
        for part in parts:
            part.box(s * GATE, -4.0, 0, 0.62, 0.62, 0.42, p.GRAY, bevel=0.04)
    x0, x1, y = PORCH
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, ground.around(-X, Y0, X, Y1, 0.6), 0.02)
        walls.foot(part, CORNERS, [(0.09, 0.42)], stones=p.RUBBLE, top=p.GRAY, doors=[(0, 3.23, 4.77)])
        ground.inside(part, -X, Y0, X, Y1)
        ground.layers(part, CORNERS, H, share, [(0, 3.35, 4.65)], color=MUD, wood=(2.3,), row=0.45)
        for x in (x0 + 0.15, x1 - 0.12):
            part.box(x, y + 0.15, 0, 0.15, 0.15, 2.24, p.BEAM, bevel=0.0)
    ground.scaffold(two, (-X - 0.15, Y1), (-X - 0.15, Y0), 1.4)
    ground.heaps(two, -0.6, 1.2)
    three.box(0, Y0 + 0.21, H - 0.32, 1.9, 0.42, 0.3, p.BEAM, bevel=0.0, bottom=True)
    three.beam((x0 - 0.1, y + 0.15, 2.28), (x1 + 0.1, y + 0.15, 2.28), 0.15, 0.15, p.BEAM)
    ground.beams(three, -X, Y0, X, Y1, H)
