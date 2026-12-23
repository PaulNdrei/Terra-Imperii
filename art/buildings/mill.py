"""The mill: under a round roof, animals turn two heavy stones. The grain waits in the room behind."""

import math

from kit import furniture, joinery, palette as c, props, roofs, stages, walls

R, CX, CY, H = 3.6, -2.0, -1.0, 2.9
X0, X1, Y0, Y1 = 1.1, 5.0, -2.2, 3.6


def build(m):
    b = m.body
    angles = [math.radians(22.5 + 45 * i) for i in range(8)]
    ring = [(CX + math.cos(a) * R, CY + math.sin(a) * R) for a in angles]
    side = math.dist(ring[0], ring[1])
    plaster = [(0.95, c.BRICK[1]), (1.06, c.WHITE), (9, c.CREAM)]
    arch = walls.gap(side / 2, 1.75, 2.3, 0.0, arch=True)
    low = walls.gap(side / 2, 1.75, 1.35, 0.95, arch=True)
    # Side 5 looks to the front. The room for the grain covers side 7.
    openings = [[], [low], [low], [low], [low], [arch], [low], [walls.gap(side / 2, 1.2, 2.1, 0.08)]]
    walls.enclosure(b, ring, H, openings, plaster, [(9, c.CREAM)], thick=0.34, step=0.95)
    for n in (1, 2, 3, 4, 5, 6):
        with b.along(ring[n], ring[(n + 1) % 8]):
            _arch_stones(b, openings[n][0])
    walls.plinth(b, ring, 0.26, stone=1.3, skip=[(5, 0.4, side - 0.4), (7, 0, side), (0, 0, side)])
    for x, y in ring[1:7]:
        with b.placed(x, y, 0, turn=math.degrees(math.atan2(y - CY, x - CX))):
            b.box(0.0, 0, 0, 0.42, 0.42, H - 0.02, c.BRICK[1], bevel=0.05)
            b.box(0.0, 0, H - 0.3, 0.52, 0.52, 0.16, c.STONE, bevel=0.03, bottom=True)
    roofs.round_roof(m.roof, CX, CY, H, R, 2.35, eave=0.62, col=0.52, row=0.68, turn=22.5)
    _granary(m)
    with b.indoors():
        _stones(b)
        furniture.boards(b, X0 + 0.2, Y0 + 0.2, X1 - 0.2, Y1 - 0.2, 0.12, 0.42, c.PALE_WOOD)
    _tools(m.interior)
    _grain(m.interior)
    _yard(b)
    m.marker("Door", CX, CY - R - 0.9, 0)
    m.work((CX, CY - 2.0, 0.08, 90), (CX, CY + 2.1, 0.08, -90), (3.0, 0.4, 0.12, 180))
    m.marker("Store", 3.45, 1.4)
    house = stages.Shape(walls.rectangle(X0, Y0, X1, Y1), H + 0.35, 1.3, "y", (1, 2.9))
    stages.brick_site(m, stages.Shape(ring, H, 2.35, "cone", (5, None)), house, scaffold=((0, 5), (1, 0)))


def _arch_stones(b, o):
    joinery.voussoirs(b, o, c.BRICK, count=7, size=0.2, out=0.03)
    if o.z:
        b.box(o.u, 0.12, o.z - 0.04, o.w + 0.1, 0.5, 0.1, c.STONE, bevel=0.03, bottom=True)


def _granary(m):
    b = m.body
    corners = walls.rectangle(X0, Y0, X1, Y1)
    plaster = [(0.95, c.ROSE), (9, c.WHITE)]
    front = [walls.window(2.75, 0.8, 0.9, 1.35)]
    right = [walls.door(2.9, 1.3, 2.15, color=c.PALE_WOOD), walls.window(4.9, 0.7, 0.8, 1.4)]
    left = [walls.gap(Y1 - CY + 0.2, 1.2, 2.1, 0.08), walls.window(1.2, 0.7, 0.8, 1.4)]
    walls.enclosure(b, corners, H + 0.35, [front, right, [walls.window(1.9, 0.7, 0.8, 1.4)], left], plaster, [(9, c.CREAM)])
    walls.plinth(b, corners, 0.26, stone=1.2, skip=[(1, 2.1, 3.7), (3, 2.6, 6)])
    walls.quoins(b, corners, H + 0.35, (1, 2), color=c.BRICK, rise=0.5)
    for i, u, z in ((0, 3.4, 0.7), (1, 0.9, 1.6), (2, 3.2, 1.5)):
        walls.bricks(b, corners[i], corners[(i + 1) % 4], u, z)
    with m.roof.placed((X0 + X1) / 2, (Y0 + Y1) / 2, 0, turn=-90):
        half, wide = (Y1 - Y0) / 2, (X1 - X0) / 2
        roofs.gable_roof(m.roof, -half, -wide, half, wide, H + 0.35, 1.3, col=0.54, row=0.7, side=0.35, eave=0.38, wall=c.WHITE)


def _stones(i):
    """The mola: a cone of stone, and on it a stone like an hourglass that turns with a beam."""
    ring = [(CX + math.cos(math.radians(22.5 + 45 * k)) * (R - 0.3), CY + math.sin(math.radians(22.5 + 45 * k)) * (R - 0.3)) for k in range(8)]
    furniture.ground(i, ring, 0.08, color=c.EARTH[1], soft=0, rings=4)
    x, y = CX, CY
    i.lathe(x, y, 0.08, [(1.02, 0), (1.02, 0.42), (0.95, 0.5)], c.STONE[0], sides=12, smooth=False)
    i.lathe(x, y, 0.56, [(0.93, 0), (0.7, 0.03)], c.GRAIN, sides=12)
    i.lathe(x, y, 0.58, [(0.62, 0), (0.5, 0.25)], c.ROCK[3], sides=12)
    i.lathe(x, y, 0.72, [(0.66, 0), (0.68, 0.1), (0.36, 0.55), (0.36, 0.68), (0.66, 1.12), (0.66, 1.2), (0.58, 1.2), (0.3, 0.9)], c.ROCK[0], sides=12, smooth=True, crease={1, 5, 6})
    i.lathe(x, y, 1.72, [(0.52, 0), (0.12, 0.13)], c.GRAIN, sides=12)
    for a, long in ((28, 1.95), (208, 1.95)):
        with i.placed(x, y, 1.33, turn=a):
            i.beam((0.3, 0, 0), (long, 0, 0), 0.13, 0.13, c.WOOD, bevel=0.025)
            i.beam((long - 0.1, 0, -0.5), (long - 0.1, 0, 0.06), 0.08, 0.08, c.DARK_WOOD, up=(0, 1, 0))
            i.beam((long - 0.1, -0.35, -0.5), (long - 0.1, 0.35, -0.5), 0.07, 0.07, c.DARK_WOOD)
    # The path of the animals is worn into the floor.
    for k in range(18):
        a, e = math.tau * k / 18, math.tau * (k + 1) / 18
        p = [(x + math.cos(t) * r, y + math.sin(t) * r, 0.092) for t, r in ((a, 1.5), (a, 2.2), (e, 2.2), (e, 1.5))]
        i.face(p, i.pick(c.EARTH[2], 0.03))


def _tools(i):
    props.sack(i, CX - 2.6, CY - 0.6, 0.08, 0.7)
    props.sack(i, CX - 2.55, CY + 0.15, 0.08, 0.65, open_top=c.WHITE)
    props.basket(i, CX + 1.2, CY - 2.45, 0.08, 0.6, fill=c.STRAW)
    props.tool(i, CX - 1.5, CY + 2.75, 0.08, "broom", tilt=8, length=1.2)
    props.tool(i, CX - 1.15, CY + 2.8, 0.08, "shovel", tilt=8, length=1.3)


def _grain(i):
    # A wooden bin with loose grain.
    x, y = 2.45, 2.65
    for dx, dy, w, d in ((0, -0.65, 2.1, 0.08), (-1.0, 0, 0.08, 1.3), (1.0, 0, 0.08, 1.3)):
        for level in range(3):
            i.box(x + dx, y + dy, 0.12 + level * 0.3, w, d, 0.28, c.WOOD, bevel=0.0)
    i.lump(x, y + 0.02, 0.2, (1.8, 1.12, 1.05), c.GRAIN, sides=10, rough=0.05, smooth=True)
    props.sack_pile(i, 4.05, 2.7, 0.12, across=2, rows=2, size=0.85)
    props.sack_pile(i, 2.6, -1.35, 0.12, across=3, rows=2, size=0.85)
    for k in range(3):
        props.sack(i, 4.35, -1.6 + k * 0.55, 0.12, 0.62, open_top=(c.WHITE, c.GRAIN, None)[k])
    furniture.table(i, 1.95, 0.95, 0.12, 1.0, 0.6)
    i.lathe(1.85, 0.95, 0.87, [(0.22, 0), (0.26, 0.1), (0.24, 0.1), (0.2, 0.03)], c.PALE_WOOD[1], sides=10)
    props.dolium(i, 4.4, 1.35, 0.12, 0.75)


def _yard(b):
    # A trough, straw and a place to tie the donkeys.
    with b.placed(-6.0, -2.6, 0, turn=80):
        b.box(0, 0, 0.12, 1.5, 0.5, 0.36, c.WOOD, bevel=0.0)
        b.lump(0, 0, 0.4, (1.4, 0.45, 0.22), c.STRAW, sides=8, rough=0.15)
        for x in (-0.6, 0.6):
            b.box(x, 0, 0, 0.12, 0.62, 0.52, c.DARK_WOOD, bevel=0.0)
    props.sack(b, CX + 1.35, CY - R - 0.15, 0, 0.7)
    props.sack(b, CX + 1.85, CY - R + 0.05, 0, 0.62, open_top=c.GRAIN)
    props.potted(b, 3.0, Y0 - 0.45, 0, 0.45)
    props.crate(b, 4.5, Y0 - 0.5, 0, 0.65, turn=12)
    b.lathe(CX - 1.75, CY - R - 0.35, 0, [(0.55, 0), (0.55, 0.22), (0.12, 0.22)], c.ROCK[1], sides=11, smooth=False)
