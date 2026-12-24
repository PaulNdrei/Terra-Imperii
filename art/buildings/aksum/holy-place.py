"""The older faith: a stepped platform under the open sky, with standing stones, and the throne of a victory for a god."""

import math

from shared import goods, ground, palette as p, plants, roofs, stones, walls

TOP = 0.9
A, B, C = 5.2, 4.75, 2.9  # the corners of the platform stand out from its sides
CORNERS = [(-A, -A), (-C, -A), (-C, -B), (C, -B), (C, -A), (A, -A), (A, -C), (B, -C), (B, C), (A, C), (A, A), (C, A), (C, B), (-C, B), (-C, A), (-A, A), (-A, C), (-B, C), (-B, -C), (-A, -C)]
STEPS = [(0.72, 0.3), (0.38, 0.6), (0.05, TOP)]
# The rectangles that fill the outline: the middle, and two for each corner that stands out.
CORNER = [((C, A), (B, A)), ((B, A), (C, B))]
FLOOR = [(-B, -B, B, B)] + [(*(min(s * u for u in x), min(t * v for v in y)), *(max(s * u for u in x), max(t * v for v in y))) for s in (-1, 1) for t in (-1, 1) for x, y in CORNER]
THRONE = (2.75, -0.9)
FRONT = -B - 0.05


def build(m):
    b = m.body
    _platform(b)
    _stones(b)
    # The holy tree grows in a ring of stones.
    ground.dry_wall(b, [(-3.4 + math.cos(k * 0.785) * 0.85, -2.7 + math.sin(k * 0.785) * 0.85) for k in range(8)], 0.36, 0.3, rows=1, z=TOP, closed=True)
    b.lathe(-3.4, -2.7, TOP, [(0.76, 0.22), (0.1, 0.27)], p.SOIL, sides=8, smooth=False)
    plants.olive(b, -3.4, -2.7, TOP + 0.2, 3.1, 2.4, seed=5)
    x, y = THRONE
    stones.throne(b, x, y, TOP)
    stones.slab(b, x - 1.95, y + 0.45, TOP, 0.95, 1.9)
    _canopy(m.roof)
    _gifts(m.interior)
    m.marker("Door", 0, FRONT - 2.3, 0)
    m.work((0, 0.75, TOP, 180), (2.75, -2.75, TOP, 180), (-2.6, 0.45, TOP, 180))
    m.marker("Store", -0.9, -3.3, TOP)
    _site(m.stages)


def _platform(part):
    ground.yard(part, [(-5.6, -5.8), (-1.8, -7.3), (1.8, -7.3), (5.6, -5.8), (6.0, 0), (5.6, 5.8), (-5.6, 5.8), (-6.0, 0)], 0.02, soft=1)
    walls.foot(part, CORNERS, STEPS, stone=0.95)
    for place in FLOOR:
        ground.flags(part, *place, TOP + 0.012, 0.95)
    ground.stair(part, 0, FRONT - 1.62, 90, 2.9, TOP, 5, run=0.33, color=p.PALE_GRAY, bevel=0.026)
    for s in (-1, 1):
        part.box(s * 1.72, FRONT - 0.72, 0, 0.5, 1.75, 0.62, p.GRAY, bevel=0.03)
        part.box(s * 1.72, FRONT - 0.72, 0.615, 0.6, 1.85, 0.11, p.PALE_GRAY, bevel=0.03, bottom=True)


def _stones(b):
    z = TOP - 0.02
    stones.stela(b, 0, 2.9, z, 6.3, 1.3, 0.62, bands=2, sign=True)
    stones.plate(b, 0, 2.05, TOP, 1.9, 1.15, 3)
    stones.stela(b, -2.3, 3.1, z, 4.5, 1.0, 0.5, turn=4)
    stones.plate(b, -2.3, 2.35, TOP, 1.4, 1.0, 2, turn=4)
    stones.stela(b, 2.25, 3.2, z, 3.7, 0.92, 0.48, turn=-5, sign=True)
    stones.plate(b, 2.2, 2.5, TOP, 1.3, 0.95, 1, turn=-5)
    # The oldest ones are rough, as the rock gave them, and they lean.
    stones.stela(b, -4.1, 2.2, z, 2.7, 0.85, 0.5, turn=24, lean=5, smooth=False)
    stones.stela(b, 4.1, 2.4, z, 2.2, 0.8, 0.46, turn=-30, lean=-4, smooth=False)
    stones.stela(b, -4.25, 0.35, z, 1.6, 0.62, 0.42, turn=60, lean=-3, smooth=False)


def _canopy(r):
    """A roof of beams on the four posts of the throne."""
    x, y = THRONE
    corners = walls.rectangle(x - 1.15, y - 0.96, x + 1.15, y + 0.96)
    z = TOP + 0.475 + 1.75
    roofs.flat(r, [(*corners[0], *corners[2])], corners, z, heads=0.55, out=0.22, slab=0.7)
    for s in (-1, 1):
        r.box(x, y + s * 0.97, z + roofs.UP - 0.03, 2.3, 0.12, 0.14, p.BEAM, bevel=0.0)
        r.box(x + s * 1.12, y, z + roofs.UP - 0.03, 0.12, 1.84, 0.13, p.BEAM, bevel=0.0)


def _gifts(i):
    for x, y in ((-0.95, 0.95), (0.95, 0.95)):
        goods.burner(i, x, y, TOP + 0.012, 0.85)
    goods.basket(i, -1.4, 1.35, TOP + 0.012, 0.42, fill=p.GRAIN[0])
    goods.jar(i, -3.0, 1.55, TOP + 0.012, 0.62)
    goods.breads(i, 1.65, 1.55, TOP + 0.012, 3, 0.46)
    goods.pot(i, 2.45, 1.6, TOP + 0.012, 0.3, color=p.CLAY, fill=p.LENTILS)
    goods.basket(i, 0.35, 1.12, TOP + 0.012, 0.36, lid=True)
    goods.mat(i, -0.7, -0.15, TOP + 0.012, 1.5, 0.9)
    x, y = THRONE
    goods.burner(i, x - 0.85, y - 1.6, TOP + 0.012, 0.7)
    goods.burner(i, x + 0.85, y - 1.6, TOP + 0.012, 0.7)
    # The spear and the shield of the victory rest on the throne.
    goods.shield(i, x - 0.02, y - 0.02, TOP + 1.0, 0.6, tilt=-24)
    goods.spear(i, (x + 0.42, y - 0.28, TOP + 0.99), (x + 0.42, y + 0.46, TOP + 2.12))


def _site(parts):
    one, two, three = parts
    ground.marked(one, -A, -A, A, A, pile=(2.4, 1.8), beams=(-2.4, -1.4), out=0.7)
    ground.fill(one, FLOOR)
    walls.foot(one, CORNERS, STEPS[:1], stone=1.3, open=True)
    ground.stones(one, -2.4, 2.4, 9, p.GRAY)
    ground.yard(two, ground.around(-A, -A, A, A, 0.8), 0.02, soft=1)
    walls.foot(two, CORNERS, STEPS[:2], stone=1.2, open=True)
    ground.fill(two, FLOOR, 0.52)
    ground.stones(two, 2.6, -1.6, 11, p.GRAY, z=0.51)
    for k in range(5):
        two.rod((-1.0, -1.6 + k * 1.05, 0.62), (1.0, -1.6 + k * 1.05, 0.62), 0.11, p.BEAM, sides=7, end_color=p.PALE_WOOD[0])
    # The first stone waits on its rollers.
    with two.placed(0, 3.4, 0.98, tilt=90):
        stones.stela(two, 0, 0, 0, 6.3, 1.3, 0.5)
    _platform(three)
    stones.stela(three, -2.3, 3.1, TOP - 0.02, 4.5, 1.0, 0.5, turn=4)
    stones.stela(three, 2.25, 3.2, TOP - 0.02, 3.7, 0.92, 0.48, turn=-5)
    # A frame of beams holds the great stone while the workers raise it.
    with three.placed(0, 2.75, TOP, tilt=28):
        stones.stela(three, 0, 0, 0, 6.3, 1.3, 0.55)
    for s in (-1, 1):
        three.beam((s * 0.95, -0.35, TOP), (s * 0.95, 0.56, TOP + 3.75), 0.18, 0.18, p.BEAM)
        three.beam((s * 0.95, 2.6, TOP), (s * 0.95, 0.62, TOP + 3.32), 0.15, 0.15, p.BEAM)
    three.beam((-1.25, 0.47, TOP + 3.42), (1.25, 0.47, TOP + 3.42), 0.2, 0.2, p.BEAM)
    for s in (-1, 1):  # two ropes pull the stone up from behind
        three.beam((s * 0.42, 0.34, TOP + 5.06), (s * 1.3, 4.35, TOP + 0.3), 0.05, 0.05, p.ROPE, ends=False)
        three.rod((s * 1.3, 4.3, TOP - 0.02), (s * 1.34, 4.5, TOP + 0.55), 0.08, p.BEAM, sides=6, end_color=p.PALE_WOOD[0])
    x, y = THRONE
    stones.throne(three, x, y, TOP)
