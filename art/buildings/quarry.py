"""The quarry: a cut rock with steps, a crane, blocks on a sledge and a shed for the tools."""

import math

from kit import furniture, palette as c, props, roofs, stages

SHED = (-5.2, -2.2, -2.6, -0.3)


def build(m):
    b = m.body
    furniture.ground(b, [(-5.6, -3.6), (-1.0, -4.7), (4.2, -4.4), (5.9, -1.5), (5.8, 3.0), (3, 5.0), (-3, 5.0), (-5.9, 2.6), (-6.0, -1.0)], 0.02, color=c.ROCK[2])
    _rock(b)
    _crane(b)
    _blocks(b)
    _shed(m)
    m.marker("Door", 0.2, -4.6, 0)
    m.work((-1.2, 1.15, 0.02, 180), (1.6, 0.85, 0.02, 180), (3.9, -2.6, 0.02, 90), (-0.6, -2.15, 0.02, 180), (-3.7, -1.4, 0.02))
    m.marker("Store", 1.7, -3.2, 0.02)
    stages.site(m, -4.5, -2.5, 4.5, 2.5, 1.7, rise=1.1)


def _rock(b):
    """Benches of cut stone. The wild top of the hill has rough rocks and grass."""
    r = b.rng
    benches = ((-4.9, 1.75, 1.15, 0), (-4.4, 2.75, 1.05, 1.1), (-3.6, 3.7, 1.0, 2.1))
    for n, (x, front, tall, z) in enumerate(benches):
        right = (4.9, 4.4, 2.9)[n]
        while x < right:
            w = r.uniform(1.05, 1.75)
            back = 5.0
            inset = r.uniform(-0.12, 0.22) if r.random() < 0.75 else 0.6
            depth = back - front - inset
            b.box(x + w / 2, front + inset + depth / 2, z, w - 0.03, depth, tall * r.uniform(0.93, 1.06), c.ROCK, bevel=0.07, jitter=0.045)
            for k in range(3):
                # Lines of the chisel on the fresh face.
                b.box(x + w * (0.25 + 0.25 * k), front + inset - 0.012, z + tall * 0.2, 0.05, 0.05, tall * 0.55, c.ROCK[3], bevel=0.0)
            x += w
    for x, y, z, s in ((-4.7, 4.3, 0.9, 1.9), (4.6, 4.2, 0.8, 2.1), (3.5, 4.5, 2.0, 1.6), (-3.6, 4.6, 2.0, 1.7), (-1.5, 4.7, 3.0, 1.6), (1.4, 4.75, 3.0, 1.9), (5.3, 2.7, 0, 1.5), (-5.4, 2.6, 0, 1.4)):
        b.lump(x, y, z, (s, s * 0.85, s * 0.72), c.ROCK, sides=7, rough=0.2)
    for x, y, z, s in ((-2.6, 4.75, 3.1, 0.7), (0.3, 4.7, 3.1, 0.8), (4.2, 3.6, 2.15, 0.6), (-4.7, 3.4, 2.1, 0.6), (5.6, 3.6, 0, 0.8), (-5.8, 3.4, 0, 0.8)):
        props.bush(b, x, y, z, s)
    # A block that is half free: wooden wedges in a cut line.
    for k in range(5):
        b.box(-1.9 + k * 0.33, 2.15, 1.15, 0.11, 0.1, 0.2, c.PALE_WOOD, bevel=0.0)


def _crane(b):
    """Two long legs, a rope with a block, and a wheel to pull it."""
    top = (1.5, -0.35, 4.7)
    for x in (0.35, 2.65):
        b.beam((x, 0.75, 0), (top[0] + (x - 1.5) * 0.12, top[1], top[2]), 0.19, 0.19, c.WOOD, bevel=0.03, up=(1, 0, 0))
        b.box(x, 0.75, 0, 0.5, 0.5, 0.16, c.STONE, bevel=0.03)
    for t in (0.3, 0.62):
        half = 1.15 * (1 - t) + 0.14 * t
        y, z = 0.75 + (top[1] - 0.75) * t, top[2] * t
        b.beam((1.5 - half - 0.12, y, z), (1.5 + half + 0.12, y, z), 0.12, 0.13, c.WOOD)
    b.beam((1.12, top[1], top[2]), (1.88, top[1], top[2]), 0.2, 0.2, c.DARK_WOOD, bevel=0.03)
    b.beam((1.5, top[1] + 0.05, top[2]), (1.55, 3.4, 3.1), 0.035, 0.035, c.LINEN, ends=False)
    b.rod((1.38, top[1] - 0.12, 4.42), (1.62, top[1] - 0.12, 4.42), 0.15, c.PALE_WOOD, sides=8)
    for x in (-0.03, 0.05):
        b.beam((1.5 + x, top[1] - 0.2, 2.0), (1.5 + x, top[1] - 0.2, 4.4), 0.028, 0.028, c.LINEN, up=(0, 1, 0), ends=False)
    with b.placed(1.5, top[1] - 0.2, 1.12, turn=14):
        b.box(0, 0, 0, 0.95, 0.68, 0.62, c.BLOCK, bevel=0.045)
        b.face([(-0.43, 0.3, 0), (0.43, 0.3, 0), (0.43, -0.3, 0), (-0.43, -0.3, 0)], c.STONE[2])
        for x in (-0.25, 0.25):
            b.box(x, 0, -0.012, 0.05, 0.71, 0.65, c.LINEN, bevel=0.0, bottom=True)
        for side in (-1, 1):
            b.beam((side * 0.25, 0, 0.63), (0, 0, 0.95), 0.035, 0.035, c.LINEN)
    # The wheel of the winch stands beside the legs.
    with b.placed(3.35, 0.45, 1.0):
        rim = 0.92
        for side in (-0.2, 0.2):
            for k in range(12):
                p, q = _spoke(k, rim), _spoke(k + 1, rim)
                b.beam((side, *p), (side, *q), 0.08, 0.09, c.WOOD, up=(1, 0, 0), ends=False)
            for k in range(0, 12, 3):
                b.beam((side, 0, 0), (side, *_spoke(k, rim)), 0.06, 0.06, c.WOOD, up=(1, 0, 0), ends=False)
        for k in range(12):
            b.beam((-0.22, *_spoke(k, rim - 0.04)), (0.22, *_spoke(k, rim - 0.04)), 0.09, 0.05, c.PALE_WOOD)
        b.rod((-0.95, 0, 0), (0.45, 0, 0), 0.09, c.DARK_WOOD, sides=6)
        b.rod((-0.85, 0, 0), (-0.45, 0, 0), 0.14, c.LINEN, sides=8)
        for side in (-0.38, 0.38):
            b.beam((side, -0.6, -1.0), (side, 0, 0.12), 0.1, 0.1, c.WOOD, up=(1, 0, 0))
            b.beam((side, 0.6, -1.0), (side, 0, 0.12), 0.1, 0.1, c.WOOD, up=(1, 0, 0))


def _spoke(k, size):
    return (math.cos(k * math.tau / 12) * size, math.sin(k * math.tau / 12) * size)


def _blocks(b):
    # The sledge on rollers.
    with b.placed(3.0, -2.6, 0.02, turn=12):
        for k in range(4):
            b.rod((-0.62, -0.95 + k * 0.62, 0.09), (0.62, -0.95 + k * 0.62, 0.09), 0.09, c.PALE_WOOD, sides=7)
        for x in (-0.42, 0.42):
            b.beam((x, -1.35, 0.27), (x, 1.2, 0.27), 0.14, 0.17, c.WOOD, bevel=0.03)
        for y in (-0.8, 0, 0.8):
            b.box(0, y, 0.35, 1.05, 0.16, 0.07, c.WOOD, bevel=0.0)
        b.box(0, 0.05, 0.42, 0.86, 1.5, 0.72, c.BLOCK, bevel=0.05)
        b.beam((-0.42, -1.3, 0.3), (0, -2.0, 0.12), 0.035, 0.035, c.LINEN)
        b.beam((0.42, -1.3, 0.3), (0, -2.0, 0.12), 0.035, 0.035, c.LINEN)
    for x, y, z, turn in ((-0.4, -3.1, 0, 4), (0.75, -3.15, 0, -3), (0.2, -3.1, 0.62, 7), (4.7, 0.5, 0, 80)):
        with b.placed(x, y, z + 0.02, turn=turn):
            b.box(0, 0, 0, 1.05, 0.75, 0.61, c.BLOCK, bevel=0.045, jitter=0.012)
    r = b.rng
    for _ in range(16):
        s = r.uniform(0.14, 0.42)
        b.lump(r.uniform(-4.4, 4.6), r.uniform(0.7, 1.7), 0, (s, s, s * 0.7), c.ROCK, sides=5)


def _shed(m):
    x0, x1, y0, y1 = SHED
    b, i = m.body, m.interior
    for x in (x0, x1):
        furniture.post(b, x, y0, 0, 2.15, 0.16)
        furniture.post(b, x, y1, 0, 2.7, 0.16)
    for y, z in ((y0, 2.16), (y1, 2.7)):
        b.beam((x0 - 0.2, y, z), (x1 + 0.2, y, z), 0.14, 0.15, c.WOOD, bevel=0.03)
    for k in range(9):
        b.box(x0 + (x1 - x0) * (k + 0.5) / 9, y1 + 0.1, 0.05, (x1 - x0) / 9 - 0.025, 0.06, 2.4 + b.rng.uniform(-0.12, 0.1), c.WOOD, bevel=0.0)
    roofs.board_roof(m.roof, x0, y0, x1, y1, 2.26, 0.55, eave=0.5, side=0.3, board=0.36, color=c.PALE_WOOD)
    furniture.table(i, -4.2, -0.85, 0.02, 1.7, 0.65, 0.85)
    for k in range(4):
        i.box(-4.8 + k * 0.28, -0.85, 0.87, 0.05, 0.3, 0.04, c.IRON, bevel=0.0)
    for k, kind in enumerate(("pick", "pick", "hammer", "shovel")):
        props.tool(i, -3.05 + k * 0.28, -0.55, 0.02, kind, tilt=8, length=1.3)
    # A mason cuts a column drum.
    i.lathe(-3.0, -1.85, 0.02, [(0.42, 0), (0.42, 0.62), (0.38, 0.66)], c.BLOCK[0], sides=12)
    i.box(-2.95, -1.9, 0.69, 0.3, 0.1, 0.09, c.WOOD, bevel=0.02)
    props.basket(i, -4.85, -1.9, 0.02, 0.6, fill=c.ROCK)
    props.amphora(i, -4.9, -1.35, 0.02, 0.75)
    furniture.stool(i, -3.9, -1.9, 0.02)
