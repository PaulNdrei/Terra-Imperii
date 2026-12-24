"""The granary stands on posts, so the grain stays dry. It goes in through a high hatch and comes out through three low holes."""

from kit import furniture

from shared import frame, goods, palette as p, tiles, walls
from shared.hall import Hall, ground, heap, site, timber

F = 1.2
HALL = Hall(8.4, 5.2, 2.75, 1.75, z=F, y=0.7, eave=0.95, side=0.75, bays=3, tails=0.6, wood=p.RED)
X, Y0, Y1 = 4.2, HALL.y - 2.6, HALL.y + 2.6
STAIR = -2.8  # its middle


def build(m):
    b = m.body
    ground(b, [(-5.0, -4.3), (0, -4.7), (5.0, -4.3), (5.3, 0), (4.9, 3.9), (0, 4.2), (-4.9, 3.9), (-5.3, 0)], 0.02)
    _stilts(b)
    _house(b)
    _stairs(b)
    _front(b)
    _roof(m.roof)
    _inside(m.interior)
    m.marker("Door", STAIR, -4.9, 0)
    m.work((0.2, -0.1, F, 180), (0.0, -2.85, 0.02, 180))
    m.marker("Store", -2.3, 1.0, F)
    _site(m)


def _stilts(b, ready=True):
    """Round posts on stones, with a frame of beams under the floor."""
    for x in (-X + 0.25, -1.4, 1.4, X - 0.25):
        for y in (Y0 + 0.2, HALL.y, Y1 - 0.2):
            b.lathe(x, y, 0, [(0.33, 0), (0.33, 0.12), (0.22, 0.2)], p.STONE, sides=8, smooth=False)
            b.lathe(x, y, 0.18, [(0.165, 0), (0.155, F - 0.55)], p.WOOD, sides=7)
        b.beam((x, Y0 - 0.45, F - 0.26), (x, Y1 + 0.3, F - 0.26), 0.2, 0.22, p.WOOD)
    for y in (Y0 - 0.32, Y0 + 0.2, HALL.y, Y1 - 0.2):
        b.beam((-X - 0.3, y, F - 0.1), (X + 0.3, y, F - 0.1), 0.18, 0.13, p.DARK_WOOD)
    if ready:
        for k in range(12):
            x = -X - 0.25 + (2 * X + 0.5) * (k + 0.5) / 12
            b.box(x, (Y0 - 0.55 + Y1 + 0.15) / 2, F - 0.045, (2 * X + 0.5) / 12 - 0.01, Y1 - Y0 + 0.7, 0.045, p.WOOD, bevel=0.0, bottom=True)


def _house(b):
    with HALL.at(b):
        doors = [[walls.door(X + STAIR, 1.15, 2.0, open=95), walls.gap(X, 1.0, 0.85, 1.65)] + [walls.gap(X + x, 0.36, 0.36, 0.14) for x in (-0.75, 0.0, 0.75)], [], [], []]
        # The hatch and the hole in the middle share a column, so the wall needs them in one list.
        walls.house(b, HALL.corners, HALL.h, doors, walls.LIME_ROOM, [(9, p.PALE_WOOD[1])])
        w, d = HALL.w / 2, HALL.d / 2
        skip = [(X + STAIR - 0.7, X + STAIR + 0.7)]
        frame.studs(b, (-w, -d), (w, -d), [0.05, 2.75, 5.65, 8.35], HALL.h, (0.0,), skip=skip)
        for a, c, long in (((w, -d), (w, d), 5.2), ((w, d), (-w, d), 8.4), ((-w, d), (-w, -d), 5.2)):
            frame.studs(b, a, c, [0.05, long / 3, long * 2 / 3, long - 0.05], HALL.h, (0.0, 1.35))
        HALL.eaves(b)
        with b.indoors():
            furniture.boards(b, -w + 0.27, -d + 0.27, w - 0.27, d - 0.27, 0.007, 0.5, p.PALE_WOOD)


def _stairs(b):
    """Five steps between two beams, with a rail that ends at the wall."""
    top = Y0 - 0.55
    for k in range(4):
        z = F - 0.24 * (k + 1)
        b.box(STAIR, top - 0.17 - k * 0.34, z - 0.07, 1.3, 0.36, 0.07, p.PALE_WOOD, bevel=0.0, bottom=True)
        for side in (-0.55, 0.55):
            b.box(STAIR + side, top - 0.17 - k * 0.34, 0, 0.1, 0.12, z - 0.06, p.WOOD, bevel=0.0)
    for side in (-1, 1):
        x = STAIR + side * 0.72
        b.beam((x, top - 1.55, 0.09), (x, top + 0.02, F - 0.06), 0.1, 0.22, p.DARK_WOOD)
        b.box(x, top - 1.42, 0, 0.12, 0.12, 1.05, p.RED, bevel=0.0)
        b.box(x, top + 0.09, F, 0.12, 0.12, 0.92, p.RED, bevel=0.0)
        b.beam((x, top - 1.46, 1.0), (x, top + 0.11, F + 0.87), 0.08, 0.09, p.RED)
    # The rail of the narrow deck.
    frame.rail(b, [(STAIR + 0.72, top + 0.09), (X + 0.2, top + 0.09)], F, 0.55, posts=1.4)


def _front(b):
    # The hatch: a frame, and a door that hangs open.
    y, z = Y0, F + 1.65
    for x in (-0.55, 0.55):
        b.box(x, y + 0.03, z, 0.13, 0.18, 0.86, p.DARK_WOOD, bevel=0.0, bottom=True)
    for h in (-0.1, 0.84):
        b.box(0, y + 0.02, z + h, 1.35, 0.22, 0.11, p.DARK_WOOD, bevel=0.0, bottom=True)
    with b.placed(-0.62, y - 0.02, z + 0.02, turn=-160):
        b.box(0.5, 0, 0, 0.96, 0.05, 0.8, p.WOOD, bevel=0.0, bottom=True)
        for h in (0.1, 0.6):
            b.box(0.5, 0.04, h, 0.9, 0.05, 0.09, p.DARK_WOOD, bevel=0.0, bottom=True)
    # A beam beside the hatch, with a rope to lift the baskets.
    b.beam((0.85, y + 0.1, F + 2.07), (0.85, y - 1.05, F + 2.07), 0.1, 0.1, p.WOOD)
    b.beam((0.85, y - 0.92, F + 1.18), (0.85, y - 0.92, F + 2.06), 0.03, 0.03, p.HEMP, up=(0, 1, 0), ends=False)
    goods.basket(b, 0.85, y - 0.92, F + 0.65, 0.42, fill=p.MILLET[0])
    for side in (-1, 1):
        b.beam((0.85 + side * 0.19, y - 0.92, F + 0.83), (0.85, y - 0.92, F + 1.21), 0.03, 0.03, p.HEMP, up=(0, 1, 0), ends=False)
    # Three holes with boards that slide up. Grain runs into a basket.
    for n, x in enumerate((-0.75, 0.0, 0.75)):
        for side in (-0.23, 0.23):
            b.box(x + side, y - 0.01, F + 0.1, 0.08, 0.14, 0.62, p.DARK_WOOD, bevel=0.0, bottom=True)
        b.box(x, y - 0.02, F + (0.36 if n == 1 else 0.13), 0.4, 0.05, 0.4, p.RED, bevel=0.0, bottom=True)
    goods.basket(b, 0, Y0 - 0.3, F, 0.38, fill=p.MILLET[0])
    b.beam((0, y + 0.1, F + 0.24), (0, y - 0.24, F + 0.17), 0.26, 0.05, p.MILLET[1])
    # Work on the ground: the fan cleans the grain, and a barrow brings it.
    goods.fan(b, 1.05, -3.55, 0.02, turn=0)
    b.lump(2.75, -3.6, 0.02, (0.9, 0.7, 0.13), p.OLD_THATCH, sides=8, rough=0.15, small=True)
    b.lump(1.5, -4.12, 0.02, (0.6, 0.5, 0.2), p.MILLET, sides=8, rough=0.08, small=True)
    goods.barrow(b, -0.75, -3.9, 0.02, turn=195)
    goods.sack(b, 3.95, -2.9, 0.02, 0.62, fill=p.MILLET[1])
    goods.sack(b, 4.5, -2.6, 0.02, 0.62)
    goods.sack(b, 4.1, -2.35, 0.02, 0.6)


def _roof(r):
    HALL.roof(r)
    top = F + HALL.h + HALL.rise + 0.36
    for x in (-1.75, 1.75):
        tiles.lantern(r, x, HALL.y, top, 1.5, 0.9, 0.5, 0.42)


def _inside(i):
    # Three deep bins of boards along the back wall, each with its own grain.
    y0, y1 = 1.35, Y1 - 0.3
    for n in range(3):
        x0 = -3.9 + n * 2.6
        x1, h = x0 + 2.6, 1.05
        i.box((x0 + x1) / 2, y0, F, 2.58, 0.08, h, p.WOOD, bevel=0.0)
        for k in range(2):
            i.box((x0 + x1) / 2, y0 - 0.05, F + 0.25 + k * 0.45, 2.5, 0.05, 0.1, p.DARK_WOOD, bevel=0.0, bottom=True)
        for x in ((x0, x1) if n == 2 else (x0,)):
            i.box(x, (y0 + y1) / 2, F, 0.1, y1 - y0, h + 0.1, p.DARK_WOOD, bevel=0.0)
        tone = (p.MILLET[1], p.rgb("C98F55"), p.rgb("EFE3C4"))[n]
        level = F + (0.86, 0.7, 0.9)[n]
        i.face([(x0 + 0.05, y0 + 0.04, level), (x1 - 0.05, y0 + 0.04, level), (x1 - 0.05, y1, level), (x0 + 0.05, y1, level)], tone)
        i.lump((x0 + x1) / 2, (y0 + y1) / 2, level - 0.03, (2.0, 1.25, 0.32), tone, sides=9, rough=0.08, small=True)
    goods.sack(i, 3.6, -1.35, F, 0.66, fill=p.MILLET[0])
    goods.sack(i, 3.65, -0.7, F, 0.66)
    goods.sack(i, 3.55, -0.05, F, 0.62)
    goods.sack(i, 2.95, -1.4, F, 0.62)
    goods.measure(i, 1.9, -1.3, F, 0.42)
    goods.measure(i, 1.95, -0.75, F, 0.3, fill=p.rgb("EFE3C4"))
    goods.basket(i, -3.55, 0.3, F, 0.6, fill=p.MILLET[1])
    # The writer counts the grain on strips of wood.
    goods.mat(i, 1.35, 0.35, F + 0.007, 1.2, 0.9)
    goods.low_table(i, 1.35, 0.5, F, 0.8, 0.36, 0.26)
    for k in range(5):
        i.box(1.12 + k * 0.1, 0.5, F + 0.272, 0.07, 0.24, 0.015, p.PALE_WOOD, bevel=0.0)


def _site(m):
    _, two, three = m.stages
    site(m, [HALL], base=(-X, Y0 - 0.6, X, Y1), solid=False)
    for part in (two, three):
        _stilts(part, ready=part is three)
    # The first boards of the back wall lie between the posts.
    with HALL.at(three):
        for k in range(3):
            three.box(0, HALL.d / 2 - 0.03, 0.01 + k * 0.3, HALL.w - 0.5, 0.08, 0.28, p.PALE_WOOD, bevel=0.0, bottom=True)
    timber(two, 0.8, -3.0, 2.6, 4, 4)
    heap(three, 3.6, -2.9, 1.2)
