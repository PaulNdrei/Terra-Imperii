"""The bread kitchen: large flat breads bake on plates of clay under an open roof. People grind the grain here by hand."""

from kit import furniture, props

from shared import goods, ground, palette as p, roofs, walls

H, F = 2.5, 0.14
ROOM = walls.rectangle(-4.1, 0.1, -0.1, 3.7)
SX0, SX1, SY0, SY1 = -0.1, 4.1, -0.5, 3.5  # the open side
LOW, HIGH = 2.3, 3.25
YARD = -3.3
DOORS = [(0, 2.03, 3.47), (1, 1.0, 2.1)]  # the ways through the foot of the room
MUD = [p.MUD, p.MUD_PALE]


def build(m):
    b = m.body
    ground.yard(b, [(-4.4, 0.4), (-4.4, YARD - 0.2), (-1.0, YARD - 0.7), (2.6, YARD - 0.5), (4.5, YARD + 0.6), (4.5, 3.8), (-0.4, 3.9)], 0.022, soft=1)
    walls.foot(b, ROOM, [(0.08, 0.36)], top=p.GRAY, doors=DOORS)
    walls.enclosure(b, ROOM, H, [[walls.door(2.75)], [walls.gap(1.55, 1.1, 2.05, F)], [walls.window(2.0)], [walls.window(1.8)]], stones=MUD, beams=(2.24,), heads=0.8, stone=2.2, course=0.8, corner=MUD, inside=[(9, p.MUD_PALE)])
    with b.indoors():
        roofs.floor(b, ROOM[0][0] + 0.35, ROOM[0][1] + 0.35, ROOM[2][0] - 0.35, ROOM[2][1] - 0.35, F, p.FLOOR)
    _shed(b)
    _yard(b)
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", 0.4, YARD - 1.0, 0)
    m.work((1.1, 0.95, 0.09, 180), (3.0, 0.95, 0.09, 180), (-3.3, -1.95, 0.022, 180))
    m.marker("Store", -1.5, 1.9, F)
    _site(m.stages)


def _shed(b):
    b.box((SX0 + SX1) / 2 + 0.05, (SY0 + SY1) / 2, 0, SX1 - SX0 - 0.1, SY1 - SY0, 0.09, p.MUD_PALE, bevel=0.03)
    for x in (0.25, 2.05, 3.9):
        furniture.post(b, x, SY0 + 0.2, 0.05, LOW - 0.02, 0.15, color=p.BEAM, stone=False)
        b.box(x, SY0 + 0.2, 0.08, 0.32, 0.32, 0.12, p.GRAY, bevel=0.03)
    b.beam((0.0, SY0 + 0.2, LOW + 0.03), (SX1 + 0.1, SY0 + 0.2, LOW + 0.03), 0.15, 0.15, p.BEAM)
    # A wall at the back keeps the wind from the fires. It stops under the roof, so the smoke goes out.
    ground.dry_wall(b, [(0.0, SY1 - 0.15), (SX1 - 0.1, SY1 - 0.15)], 1.75, 0.42, rows=6, step=0.7, color=p.RUBBLE)
    for x in (0.2, 2.05, 3.9):
        b.box(x, SY1 - 0.55, 0.06, 0.16, 0.16, HIGH - 0.31, p.BEAM, bevel=0.0)
    b.beam((-0.05, SY1 - 0.55, HIGH - 0.2), (SX1 + 0.1, SY1 - 0.55, HIGH - 0.2), 0.15, 0.15, p.BEAM)
    for k, x in enumerate((1.1, 3.0)):
        goods.griddle(b, x, 2.05, 0.09, size=0.95, high=0.5, lid=False, bread=k == 0)
    # The cover of the second plate leans on the wall, and its bread lies ready.
    goods.griddle(b, 2.07, 2.45, 0.09, size=0.62, high=0.36, lid=True, bread=False)
    goods.breads(b, 3.0, 2.05, 0.64, 1, 0.9, tray=False)
    goods.jar(b, 0.3, 1.45, 0.09, 0.74)
    goods.jar(b, 3.78, 1.15, 0.09, 0.66, color=p.CLAY[2])


def _yard(b):
    ground.dry_wall(b, [(-4.2, 0.1), (-4.3, YARD), (-1.3, YARD - 0.4)], 0.9, 0.42, rows=3)
    # Two hand mills on banks of mud, one for each kind of grain.
    for k, tone in enumerate((p.FLOUR, p.TEFF[1])):
        goods.mill(b, -3.3 + k * 1.05, -1.15, 0.02, flour=tone)
    goods.basket(b, -2.75, -2.6, 0.02, 0.6, fill=p.TEFF[0])
    goods.basket(b, -3.6, -2.75, 0.02, 0.56, fill=p.GRAIN[0])
    goods.trough(b, 3.65, -1.35, 0.02, 1.3, 0.62, turn=90)
    props.log_pile(b, 3.5, YARD + 0.55, 0.02, length=1.2, across=4, rows=2, radius=0.09, turn=90)
    # The table at the gate, where the people get their bread.
    goods.table(b, 1.75, -2.55, 0.02, 1.9, 0.72, 0.68)
    for k, x in enumerate((1.2, 2.2)):
        goods.breads(b, x, -2.55, 0.7, 9 - k * 4, 0.64)


def _roof(r):
    roofs.flat(r, [(*ROOM[0], *ROOM[2])], ROOM, H, heads=0.66, spouts=((3, 1.0),))
    top = H + roofs.UP
    roofs.lean(r, SX0 + 0.42, SY0 - 0.35, SX1 + 0.35, SY1 + 0.25, LOW + 0.02, HIGH + 0.12, rows=3)
    # Chimney pots: old jars without a bottom let the smoke of the room out.
    for x, y, size in ((-3.2, 2.9, 0.62), (-2.6, 3.05, 0.5)):
        r.lathe(x, y, top - 0.02, [(0.34 * size, 0), (0.42 * size, 0.3 * size), (0.26 * size, 0.8 * size), (0.32 * size, size)], p.CLAY, sides=9, top=False)
        r.lathe(x, y, top + size * 0.95, [(0.305 * size, 0), (0.05, 0.004)], p.SOOT, sides=9)
    goods.mat(r, -2.0, 1.35, top, 2.2, 1.5, stripe=p.VIOLET)
    goods.heap(r, -2.0, 1.35, top + 0.02, 1.6, 1.0, 0.16, p.GRAIN)


def _rooms(i):
    # The fireplace of the room, with a pot of stew.
    for s in (-1, 1):
        i.box(-3.2 + s * 0.5, 3.0, F, 0.26, 0.62, 0.62, p.MUD_DARK, bevel=0.03)
    i.box(-3.2, 3.22, F, 0.76, 0.2, 0.61, p.MUD_DARK, bevel=0.0)
    furniture.fire(i, -3.2, 2.92, F, 0.42)
    for y in (2.82, 3.05):
        i.rod((-3.72, y, F + 0.63), (-2.68, y, F + 0.63), 0.025, p.IRON, sides=5)
    goods.pot(i, -3.2, 2.93, F + 0.65, 0.42)
    goods.shelf(i, -0.72, 0.8, F, 0.56, 1.3, goods=lambda q, x, y, z, n: goods.pot(q, x, y, z, 0.24, color=p.CLAY if n % 2 else None), turn=-90)
    goods.jar(i, -3.4, 1.0, F, 0.92, lid=True)
    goods.jar(i, -3.42, 1.85, F, 0.84, color=p.CLAY[1])
    goods.sack(i, -1.75, 3.05, F, 0.68)
    goods.sack(i, -1.05, 3.1, F, 0.66, open_top=p.FLOUR)
    goods.stool(i, -2.55, 2.1, F, turn=20)


def _site(parts):
    one, two, three = parts
    ground.marked(one, -4.1, -0.5, 4.1, 3.7, pile=(-2.0, 1.4), beams=(1.5, 1.4))
    for k in range(12):  # bricks of mud dry in the sun
        one.box(2.6 + (k % 3) * 0.42, 0.4 + (k // 3) * 0.32, 0.03, 0.34, 0.22, 0.13, MUD, bevel=0.0, jitter=0.02)
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, ground.around(-4.1, -0.7, 4.1, 3.7, 0.5), 0.02)
        walls.foot(part, ROOM, [(0.08, 0.36)], top=p.GRAY, doors=DOORS)
        ground.layers(part, ROOM, H, share, [(0, 2.12, 3.38), (1, 1.0, 2.1)], color=MUD, wood=(2.2,), row=0.45)
        part.box((SX0 + SX1) / 2 + 0.05, (SY0 + SY1) / 2, 0, SX1 - SX0 - 0.1, SY1 - SY0, 0.09, p.MUD_PALE, bevel=0.03)
        for x in (0.25, 2.05, 3.9):
            part.box(x, SY0 + 0.2, 0.06, 0.15, 0.15, LOW - 0.08, p.BEAM, bevel=0.0)
            part.box(x, SY1 - 0.55, 0.06, 0.16, 0.16, HIGH - 0.31, p.BEAM, bevel=0.0)
    ground.dry_wall(three, [(0.0, SY1 - 0.15), (SX1 - 0.1, SY1 - 0.15)], 1.75, 0.42, rows=5, step=0.8)
    ground.stones(two, 1.2, 1.2, z=0.08)
    for x, y, z, h in ((-2.75, 0.31, 2.17, 0.32), (-0.31, 1.65, 2.17, 0.32)):
        three.box(x if y < 1 else x, y, z, 1.5 if y < 1 else 0.42, 0.42 if y < 1 else 1.5, h, p.BEAM, bevel=0.0, bottom=True)
    ground.beams(three, *ROOM[0], *ROOM[2], H, share=0.4)
    three.beam((0.0, SY0 + 0.2, LOW + 0.03), (SX1 + 0.1, SY0 + 0.2, LOW + 0.03), 0.15, 0.15, p.BEAM)
    three.beam((-0.05, SY1 - 0.55, HIGH - 0.2), (SX1 + 0.1, SY1 - 0.55, HIGH - 0.2), 0.15, 0.15, p.BEAM)
    for k in range(6):
        x = 0.2 + k * 0.76
        three.rod((x, SY0 - 0.3, LOW + 0.0), (x, SY1 + 0.2, HIGH + 0.06), 0.05, p.STICKS, sides=5)
