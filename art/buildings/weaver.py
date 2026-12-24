"""The weaver: a wide door shows the loom to the street, and long cloths in the colors of wool dry beside the house."""

import math

from kit import furniture, palette as c, props, roofs, stages, walls

X0, X1, Y0, Y1, H = -4.5, 1.9, -2.3, 3.3, 3.0
F = 0.12
CLOTHS = [c.RED, c.TEAL, c.YELLOW, c.LINEN, c.BLUE, c.rgb("8E5A6B")]
WOOL = [c.rgb("F1E8D4"), c.rgb("E6D9BE"), c.rgb("F7F0E0")]


def build(m):
    b = m.body
    furniture.ground(b, [(-5.0, -3.6), (-1, -4.2), (3.0, -4.1), (5.2, -3.3), (5.3, 1), (5.0, 3.6), (1.5, 3.7), (-4.9, 3.7), (-5.2, 0)], 0.02)
    corners = walls.rectangle(X0, Y0, X1, Y1)
    plaster = [(0.95, c.BLUE), (1.06, c.WHITE), (9, c.CREAM)]
    wide = walls.gap(2.15, 2.7, 2.25, 0.12)
    front = [wide, walls.window(5.05, 0.85, 1.0, 1.15, shutter=c.RED)]
    right = [walls.door(1.35, 1.05, 2.05, color=c.PALE_WOOD, trim=c.WOOD), walls.window(4.0, 0.8, 0.9, 1.35, shutter=c.RED)]
    back = [walls.window(1.6, 0.8, 0.9, 1.35, shutter=c.RED), walls.window(4.8, 0.8, 0.9, 1.35, shutter=c.RED)]
    walls.enclosure(b, corners, H, [front, right, back, [walls.window(2.8, 0.8, 0.9, 1.35, shutter=c.RED)]], plaster, [(9, c.WHITE)])
    walls.plinth(b, corners, 0.26, skip=[(0, 0.7, 3.6), (1, 0.7, 2.0)])
    walls.quoins(b, corners, H, (0, 1, 2, 3), color=c.BRICK, rise=0.45, bevel=0.0)
    for i, u, z in ((0, 4.1, 1.9), (1, 2.6, 1.7), (3, 1.4, 1.6), (2, 3.2, 1.8)):
        walls.bricks(b, corners[i], corners[(i + 1) % 4], u, z)
    roofs.hip_roof(m.roof, X0, Y0, X1, Y1, H, 1.65, col=0.52, row=0.68)
    _front(b)
    _line(b)
    _vats(b)
    with b.indoors():
        furniture.boards(b, X0 + 0.2, Y0 + 0.2, X1 - 0.2, Y1 - 0.2, F, 0.45)
    _loom(m.interior)
    _things(m.interior)
    m.marker("Door", X0 + 2.15, Y0 - 1.0, 0)
    m.work((-2.35, 0.62, F, 180), (0.25, -0.3, F, 60))
    m.marker("Store", 0.4, 1.6, F)
    m.marker("StockWool_2x2x1", 0.82, 2.2, 0.13)
    m.marker("StockClothes_2x2x1", -0.45, 2.2, 0.13)
    stages.brick_site(m, stages.Shape(corners, H, 1.65, door=(0, 2.15)))


def _front(b):
    """The wooden frame of the wide door, its step, and a sign: a red cloak on a rod."""
    x = X0 + 2.15
    for side in (-1, 1):
        b.box(x + side * 1.38, Y0 + 0.06, F, 0.16, 0.44, 2.25, c.WOOD, bevel=0.0)
    b.box(x, Y0 + 0.05, F + 2.2, 3.1, 0.5, 0.2, c.DARK_WOOD, bevel=0.03, bottom=True)
    b.box(x, Y0 - 0.3, 0, 2.9, 0.62, 0.115, c.STONE, bevel=0.03)
    b.beam((0.5, Y0 + 0.05, 2.62), (0.5, Y0 - 1.0, 2.62), 0.07, 0.08, c.DARK_WOOD)
    with b.placed(0.5, Y0 - 0.58, 0, turn=90):
        cloth(b, 0, 0, 2.6, 0.66, 1.15, c.RED, c.YELLOW)
    furniture.bench(b, 0.75, Y0 - 0.42, 0.02, 1.5)
    folded(b, 0.4, Y0 - 0.42, 0.47, 4)
    folded(b, 1.05, Y0 - 0.42, 0.47, 3, shift=2)
    props.basket(b, X0 + 0.25, Y0 - 0.45, 0.02, 0.62)
    b.lump(X0 + 0.25, Y0 - 0.45, 0.2, (0.56, 0.56, 0.34), WOOL, sides=8, rough=0.12, smooth=True, small=True)
    props.potted(b, X0 + 0.95, Y0 - 0.35, 0.02, 0.4)


def _line(b):
    """Cloths over two high rods in the yard. They tell the work from far."""
    poles = [(3.0, -2.9), (3.0, 1.0), (4.6, -2.9), (4.6, 1.0)]
    for x, y in poles:
        b.rod((x, y, 0), (x, y, 2.45), 0.07, c.WOOD, sides=6)
        b.box(x, y, 0, 0.3, 0.3, 0.16, c.STONE, bevel=0.03)
    for x in (3.0, 4.6):
        b.rod((x, -3.15, 2.4), (x, 1.25, 2.4), 0.045, c.PALE_WOOD, sides=5)
    for y in (-2.9, 1.0):
        b.beam((3.0, y, 2.28), (4.6, y, 2.28), 0.06, 0.08, c.WOOD)
    looks = [
        (3.0, [(-2.2, 0.95, 1.55, 0, 3), (-1.05, 1.0, 1.75, 3, 1), (0.2, 1.05, 1.5, 1, 3)]),
        (4.6, [(-2.15, 1.0, 1.7, 2, 0), (-0.95, 0.95, 1.45, 4, 3), (0.2, 1.0, 1.65, 5, 2)]),
    ]
    for x, cloths in looks:
        with b.placed(x, 0, 0, turn=90):
            for y, wide, long, tone, edge in cloths:
                cloth(b, y, 0, 2.44, wide, long, CLOTHS[tone], CLOTHS[edge])


def cloth(part, x, y, top, wide, long, color, edge, nx=4, nz=5):
    """A cloth that hangs in soft folds, with a stripe above its lower edge."""
    r = part.rng
    folds = [0.045 * math.sin(k * 2.1 + r.uniform(0, 1.2)) for k in range(nx + 1)]
    shade, line = part.pick(color, 0.03), part.pick(edge, 0.03)
    ends = [0.0, 0.3, 0.6, 0.78, 0.88, 1.0][: nz + 1]
    with part.solid():
        for k in range(nx):
            for j in range(nz):
                tone = line if j == nz - 2 else shade
                a, d = x - wide / 2 + wide * k / nx, x - wide / 2 + wide * (k + 1) / nx
                hi, lo = ends[j], ends[j + 1]
                quad = [(a, y - 0.02 + folds[k] * lo, top - long * lo), (d, y - 0.02 + folds[k + 1] * lo, top - long * lo), (d, y - 0.02 + folds[k + 1] * hi, top - long * hi), (a, y - 0.02 + folds[k] * hi, top - long * hi)]
                part.face(quad, tone)
                part.face([(u, v + 0.04, w) for u, v, w in quad][::-1], tuple(value * 0.92 for value in tone))


def folded(part, x, y, z, count, shift=0):
    """Clothes that lie on each other."""
    for n in range(count):
        part.box(x, y, z + n * 0.075, 0.46 - 0.03 * (n % 2), 0.32 - 0.02 * (n % 3), 0.065, CLOTHS[(n + shift) % 6], bevel=0.0)


def _vats(b):
    """Two vats with color, behind the cloths."""
    for x, y, size, tone in ((3.15, 2.35, 0.62, c.RED), (4.4, 2.5, 0.54, c.TEAL)):
        b.lathe(x, y, 0.02, [(size * 0.9, 0), (size, size * 0.95), (size * 0.86, size * 0.98)], lambda _r, k: c.WOOD[k % 3], sides=11, smooth=False, top=False)
        b.lathe(x, y, 0.02 + size * 0.8, [(size * 0.88, 0), (0.05, 0.01)], tone, sides=11)
    b.beam((3.0, 2.0, 0.42), (3.42, 2.9, 1.2), 0.05, 0.05, c.PALE_WOOD)
    props.amphora(b, 2.35, 2.95, 0.02, 0.8)


def _loom(i):
    """The Roman loom: threads hang from a beam, and clay weights pull them down. The cloth grows from the top."""
    x, y, wide, high = -2.35, 1.75, 2.3, 2.1
    for side in (-1, 1):
        k = x + side * wide / 2
        i.beam((k, y - 0.1, F), (k, y + 0.42, F + high), 0.12, 0.12, c.WOOD)
        i.beam((k, y + 0.42, F + high - 0.06), (k, y + 0.62, F), 0.08, 0.08, c.WOOD)
        i.beam((k, y + 0.14, F + 0.95), (k, y - 0.2, F + 1.0), 0.06, 0.06, c.PALE_WOOD)
    top = y + 0.36
    i.rod((x - wide / 2 - 0.16, top, F + high), (x + wide / 2 + 0.16, top, F + high), 0.08, c.PALE_WOOD, sides=7)
    cloth(i, x, top - 0.11, F + high, 1.7, 0.95, c.RED, c.YELLOW)
    i.rod((x - wide / 2 - 0.1, y - 0.2, F + 1.0), (x + wide / 2 + 0.1, y - 0.2, F + 1.0), 0.032, c.PALE_WOOD, sides=5)
    for k in range(16):
        u = x - 0.82 + 1.64 * k / 15
        i.beam((u, y + 0.04, F + 0.26), (u, top - 0.12, F + high - 0.94), 0.026, 0.016, c.LINEN, up=(0, 1, 0), ends=False)
        i.box(u, y + 0.04, F + 0.09 + (k % 2) * 0.03, 0.085, 0.1, 0.19, c.CLAY, bevel=0.0, taper=0.62, bottom=True)


def _things(i):
    # A place to spin at the window, with wool and yarn.
    furniture.stool(i, 0.95, -0.75, F)
    basket = (1.3, -1.45, F)
    i.lathe(*basket, [(0.22, 0), (0.29, 0.25), (0.3, 0.31)], c.STRAW[1], sides=9, smooth=False, top=False)
    i.lump(basket[0], basket[1], F + 0.18, (0.55, 0.55, 0.3), WOOL, sides=8, rough=0.12, smooth=True, small=True)
    # Yarn in all colors on the back wall, and a shelf with finished clothes.
    i.rod((-0.7, Y1 - 0.42, 1.95), (1.35, Y1 - 0.42, 1.95), 0.03, c.WOOD, sides=5)
    for x in (-0.6, 1.25):
        i.beam((x, Y1 - 0.26, 1.93), (x, Y1 - 0.46, 1.93), 0.05, 0.05, c.WOOD)
    for k, tone in enumerate(CLOTHS):
        i.lathe(-0.42 + k * 0.32, Y1 - 0.42, 1.44, [(0.04, 0), (0.09, 0.1), (0.07, 0.38), (0.045, 0.54)], i.pick(tone, 0.04), sides=6)
    furniture.shelf(i, X0 + 0.5, -0.6, F, w=1.5, h=1.7, rows=4, turn=90, goods=lambda p, x, y, z: p.box(x, y, z, 0.27, 0.24, 0.15, CLOTHS, bevel=0.0))
    furniture.rug(i, -2.35, -0.55, F, 1.7, 1.1, color=c.TEAL, inner=c.LINEN)
