"""The granary: one large round store under a dome of mud, with a stair around it, and a porch where a writer counts the grain."""

import math

from shared import columns, goods, ground, palette as p, roofs, walls

CX, CY, R, H = 1.55, 0.7, 3.25, 2.5  # the middle of the round wall, its radius and its height
F = 0.14
OFFICE = walls.rectangle(-5.7, 0.2, -2.15, 3.9)
OH = 2.55
PORCH = -1.75
DOME = [(3.55, H - 0.04), (3.55, H + 0.14), (3.2, H + 0.75), (2.72, H + 1.5), (2.0, H + 2.2), (1.15, H + 2.72), (0.42, H + 2.95)]
START, END = -52, 62  # degrees: the stair around the wall


def at(angle, r):
    a = math.radians(angle)
    return CX + math.cos(a) * r, CY + math.sin(a) * r


def build(m):
    b = m.body
    ground.yard(b, [(-5.6, 0.4), (-5.8, -3.2), (0.2, -4.0), (4.6, -3.6), (5.6, 0.5), (4.6, 4.4), (-1.5, 4.6)], soft=2)
    with b.indoors():
        _ring(b, H)
    _door(b)
    _stair(b)
    walls.enclosure(b, OFFICE, OH, [[walls.door(1.75)], [], [walls.window(1.8)], [walls.window(1.9)]])
    with b.indoors():
        roofs.floor(b, -5.35, 0.55, -2.5, 3.55, F, p.EARTH)
    b.box(-3.92, -0.85, 0, 3.6, 2.15, 0.1, p.MUD_PALE, bevel=0.03)
    for x in (-5.4, -2.45):
        columns.column(b, x, PORCH, 0.1, 2.3, 0.1, sides=8)
    # The writer sits in the porch, beside the measure for the grain.
    goods.table(b, -4.95, -0.75, 0.1, 0.6, 0.95, 0.46)
    for k in range(3):
        goods.tablet(b, -4.95, -1.05 + k * 0.3, 0.56, turn=80 + k * 8)
    _measure(b, -2.75, -2.75)
    for k, (x, y) in enumerate(((-1.6, -2.6), (-1.1, -3.05), (3.15, -3.15))):
        goods.sack(b, x, y, 0.02, 0.66, open_top=p.GRAIN[0] if k == 1 else None)
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", 0.4, -5.0, 0)
    m.work((CX, CY - R - 1.0, 0.02, 180), (-4.2, -0.75, 0.1, -90), (4.6, -3.1, 0.02, 220))
    m.marker("Store", -3.6, 2.0, F)
    _site(m.stages)


def _ring(part, height, share=1.0, brick=False):
    """The round wall. It is open at the front, where the grain comes out."""
    half = 11.5
    count = 22 if not brick else 14
    line = [at(-90 + half + (360 - 2 * half) * k / count, R - 0.22) for k in range(count + 1)]
    if not brick:
        walls.yard_wall(part, line, height, thick=0.46, step=9, cap=p.CUT)
        return
    for a, c in zip(line, line[1:]):
        tall = height * (share * part.rng.uniform(0.72, 1.12) if share < 1 else 1.0)
        rows = max(2, round(tall / 0.5))
        with part.along(c, a):
            long = math.dist(a, c)
            for k in range(rows):
                part.box(long / 2, 0, tall * k / rows, long + 0.05, 0.44 - (k % 2) * 0.03, tall / rows - 0.01, p.BRICKS, bevel=0.0)


def _door(b):
    """A low hole for the grain, with boards that slide up, and a thick foot around the wall."""
    y = CY - R
    b.box(CX, y + 0.24, 1.45, 1.7, 0.52, H - 1.48, p.MUD, bevel=0.0, bottom=True)
    with b.indoors():
        b.box(CX, y + 0.24, H - 0.03, 1.7, 0.46, 0.036, p.CUT, bevel=0.0)
    for side in (-1, 1):
        b.box(CX + side * 0.62, y + 0.14, 0, 0.2, 0.62, 1.46, p.CEDAR, bevel=0.0)
    b.box(CX, y + 0.12, 1.42, 1.66, 0.7, 0.17, p.CEDAR, bevel=0.024, bottom=True)
    for k in range(4):
        b.box(CX, y + 0.2, 0.26 + k * 0.2, 1.08, 0.07, 0.19, p.PALE_WOOD, bevel=0.0, bottom=True)
    b.box(CX, y - 0.1, 0, 1.5, 0.75, 0.14, p.STONE, bevel=0.03)
    goods.heap(b, CX, y - 0.02, 0.14, 0.95, 0.4, 0.2)
    # Flat posts stand around the wall, as on each large house of this people.
    for angle in (-116, -64, 78, 104, 130, 156, 182, 208):
        with b.placed(*at(angle, R), turn=angle):
            b.box(0, 0, 0, 0.34, 0.6, H - 0.05, p.PLASTER, bevel=0.024)
    walls.yard_wall(b, [at(74 + 177 * k / 14, R + 0.05) for k in range(15)], 0.5, thick=0.6, step=9)


def _stair(b):
    """Solid steps of mud follow the wall up to the edge of the dome."""
    count = 14
    for k in range(count):
        angle = START + (END - START) * (k + 0.5) / count
        wide = math.radians((END - START) / count) * (R + 0.75)
        with b.placed(*at(angle, R + 0.3), turn=angle + 90):
            b.box(0, 0, 0, wide + 0.03, 1.0, (H - 0.1) * (k + 1) / count, p.MUD_PALE if k % 2 else p.MUD, bevel=0.0)


def _measure(part, x, y):
    """A box of cedar with a known size, full of grain, and its flat stick."""
    part.box(x, y, 0.02, 0.8, 0.6, 0.42, p.CEDAR, bevel=0.0)
    for side in (-1, 1):
        part.box(x + side * 0.41, y, 0.02, 0.07, 0.66, 0.5, p.DARK_CEDAR, bevel=0.0)
    goods.heap(part, x, y, 0.43, 0.72, 0.52, 0.16)
    part.beam((x - 0.3, y - 0.42, 0.05), (x + 0.6, y - 0.5, 0.05), 0.06, 0.05, p.PALE_WOOD)


def _roof(r):
    r.lathe(CX, CY, 0, DOME, lambda i, _s: r.pick(p.EAVE if i < 2 else p.MUD, 0.02), sides=20, crease={1}, top=False)
    r.lathe(CX, CY, H + 2.88, [(0.55, 0), (0.55, 0.14), (0.42, 0.2), (0.42, 0.34), (0.2, 0.42)], p.MUD_PALE, sides=10, smooth=False)
    # A ladder leads from the top of the stair to the high hatch, where the grain goes in.
    angle, sill = END - 4, H + 1.45
    ground.ladder(r, (*at(angle, 3.86), H - 0.17), (*at(angle, 2.92), sill + 0.35), 0.5, 7)
    with r.placed(*at(angle, 2.3), sill, turn=angle + 90):
        r.box(0, 0, -0.14, 1.05, 1.0, 1.1, p.PLASTER, bevel=0.05)
        r.box(0, -0.5, 0.06, 0.66, 0.08, 0.72, p.CEDAR, bevel=0.0, bottom=True)
        for level in (0.2, 0.55):
            r.box(0, -0.54, level, 0.6, 0.06, 0.07, p.BRONZE, bevel=0.0, bottom=True)
    # The ends of beams under the edge. The stair needs its own side free.
    for k in range(15):
        a = 74 + 218 * k / 14
        with r.placed(*at(a, R + 0.2), turn=a):
            r.box(0.1, 0, H - 0.17, 0.6, 0.17, 0.15, p.CEDAR, bevel=0.0, bottom=True)
    x0, y0, x1, y1 = -5.7, 0.2, -2.15, 3.9
    roofs.flat(r, x0, y0, x1, y1, OH, (1, 0, 1, 1))
    columns.beam(r, (x0, PORCH), (x1, PORCH), 2.41, 0.2, 0.17)
    for k in range(5):
        r.beam((x0 + 0.25 + k * 0.76, PORCH - 0.35, 2.64), (x0 + 0.25 + k * 0.76, y0, 2.64), 0.1, 0.1, p.CEDAR)
    roofs.floor(r, x0 - 0.1, PORCH - 0.45, x1 + 0.1, y0 - 0.44, 2.79, p.REED, 0.5)
    r.box((x0 + x1) / 2, (PORCH + y0) / 2 - 0.45, 2.69, x1 - x0 + 0.24, y0 - PORCH + 0.02, 0.09, p.REED[1], bevel=0.0, bottom=True)
    for k in range(3):
        goods.jar(r, -5.2 + k * 0.6, 3.5, OH + roofs.UP, 0.7, color=p.CLAY if k % 2 else None)
    goods.rug(r, -2.95, 2.1, OH + roofs.UP, 1.0, 1.8, signs=2)
    r.box(-4.5, 1.7, OH + roofs.UP, 1.5, 1.7, 0.05, p.REED, bevel=0.0)
    goods.heap(r, -4.5, 1.7, OH + roofs.UP + 0.05, 1.2, 1.5, 0.16)


def _rooms(i):
    i.lathe(CX, CY, 1.12, [(R - 0.46, 0), (R * 0.6, 0.34), (R * 0.28, 0.66), (0.12, 0.78)], p.GRAIN, sides=16, wobble=0.015)
    goods.basket(i, CX - 0.8, CY - 0.8, 1.68, 0.55, fill=[p.GRAIN[0]], count=0)
    i.beam((CX + 0.5, CY - 1.3, 1.66), (CX + 1.3, CY - 0.2, 1.72), 0.05, 0.05, p.PALE_WOOD)  # a shovel
    i.beam((CX + 0.5, CY - 1.3, 1.66), (CX + 0.32, CY - 1.55, 1.63), 0.3, 0.05, p.PALE_WOOD)
    goods.tablets(i, -4.95, 2.4, F, turn=90, w=1.7)
    for k in range(3):
        goods.jar(i, -4.4 + k * 0.72, 3.2, F, 0.85)
    goods.sack(i, -2.95, 1.05, F, 0.6)
    goods.basket(i, -2.9, 1.75, F, 0.5, fill=[p.GRAIN[0]], count=0)
    goods.stool(i, -4.0, 1.5, F, turn=15)


def _site(parts):
    one, two, three = parts
    ground.marked(one, -5.7, -2.6, 4.9, 4.2, [(-5.4, PORCH), (-2.45, PORCH)], 0.1, bricks=(-5.3, 1.1), pile=(-4.7, 3.1), pit=(-3.9, -0.4))
    one.lathe(CX, CY, 0.02, [(R + 0.1, 0), (R + 0.05, 0.2), (R - 0.5, 0.2), (R - 0.55, 0)], p.STONE, sides=20, smooth=False, top=False)
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, ground.around(-5.7, -3.2, 4.9, 4.2, 0.4), 0.02)
        ground.inside(part, *OFFICE[0], *OFFICE[2])
        _ring(part, H, share, brick=True)
        ground.brick_walls(part, OFFICE, OH, share, [(0, 1.2, 2.3)])
        for x in (-5.4, -2.45):
            (columns.column(part, x, PORCH, 0.03, 2.3, 0.1, sides=8) if share == 1 else columns.base(part, x, PORCH, 0.03, 0.1))
    ground.heaps(two, -1.9, -3.7)
    # The dome grows in rings, with no wood under it.
    for k, (radius, z) in enumerate(((3.18, H), (3.02, H + 0.3), (2.8, H + 0.6))):
        three.lathe(CX, CY, z, [(radius, 0), (radius - 0.03, 0.31), (radius - 0.42, 0.31), (radius - 0.45, 0)], p.BRICKS, sides=20, smooth=False, top=False, wobble=0.006)
    _stair(three)
    ground.beams(three, -5.7, 0.2, -2.15, 3.9, OH)
