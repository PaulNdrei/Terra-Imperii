"""The store: a low house of stone in a bank of earth, so that it stays cool. Seven jars stand in its floor up to the neck.

People carry the food in through the door, or let it down through the hatch in the roof.
"""

import math

from shared import goods, ground, palette as p, plants, roofs, walls

H, F, BANK = 2.3, 0.14, 0.46
X, Y0, Y1 = 3.4, -2.3, 3.1
CORNERS = walls.rectangle(-X, Y0, X, Y1)
HATCH = (0.35, 0.95)
JARS = [(-1.95, -1.0), (-1.95, 0.35), (1.95, -1.0), (1.95, 0.35), (-1.5, 2.0), (0.0, 2.0), (1.5, 2.0)]
STONES = p.RUBBLE + [p.GRAY[1]]
FILL = {1: p.TEFF[0], 4: p.GRAIN[0], 6: p.LENTILS}


def build(m):
    b = m.body
    ground.yard(b, [(-4.4, Y0), (-3.8, Y0 - 1.9), (0, Y0 - 2.5), (3.8, Y0 - 1.9), (4.4, Y0), (2.0, Y0 + 0.4), (-2.0, Y0 + 0.4)], 0.022)
    walls.enclosure(b, CORNERS, H, [[walls.door(X, 1.2, 1.95)], [], [], []], stones=STONES, beams=(1.0,), heads=0.85, inside=[(9, p.MUD_PALE)])
    b.box(0, Y0 - 0.28, 0, 1.9, 0.6, 0.1, p.FLAG, bevel=0.03)
    with b.indoors():
        roofs.floor(b, -X + 0.35, Y0 + 0.35, X - 0.35, Y1 - 0.35, F, p.FLOOR)
        for x0, y0, x1, y1 in ((-X + 0.4, Y0 + 0.4, -1.2, 1.25), (1.2, Y0 + 0.4, X - 0.4, 1.25), (-X + 0.4, 1.25, X - 0.4, Y1 - 0.4)):
            b.box((x0 + x1) / 2, (y0 + y1) / 2, F - 0.01, x1 - x0, y1 - y0, BANK, p.FLOOR, bevel=0.0)
    _bank(b)
    _front(b)
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", 0, Y0 - 1.9, 0)
    m.work((0, 0.55, F, 180), (-2.5, Y0 - 1.15, 0.022, 180))
    m.marker("Store", 0, -0.8, F)
    _site(m.stages)


def _bank(part, high=1.42, wide=1.75, grass=True, share=1.0):
    """Earth against three sides of the house. It begins low at the front."""
    path = [(-X, Y0 + 0.15, -1, 0, 0.12, 0.3), (-X, Y0 + 1.1, -1, 0, 0.8, 0.8), (-X, 0.9, -1, 0, 1, 1), (-X, Y1 - 0.35, -1, 0, 1, 1), (-X, Y1, -0.75, 0.75, 1, 1), (-X + 0.35, Y1, 0, 1, 1, 1)]
    path += [(0, Y1, 0, 1, 1.06, 1)] + [(-x, y, -a, c, h, w) for x, y, a, c, h, w in path[::-1]]
    ground.bank(part, path, high * share, wide, tufts=(2, 4, 7, 9) if grass else (), color=p.TURF if grass else p.EARTH)

def _front(b):
    """Five jars with stone lids wait beside the door, and an open one shows the harvest."""
    for k in range(5):
        goods.jar(b, 1.45 + (k % 3) * 0.72, Y0 - 0.55 - (k // 3) * 0.75, 0.02, 0.86 - 0.05 * (k % 2), lid=True, color=p.CLAY[k % 3])
    goods.sack(b, -1.5, Y0 - 0.55, 0.02, 0.66)
    goods.sack(b, -2.15, Y0 - 0.5, 0.02, 0.62, open_top=p.TEFF[1])
    goods.basket(b, -3.0, Y0 - 0.6, 0.02, 0.6, fill=p.GRAIN[0])


def _roof(r):
    roofs.flat(r, [(-X, Y0, X, Y1)], CORNERS, H, heads=0.68, spouts=((0, 0.75),))
    top = H + roofs.UP
    x, y = HATCH
    for s in (-1, 1):  # the rim of the hatch
        r.box(x + s * 0.62, y, top - 0.02, 0.2, 1.44, 0.3, p.GRAY, bevel=0.03)
        r.box(x, y + s * 0.62, top - 0.02, 1.02, 0.2, 0.28, p.GRAY, bevel=0.03)
    r.box(x, y, top, 1.04, 1.04, 0.02, p.SOOT, bevel=0.0)
    for k in range(3):  # the cover lies beside it
        r.box(x + 1.55, y + (k - 1) * 0.36, top, 1.08, 0.35, 0.06, p.WOOD, bevel=0.0)
    for s in (-0.34, 0.34):
        r.box(x + 1.55 + s, y, top + 0.055, 0.1, 1.04, 0.06, p.BEAM, bevel=0.0)
    # Three poles over the hatch carry the rope with the next jar.
    head = (x, y, top + 2.0)
    for a in (100, 215, 330):
        t = math.radians(a)
        r.rod((x + math.cos(t) * 1.08, y + math.sin(t) * 1.08, top - 0.02), (x - math.cos(t) * 0.1, y - math.sin(t) * 0.1, top + 2.16), 0.05, p.STICKS, sides=6, end_color=p.PALE_WOOD[0])
    r.rod((x, y, top + 1.9), (x, y, top + 2.03), 0.12, p.ROPE, sides=7)
    r.beam((x, y, top + 1.16), head, 0.035, 0.035, p.ROPE, ends=False)
    goods.jar(r, x, y, top + 0.5, 0.68, color=p.CLAY[2])
    for s in (-1, 1):  # the rope holds the jar under its neck
        r.beam((x + s * 0.13, y, top + 1.02), (x, y, top + 1.22), 0.03, 0.03, p.ROPE, ends=False)
    r.lathe(x, y, top + 0.98, [(0.13, 0), (0.15, 0.03), (0.13, 0.06)], p.ROPE, sides=8, top=False)
    goods.jar(r, -1.05, 1.75, top, 0.7, lid=True)
    goods.jar(r, -1.6, 1.35, top, 0.62, lid=True, color=p.CLAY[1])
    goods.mat(r, -1.9, -0.75, top, 1.7, 1.3, stripe=p.BLUE)
    goods.heap(r, -1.9, -0.75, top + 0.02, 1.2, 0.85, 0.14, p.LENTILS)
    ground.ladder(r, (-X - 0.9, 1.35, 0.84), (-X - 0.2, 1.35, top + 0.62), 0.46, 7)


def _rooms(i):
    z = F + BANK - 0.012
    for k, (x, y) in enumerate(JARS):
        shade = i.pick(p.CLAY)
        # The body of the jar is under the earth. A ring of clay lies around its shoulder.
        i.lathe(x, y, z, [(0.52, 0), (0.46, 0.05), (0.42, 0.055)], p.MUD_DARK, sides=11, smooth=False, top=False)
        i.lathe(x, y, z, [(0.43, 0), (0.36, 0.12), (0.25, 0.2), (0.24, 0.3), (0.3, 0.36)], lambda *_, shade=shade: shade, sides=11, top=False)
        if k in FILL:
            i.lathe(x, y, z + 0.345, [(0.295, 0), (0.06, 0.07)], FILL[k], sides=11, smooth=False)
        else:
            i.lathe(x, y, z + 0.355, [(0.36, 0), (0.38, 0.05), (0.33, 0.085)], p.GRAY, sides=8, smooth=False, wobble=0.04, bottom=True)
    i.lathe(-1.95, 1.18, z, [(0.36, 0), (0.38, 0.05), (0.33, 0.085)], p.GRAY, sides=8, smooth=False, wobble=0.04)
    goods.pot(i, -1.35, 0.95, z, 0.26, color=p.CLAY)
    goods.basket(i, 2.62, -0.35, z, 0.42)
    goods.basket(i, 0.72, 1.35, z, 0.4, lid=True)
    goods.sack(i, -2.55, -1.55, z, 0.52)
    i.beam((-2.68, -0.36, z), (-2.95, -0.36, 1.95), 0.05, 0.05, p.PALE_WOOD)  # a stick to measure the jars
    goods.stool(i, 0.72, -1.3, F, turn=40)


def _site(parts):
    one, two, three = parts
    # The stones and the beams wait before the house, because the pits need its floor.
    ground.marked(one, -X, Y0, X, Y1, pile=(1.9, Y0 - 1.0), beams=(-1.7, Y0 - 1.0), out=1.75, turn=0)
    for x, y in JARS:  # first come the pits for the jars
        one.lathe(x, y, 0.03, [(0.66, 0), (0.56, 0.17), (0.42, 0.17), (0.36, 0.03)], p.EARTH, sides=10, smooth=False, top=False, wobble=0.04)
        one.lathe(x, y, 0.035, [(0.4, 0.0), (0.05, 0.004)], p.SOIL[0], sides=10)
    for part, share in ((two, 0.55), (three, 1.0)):
        ground.yard(part, ground.around(-X, Y0, X, Y1, 0.6), 0.02)
        ground.inside(part, -X, Y0, X, Y1)
        ground.layers(part, CORNERS, H, share, [(0, X - 0.62, X + 0.62)], row=0.36, wood=(1.0,), color=STONES)
        _bank(part, share=share * 0.7, grass=False)
        for x, y in JARS:
            goods.jar(part, x, y, 0.03, 0.95, lid=share == 1)
    ground.heaps(two, -0.3, -0.6)
    three.box(0, Y0 + 0.21, H - 0.32, 1.9, 0.42, 0.31, p.BEAM, bevel=0.0, bottom=True)
    ground.beams(three, -X, Y0, X, Y1, H, share=0.4)
