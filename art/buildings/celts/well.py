"""The well of a farm: a shaft of oak beams, a ring of stone, and a small roof of straw on four posts."""

import math

from shared import goods, ground, palette as p, thatch, walls

S = 0.78  # half of the width of the shaft, inside
POSTS = [(-1.1, -1.1), (1.1, -1.1), (1.1, 1.1), (-1.1, 1.1)]
H = 2.35


def build(m):
    b = m.body
    ground.yard(b, [(-2.9, -2.6), (0, -3.4), (2.9, -2.6), (3.2, 0), (2.7, 2.6), (0, 3.0), (-2.7, 2.6), (-3.1, 0)])
    _pavement(b)
    _shaft(b)
    _frame(b)
    _winch(b)
    _trough(b)
    goods.bucket(b, -0.95, -1.75, 0.09, 0.4)
    goods.bucket(b, -1.6, -2.2, 0.02, 0.36)
    goods.pot(b, 1.35, -2.0, 0.02, 0.5, band=p.CREAM)
    goods.pot(b, 1.85, -1.65, 0.02, 0.4)
    walls.fence(b, [(-2.95, 1.6), (-2.4, 2.45), (-0.6, 2.85)], 0.8, bay=0.75, row=0.2)
    for x, y, k in ((-2.35, 1.75, 0.5), (-1.5, 2.3, 0.42), (2.1, 2.0, 0.5)):
        b.lump(x, y, 0, (k * 1.3, k * 1.2, k), p.LEAF, sides=7, rough=0.2, vary=0.08)
    roof = _main()
    roof.straw(m.roof, 0.5)
    roof.cap(m.roof, 0.4)
    roof.boards(m.roof, p.RED, cross=0.05, wide=0.14)
    roof.rafters(m.roof, step=0.8)
    m.marker("Door", 0, -2.9, 0, 180)
    m.work((0, -1.5, 0.09, 180), (1.75, 0.35, 0.02, 90))
    m.marker("Store", -2.2, -0.5, 0.02)
    _site(m.stages, roof)


def _main():
    return thatch.Roof(-1.1, -1.1, 1.1, 1.1, H, pitch=1.15, eave=0.42, side=0.5, thick=0.2)


def _pavement(b):
    """Flat stones around the shaft, because the ground there is always wet."""
    for k in range(12):
        a = math.tau * k / 12
        b.lathe(math.cos(a) * 1.62, math.sin(a) * 1.62, 0, [(0.44, 0), (0.42, 0.06), (0.36, 0.09)], p.GRANITE, sides=6, smooth=False, wobble=0.08, spin=a)
    b.box(0, 0, 0, 2.45, 2.45, 0.07, p.GRANITE[3], bevel=0.0)


def _shaft(b, rows=3, ready=True):
    """Beams that lie over each other at the corners, as in a house of logs. A ring of stone closes the top."""
    for row in range(rows):
        z = 0.05 + row * 0.2
        for side in (-1, 1):
            shade = p.PALE_OAK if row % 2 else p.OAK
            b.box(0, side * (S + 0.09), z, 2 * S + 0.62, 0.17, 0.185, shade, bevel=0.0, bottom=True)
            b.box(side * (S + 0.09), 0, z + 0.1, 0.17, 2 * S + 0.62, 0.185, shade, bevel=0.0, bottom=True)
    if ready:
        for side in (-1, 1):
            for k in range(4):
                b.box(-0.69 + k * 0.46, side * 0.92, 0.63, 0.45, 0.34, 0.28, p.GRANITE, bevel=0.03, jitter=0.012)
            for k in range(3):
                b.box(side * 0.92, -0.49 + k * 0.49, 0.73, 0.34, 0.48, 0.2, p.GRANITE, bevel=0.03, jitter=0.012)
        # The water lies as low as the model can go, and it is dark. High water looks like a bath.
        for half, z, light in ((S, 0.1, 0.3), (S * 0.45, 0.112, 0.6)):
            b.face([(-half, -half, z), (half, -half, z), (half, half, z), (-half, half, z)], tuple(v * light for v in b.pick(p.WATER, 0)))


def _frame(b):
    for x, y in POSTS:
        b.rod((x, y, 0), (x, y, H), 0.1, p.OAK, sides=7, end_color=p.PALE_OAK[0])
        b.rod((x, y, 1.45), (x, y, 1.62), 0.115, p.RED, sides=7)
    for y in (-1.1, 1.1):
        b.beam((-1.5, y, H + 0.03), (1.5, y, H + 0.03), 0.14, 0.15, p.OAK)
    for x in (-1.1, 1.1):
        b.beam((x, -1.25, H - 0.62), (x, 1.25, H - 0.62), 0.11, 0.13, p.OAK)


def _winch(b):
    z = H - 0.49
    b.rod((-1.35, 0, z), (1.5, 0, z), 0.065, p.PALE_OAK, sides=7)
    b.rod((-0.4, 0, z), (0.4, 0, z), 0.12, p.PALE_OAK, sides=8)
    for i in range(5):
        b.rod((-0.2 + i * 0.075, 0, z), (-0.14 + i * 0.075, 0, z), 0.145, p.WOOL, sides=8)
    b.beam((0.14, -0.13, 1.42), (0.14, -0.13, z + 0.02), 0.03, 0.03, p.WOOL, up=(0, 1, 0), ends=False)
    goods.bucket(b, 0.14, -0.13, 0.94, 0.36)
    for i in range(4):
        a = i * math.pi / 2 + 0.4
        b.beam((1.45, 0, z), (1.45, math.cos(a) * 0.42, z + math.sin(a) * 0.42), 0.05, 0.05, p.OAK, up=(1, 0, 0))


def _trough(b):
    """A trunk that is cut open, for cattle and horses."""
    with b.placed(2.4, 0.35, 0.02, turn=90):
        for x in (-0.65, 0.65):
            b.box(x, 0, 0, 0.16, 0.6, 0.14, p.OAK, bevel=0.0)
        with b.placed(0, 0, 0.12):
            for side in (-1, 1):
                b.box(0, side * 0.24, 0.0, 1.9, 0.13, 0.4, p.BARK, bevel=0.03, bottom=True)
                b.box(side * 0.86, 0, 0.01, 0.17, 0.36, 0.37, p.PALE_OAK, bevel=0.0, bottom=True)
            b.box(0, 0, 0.0, 1.7, 0.4, 0.12, p.BARK, bevel=0.0, bottom=True)
            b.face([(-0.78, -0.18, 0.29), (0.78, -0.18, 0.29), (0.78, 0.18, 0.29), (-0.78, 0.18, 0.29)], p.WATER)


def _site(parts, roof):
    one, two, three = parts
    ground.marked(one, -2.1, -2.1, 2.1, 2.1, POSTS)
    one.lathe(0, 0, 0.02, [(0.95, 0), (0.86, 0.14), (0.68, 0.14), (0.6, 0.02)], p.DARK_EARTH, sides=12, smooth=False, top=False, wobble=0.04)
    one.lathe(0, 0, 0.03, [(0.64, 0), (0.1, 0.012)], p.SOOT, sides=12)
    goods.tool(one, -1.4, 1.2, 0.03, "shovel", tilt=-12, length=1.3)
    ground.timber(one, 2.1, 0.2, 1.4, 3, 88)
    for part, rows in ((two, 2), (three, 3)):
        ground.yard(part, [(-2.6, -2.6), (2.6, -2.6), (2.6, 2.6), (-2.6, 2.6)], 0.03)
        _pavement(part)
        _shaft(part, rows, ready=False)
        part.face([(-S, -S, 0.09), (S, -S, 0.09), (S, S, 0.09), (-S, S, 0.09)], p.SOOT)
    for x, y in POSTS:
        two.rod((x, y, 0), (x, y, H), 0.1, p.OAK, sides=6, end_color=p.PALE_OAK[0])
    ground.timber(two, 2.15, 0.0, 1.4, 3, 88)
    _frame(three)
    roof.rafters(three, step=0.8, color=p.PALE_OAK, battens=3)
