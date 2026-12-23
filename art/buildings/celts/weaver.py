"""The hut of the weavers: a low roof over a sunken floor, a loom with weights of clay, and wool in strong colors outside."""

import math

from kit import furniture

from shared import goods, ground, paint, palette as p, thatch, walls

W, Y0, Y1, H, F = 2.55, -2.1, 3.1, 2.12, 0.04
CORNERS = walls.rectangle(-W, Y0, W, Y1)
LINE = [(1.75, -5.15), (4.6, -4.3), (4.9, -1.3)]  # the first part looks to the street


def build(m):
    b = m.body
    ground.yard(b, [(-2.8, 0.5), (-4.6, -3.0), (-4.4, -5.4), (-1.0, -6.0), (2.6, -5.7), (5.0, -4.4), (5.3, 2.8), (2.6, 3.2)])
    door = walls.gap(W, 1.9, 1.98, F)
    walls.daub(b, CORNERS, H, [[door], [], [], []], [(9, p.DAUB_DARK)], [(1.0, p.DAUB), (9, p.CREAM)], every=1.8)
    for x in (-0.98, 0.98):
        b.box(x, Y0 + 0.1, F, 0.16, 0.36, 1.95, p.OAK, bevel=0.0)
    b.box(0, Y0 + 0.1, 2.0, 2.4, 0.4, 0.17, p.OAK, bevel=0.025, bottom=True)
    # The earth from the floor lies against the walls, and grass grows on it.
    ground.bank(b, [(W + 0.42, Y0 + 0.25), (W + 0.45, 0.5), (W + 0.4, Y1 + 0.35), (0, Y1 + 0.55), (-W - 0.4, Y1 + 0.35), (-W - 0.45, 0.5), (-W - 0.42, Y0 + 0.25)], 0.62, 1.05)
    with b.indoors():
        ground.floor(b, CORNERS, F, color=p.DARK_EARTH)
    roof = _main()
    r = m.roof
    with r.placed(0, 0, 0, turn=90):
        roof.straw(r, 0.62)
        roof.cap(r)
        roof.rafters(r, step=1.2)
        roof.gable(r, Y0, -1, p.DAUB)
        roof.gable(r, Y1, 1, p.DAUB)
        roof.boards(r, p.BLUE, ways=(-1,), cross=0.05, wide=0.18)
    with r.placed(0, Y0, 0):
        paint.frieze(r, -1.55, 1.55, H + 0.14, 0.3, y=-0.02, colors=(p.BLUE, p.YELLOW))
    _dyes(b)
    _cloth(b)
    _loom(m.interior)
    _wool(m.interior)
    m.marker("Door", 0, Y0 - 0.95, 0)
    m.work((-0.1, 1.15, F, 180), (1.6, -0.55, F, -90), (-2.55, -3.45, 0.02, 0))
    m.marker("Store", -1.05, 0.55, F)
    ground.house_site(m, CORNERS, H, roof, turn=90, door=(0, W, 2.1), inner=[(0, Y1 - 0.4)], pit=(0.2, -0.9), trunks=(0.2, 1.0))
    for part in m.stages[1:]:
        for x, y in LINE:
            part.rod((x, y, 0), (x, y, 2.15), 0.07, p.OAK, sides=6)


def _main():
    return thatch.Roof(Y0, -W, Y1, W, H, pitch=1.3, eave=1.12, side=0.62, form="gable")


def _loom(i):
    """Threads hang from a beam at the top, and two rows of clay weights pull them down. The cloth grows from above."""
    y, wide, high = 2.25, 2.35, 1.95
    for k in (-1, 1):
        x = k * wide / 2
        i.beam((x, y - 0.12, F), (x, y + 0.42, F + high), 0.12, 0.12, p.OAK)
        i.beam((x, y + 0.42, F + high - 0.05), (x, y + 0.55, F), 0.08, 0.08, p.OAK)
        i.beam((x, y + 0.12, F + 0.95), (x, y - 0.22, F + 1.0), 0.06, 0.06, p.PALE_OAK)
    top = y + 0.38
    i.rod((-wide / 2 - 0.16, top, F + high), (wide / 2 + 0.16, top, F + high), 0.085, p.PALE_OAK, sides=7)
    i.rod((-0.85, top, F + high), (0.85, top, F + high), 0.12, p.MADDER, sides=8, end_color=p.WELD)
    goods.hanging(i, 0, top - 0.13, F + high, 1.66, 0.82, (p.MADDER, p.WELD), nx=9, nz=5, thick=0.03)
    # Two rods that move the threads.
    for z, dy in ((1.0, -0.25), (0.78, -0.05)):
        i.rod((-wide / 2 - 0.1, y + dy + 0.03, F + z), (wide / 2 + 0.1, y + dy + 0.03, F + z), 0.032, p.PALE_OAK, sides=5)
    for row, (dy, shade) in enumerate(((-0.02, p.WOOL), (0.18, p.WELD))):
        for k in range(18):
            x = -0.82 + 1.64 * k / 17
            i.beam((x, y + dy, F + 0.24), (x * 1.0, top - 0.13, F + high - 0.8), 0.028, 0.018, shade, up=(0, 1, 0), ends=False)
            i.box(x, y + dy, F + 0.07 + (k % 2) * 0.03, 0.08, 0.1, 0.19, p.CLAY[(k + row) % 3], bevel=0.0, taper=0.62, bottom=True)


def _wool(i):
    # A place to spin beside the door, with a seat, wool and yarn.
    goods.log_seat(i, 1.9, -0.55, F, 0.4, 0.4)
    goods.basket(i, 1.85, 0.2, F, 0.55, fill=p.WOOL, lumps=3)
    goods.basket(i, 1.9, 0.85, F, 0.5, fill=p.WOAD, lumps=3)
    goods.shelf(i, 2.1, -1.35, F, w=0.85, h=1.35, turn=-90, thing=lambda q, a, b, c: q.box(a, b, c, 0.26, 0.26, 0.16, [p.MADDER, p.WOAD, p.WELD, p.GREEN, p.WOOL], bevel=0.03))
    # Finished cloaks lie on a bench at the left wall, and yarn hangs over them.
    i.box(-2.0, -0.35, F + 0.42, 0.55, 1.7, 0.08, p.PALE_OAK, bevel=0.025, bottom=True)
    for y in (-1.0, 0.3):
        i.box(-2.0, y, F, 0.42, 0.1, 0.42, p.OAK, bevel=0.0)
    for k, (y, tone, stripe) in enumerate(((-0.9, p.WOAD, p.WOOL), (-0.35, p.MADDER, p.WELD), (0.18, p.GREEN, p.WELD))):
        _folded(i, -2.0, y, F + 0.5, 3 + k % 2, tone, stripe)
    i.rod((-2.18, -1.3, 1.75), (-2.18, 0.8, 1.75), 0.03, p.OAK, sides=5)
    for y in (-1.2, 0.72):
        i.beam((-2.34, y, 1.73), (-2.14, y, 1.73), 0.05, 0.05, p.OAK)
    for k, tone in enumerate((p.WELD, p.MADDER, p.WOOL, p.WOAD, p.GREEN)):
        _hank(i, -2.18, -1.05 + k * 0.4, 1.77, tone)
    goods.hides(i, 0.75, 0.3, F, 1.0, 1.1, turn=20)
    furniture.stool(i, 0.95, 1.35, F)
    # A staff with wool beside the seat, and a cloak that waits for its last seam.
    i.rod((2.05, -0.2, F), (2.05, -0.2, F + 1.35), 0.025, p.OAK, sides=5)
    i.lathe(2.05, -0.2, F + 0.95, [(0.05, 0), (0.13, 0.12), (0.1, 0.34), (0.03, 0.44)], p.WOOL, sides=7)
    _folded(i, 0.78, 0.3, F + 0.066, 2, p.WOAD, p.WOOL)


def _folded(part, x, y, z, count, tone, stripe):
    """Cloaks that lie on each other. Thin flat folds with small checks, else they look like boxes with a ribbon."""
    for n in range(count):
        wide, deep = 0.5 - 0.03 * (n % 2), 0.44 - 0.02 * (n % 3)
        part.box(x, y, z + n * 0.065, wide, deep, 0.055, tone if n % 2 == (count - 1) % 2 else stripe, bevel=0.0)
    top = z + count * 0.065
    for a in range(5):
        for c in range(4):
            if (a + c) % 2:
                low = (x - 0.225 + a * 0.09, y - 0.18 + c * 0.09)
                part.face([(*low, top), (low[0] + 0.09, low[1], top), (low[0] + 0.09, low[1] + 0.09, top), (low[0], low[1] + 0.09, top)], stripe)


def _hank(part, x, y, top, tone):
    """Yarn in a loop over a pole."""
    part.lathe(x, y, top - 0.52, [(0.05, 0), (0.1, 0.1), (0.075, 0.38), (0.05, 0.54)], part.pick(tone, 0.04), sides=6)


def _dyes(b):
    """Two pots over fires and a wooden vat, each with another color."""
    for x, y, size, fill, fire in ((-2.55, -4.4, 0.92, p.WOAD, True), (-3.7, -3.75, 0.8, p.MADDER, True)):
        for k in range(6):
            a = math.tau * k / 6 + 0.3
            b.lump(x + math.cos(a) * size * 0.37, y + math.sin(a) * size * 0.37, 0, (0.32, 0.32, 0.38), p.GRANITE, sides=5, small=True)
        b.lathe(x, y, 0.02, [(size * 0.44, 0), (0.05, 0.1)], p.CHARCOAL, sides=8)
        if fire:
            goods.flames(b, x, y - 0.1, 0.08, 0.3)
        goods.cauldron(b, x, y, 0.2, size, fill)
    b.beam((-2.75, -4.55, 0.5), (-1.93, -3.86, 1.06), 0.05, 0.05, p.PALE_OAK)
    b.lathe(-1.1, -5.0, 0, [(0.44, 0), (0.5, 0.56)], lambda _r, i: p.PALE_OAK[i % 3], sides=11, smooth=False, top=False)
    b.lathe(-1.1, -5.0, 0.36, [(0.488, 0), (0.505, 0.01), (0.515, 0.08), (0.495, 0.09)], p.WITHY[2], sides=11, smooth=False, top=False)
    b.lathe(-1.1, -5.0, 0.46, [(0.488, 0), (0.1, 0.012)], p.WELD, sides=11)
    goods.basket(b, -3.75, -4.85, 0.02, 0.5, fill=p.LEAF)
    goods.bucket(b, -0.35, -5.25, 0.02, 0.38)
    goods.wood_pile(b, -4.0, -2.55, 0, 0.7, across=4, rows=2, turn=70)


def _cloth(b):
    """Long cloths dry on a line between poles. They tell the work from far."""
    for x, y in LINE:
        b.rod((x, y, 0), (x, y, 2.15), 0.07, p.OAK, sides=6)
        b.beam((x, y, 2.08), (x + 0.16, y, 2.3), 0.07, 0.07, p.OAK)
    for (x0, y0), (x1, y1) in zip(LINE, LINE[1:]):
        b.rod((x0, y0, 2.1), (x1, y1, 2.1), 0.03, p.PALE_OAK, sides=5)
    looks = [(0.55, 0.85, 1.35, (p.MADDER, p.WELD)), (1.62, 0.95, 1.6, (p.WOAD, p.WOOL)), (2.6, 0.6, 1.1, (p.WELD, p.BROWN))]
    more = [(0.6, 0.8, 1.55, (p.GREEN, p.WELD)), (1.55, 0.7, 1.2, (p.WOOL, p.MADDER)), (2.45, 0.75, 1.5, (p.WOAD, p.GREEN))]
    for (a, c), group in zip(zip(LINE[1:], LINE), (looks, more)):
        with b.along(a, c):
            for u, wide, long, colors in group:
                goods.hanging(b, u, 0, 2.15, wide, long, colors, nx=5, nz=7)
    goods.basket(b, 3.3, -3.75, 0.02, 0.6, fill=p.MADDER)
