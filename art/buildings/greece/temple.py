"""The home of a god: low steps on all sides, a row of columns all around a closed room, and paint only over the columns."""

import math

from shared import columns, goods, palette as g, plants, roofs, site, walls

W, D = 5.0, 8.3  # half of the lowest step
STEP, RUN = 0.3, 0.36
BASE = STEP * 3
AX, AY = 3.72, 7.02  # the middle of the columns on the corners
R, TALL = 0.36, 3.75
Z = BASE + TALL  # the foot of the beams
CELL = (-2.25, -4.1, 2.25, 5.0)
BEAM, FRIEZE, EDGE = 0.42, 0.5, 0.2
EAVE = Z + BEAM + FRIEZE + EDGE
RISE = 1.32
OX, OY = AX + 0.3, AY + 0.3  # the outer face of the beams

ACROSS = [-AX + 2 * AX * k / 5 for k in range(6)]
ALONG = [-AY + 2 * AY * k / 8 for k in range(9)]
SPOTS = [(x, y) for x in ACROSS for y in (-AY, AY)] + [(x, y) for x in (-AX, AX) for y in ALONG[1:-1]]


def build(m):
    b = m.body
    _steps(b)
    for x, y in SPOTS:
        columns.doric(b, x, y, BASE, TALL, R, flutes=7)
    _cell(b)
    _beams(m.roof)
    _roof(m.roof)
    _front(b)
    _god(m.interior)
    m.marker("Door", 0, -D - 1.2, 0)
    m.work((0, 1.1, BASE + 0.02, 180), (2.6, -D - 0.95, 0, 90), (-1.15, -0.6, BASE + 0.02, 180))
    m.marker("Store", 1.5, 3.2, BASE + 0.02)
    _site(m.stages)


def _steps(b):
    """Three steps go around the whole temple. There is no stair and no high wall, unlike in Rome."""
    for k in range(3):
        x, y = W - k * RUN, D - k * RUN
        b.box(0, 0, 0 if k == 0 else STEP * k - 0.02, x * 2, y * 2, STEP + (0.02 if k else 0), g.MARBLE[k % 2], bevel=0.035)
    x, y = W - 2 * RUN - 0.05, D - 2 * RUN - 0.05
    count, rows = 5, 8
    for i in range(count):
        for j in range(rows):
            p, q = -x + 2 * x * i / count, -y + 2 * y * j / rows
            b.face([(p, q, BASE + 0.008), (p + 2 * x / count, q, BASE + 0.008), (p + 2 * x / count, q + 2 * y / rows, BASE + 0.008), (p, q + 2 * y / rows, BASE + 0.008)], b.pick(g.LIMESTONE[1:2] + g.MARBLE, 0.02))


def _cell(b):
    ring = walls.rectangle(*CELL)
    x0, y0, x1, y1 = CELL
    gate = walls.door(2.25, 1.6, 2.85, z=0.02, leaves=2, color=g.DARK_WOOD, trim=g.MARBLE, step=False, open=84)
    outside = [(0.7, g.LIMESTONE[1]), (9, g.MARBLE[0])]
    inside = [(1.0, g.RED), (1.1, g.GOLD), (9, g.PLASTER)]
    with b.placed(0, 0, BASE):
        walls.run(b, ring, TALL - 0.02, [[gate]], outside, inside, closed=True, step=2.3, base=False, cut=g.LIMESTONE[2])
        # The side walls go on to the front and end in square pillars, with two columns between them.
        for x in (x0 + 0.18, x1 - 0.18):
            b.box(x, y0 - 0.7, 0, 0.36, 1.42, TALL - 0.03, g.MARBLE[0], bevel=0.0)
            b.box(x, y0 - 1.42, 0, 0.46, 0.42, TALL - 0.3, g.MARBLE[1], bevel=0.0)
            b.box(x, y0 - 1.42, TALL - 0.32, 0.6, 0.54, 0.26, g.MARBLE[1], bevel=0.0, bottom=True)
        for x in (-0.95, 0.95):
            columns.doric(b, x, y0 - 1.42, 0, TALL - 0.06, 0.3, fine=False)
        with b.indoors():
            b.face([(x0 + 0.3, y0 + 0.3, 0.02), (x1 - 0.3, y0 + 0.3, 0.02), (x1 - 0.3, y1 - 0.3, 0.02), (x0 + 0.3, y1 - 0.3, 0.02)], g.LIMESTONE[2])


def _ring(r, z, tall, out, color, wide=0.62, bottom=True):
    """A beam over all columns. out moves its outer face away from the first beam."""
    x, y = OX + out, OY + out
    for s in (-1, 1):
        r.box(s * (x - wide / 2), 0, z, wide, y * 2, tall, color, bevel=0.0, bottom=bottom)
        r.box(0, s * (y - wide / 2), z, (x - wide) * 2, wide, tall, color, bevel=0.0, bottom=bottom)


def _beams(r):
    """Marble, then a row of blue blocks with three bars (triglyphs) and pale plates between them, then a red band."""
    _ring(r, Z, BEAM - 0.06, 0.0, g.MARBLE[0])
    _ring(r, Z + BEAM - 0.08, 0.09, 0.045, g.BAND, 0.7)
    _ring(r, Z + BEAM, FRIEZE, -0.02, g.CREAM, 0.58)
    for n, (length, out) in enumerate(((AX, OY), (AY, OX), (AX, OY), (AY, OX))):
        with r.placed(0, 0, Z + BEAM, turn=90 * n):
            bays = 10 if n % 2 == 0 else 16
            for k in range(bays + 1):
                u = -length + 2 * length * k / bays
                r.box(u, -out - 0.005, 0.0, 0.34, 0.09, FRIEZE - 0.05, g.BLUE, bevel=0.0)
                r.box(u, -out - 0.045, 0.0, 0.09, 0.05, FRIEZE - 0.06, tuple(v * 1.22 for v in g.BLUE), bevel=0.0)
                if n == 0 and k < bays:
                    _plate(r, u + length / bays, -out + 0.012, k)
    _ring(r, Z + BEAM + FRIEZE - 0.03, 0.07, 0.1, g.BAND, 0.8)
    _ring(r, Z + BEAM + FRIEZE + 0.03, EDGE - 0.03, 0.27, g.MARBLE[0], 0.98)
    # The wood over the porch, so that nobody sees the sky between the roof and the room.
    r.face([(-OX + 0.5, -OY + 0.5, Z + 0.24), (-OX + 0.5, OY - 0.5, Z + 0.24), (OX - 0.5, OY - 0.5, Z + 0.24), (OX - 0.5, -OY + 0.5, Z + 0.24)], g.WOOD[0])
    for k in range(9):
        r.box(0, ALONG[k], Z + 0.08, OX * 2 - 1.0, 0.24, 0.17, g.WOOD, bevel=0.0, bottom=True)
    # The walls of the room and the beams on its inner columns go up to that wood.
    x0, y0, x1, y1 = CELL
    for x in (x0 + 0.18, x1 - 0.18):
        r.box(x, (y0 + y1) / 2, Z - 0.03, 0.34, y1 - y0 - 0.02, 0.265, g.MARBLE[0], bevel=0.0)
    for y in (y0 + 0.18, y1 - 0.18):
        r.box(0, y, Z - 0.03, x1 - x0 - 0.7, 0.34, 0.265, g.MARBLE[0], bevel=0.0)
    for x in (-1.5, 1.5):
        r.box(x, (y0 + y1) / 2, Z - 0.05, 0.26, y1 - y0 - 0.7, 0.14, g.WOOD, bevel=0.0, bottom=True)


def _plate(r, x, y, k):
    """A small carved figure on a plate of the front: a person who fights, or a shield."""
    with r.placed(x, y, 0):
        if k % 3 == 1:
            with r.placed(0, 0, 0.23, tilt=90):
                r.lathe(0, 0, 0, [(0.13, 0), (0.12, 0.03), (0.04, 0.045)], g.GOLD, sides=8, smooth=False)
        else:
            lean = 0.06 if k % 2 else -0.06
            r.beam((-lean, -0.02, 0.2), (lean * 0.4, -0.02, 0.33), 0.09, 0.06, g.RED, up=(0, 1, 0))
            r.box(lean * 0.6, -0.02, 0.33, 0.07, 0.06, 0.08, g.SKIN[1], bevel=0.0)
            for s in (-1, 1):
                r.beam((-lean, -0.02, 0.21), (-lean + s * 0.09, -0.02, 0.03), 0.045, 0.05, g.SKIN[1], up=(0, 1, 0))


def _roof(r):
    y0, y1, half = -OY - 0.02, OY + 0.02, OX + 0.05
    with r.placed(0, 0, 0, turn=-90):
        roofs.gable(r, y0, -half, y1, half, EAVE, RISE, eave=0.2, side=0.22, wall=None, tile=(0.88, 1.12), colors=g.MARBLE_TILES, covers=g.MARBLE_TILES[1:2], trim=g.MARBLE[0], tails=0)
    pitch = RISE / half
    for s in (-1, 1):
        y = s * (OY - 0.12)
        # The field of the gable is blue, and the gods stand before it.
        points = [(-half + 0.1, 0), (half - 0.1, 0), (0, RISE - 0.03)]
        r.face([(x, y, EAVE + z - 0.02) for x, z in points][::1 if s < 0 else -1], g.BLUE)
        for e in (-1, 1):
            a, o = (e * (half + 0.22), y + s * 0.26, EAVE - 0.2 * pitch - 0.02), (0, y + s * 0.26, EAVE + RISE - 0.02)
            r.beam(a, o, 0.5, 0.13, g.MARBLE[0])
            r.beam((a[0], a[1] + s * 0.27, a[2] + 0.03), (0, o[1] + s * 0.27, o[2] + 0.03), 0.05, 0.08, g.BAND)
        _leaves(r, 0, s * (OY + 0.16), EAVE + RISE + 0.12, 1.0, s)
        for e in (-1, 1):
            _leaves(r, e * (half + 0.12), s * (OY + 0.16), EAVE + 0.02, 0.62, s)
    _gods(r, -OY + 0.12 - 0.16)
    for s in (-1, 1):
        for k in range(12):
            roofs.leaf(r, s * (half + 0.22), y0 + 0.75 + (y1 - y0 - 1.5) * k / 11, EAVE + 0.02, 0.24, turn=90 * s, color=g.CREAM, back=g.BLUE if k % 2 else g.BAND, fine=False)


def _leaves(r, x, y, z, s, side):
    """A fan of gold leaves on a corner of the gable (akroterion)."""
    with r.placed(x, y, z, scale=s, turn=0 if side < 0 else 180):
        r.box(0, 0, -0.12, 0.42, 0.3, 0.24, g.MARBLE, bevel=0.0)
        for lean, tall in ((-58, 0.4), (-30, 0.55), (0, 0.68), (30, 0.55), (58, 0.4)):
            with r.placed(0, 0, 0.1, roll=lean):
                r.lathe(0, 0, 0, [(0.04, 0), (0.09, tall * 0.6), (0.012, tall)], g.GOLD if lean else g.BAND, sides=4, smooth=False)


def _gods(r, y):
    """The figures of the gable. The highest stands in the middle, and the low corners hold those who lie or kneel."""
    z = EAVE + 0.0
    tones = (g.CREAM, g.BAND, g.GOLD, g.CREAM, g.GREEN)
    for x, tall, tone in ((0, 1.06, 0), (-0.72, 0.82, 1), (0.72, 0.82, 4), (-1.35, 0.6, 2), (1.35, 0.6, 3)):
        with r.placed(x, y, z, scale=tall):
            r.lathe(0, 0, 0, [(0.2, 0), (0.17, 0.4), (0.2, 0.68), (0.08, 0.78)], tones[tone], sides=7)
            r.lathe(0, 0, 0.77, [(0.05, 0), (0.09, 0.07), (0.085, 0.16), (0.03, 0.21)], g.SKIN[0], sides=6)
            r.lathe(0, 0.01, 0.89, [(0.095, 0), (0.05, 0.1)], g.DARK_WOOD[0] if tall < 1 else g.GOLD, sides=6, smooth=False)
            way = -1 if x > 0 else 1
            r.beam((way * 0.17, -0.02, 0.62), (way * 0.34, -0.05, 0.72 if tall > 0.7 else 0.4), 0.07, 0.07, g.SKIN[0])
    r.rod((0.36, y - 0.05, z), (0.36, y - 0.05, z + 1.0), 0.022, g.GOLD, sides=5)
    for s in (-1, 1):
        # One lies on the arm and looks to the middle.
        r.beam((s * 1.72, y, z + 0.17), (s * 2.55, y, z + 0.09), 0.2, 0.17, g.RED if s < 0 else g.PURPLE)
        r.beam((s * 1.74, y, z + 0.1), (s * 1.66, y, z + 0.33), 0.17, 0.14, g.SKIN[1], up=(0, 1, 0))
        r.lathe(s * 1.66, y, z + 0.33, [(0.05, 0), (0.075, 0.07), (0.03, 0.15)], g.DARK_WOOD[1], sides=6)


def _front(b):
    """The altar stands before the door, in the open air."""
    y = -D - 1.6
    columns.altar(b, 1.55, y + 0.65, 0, 1.15, 0.8, 0.95)
    columns.basin(b, -1.75, y + 0.6, 0)
    for s in (-1, 1):
        plants.laurel(b, s * (W - 0.55), -D - 0.5, 0, 1.25)
    # A tripod of bronze that somebody gave to the god.
    x, z = -3.3, 0.3
    b.lathe(x, y + 0.75, 0, [(0.44, 0), (0.44, 0.18), (0.36, 0.18), (0.36, z)], g.LIMESTONE, sides=8, smooth=False)
    for k in range(3):
        a = k * 2.094 + 0.5
        b.beam((x + math.cos(a) * 0.28, y + 0.75 + math.sin(a) * 0.28, z), (x + math.cos(a) * 0.2, y + 0.75 + math.sin(a) * 0.2, z + 0.9), 0.05, 0.05, g.BRONZE, ends=False)
    b.lathe(x, y + 0.75, z + 0.76, [(0.08, 0), (0.27, 0.12), (0.3, 0.3), (0.26, 0.3), (0.2, 0.2)], g.BRONZE, sides=9, bottom=True)


def _god(i):
    """The goddess of the city: painted and gold, with her spear, her shield and an owl."""
    z = BASE + 0.02
    goods.rug(i, 0, -0.4, z, 1.3, 3.6, color=g.BAND, heart=g.PURPLE)
    i.box(0, 3.7, z, 1.9, 1.5, 0.2, g.LIMESTONE, bevel=0.0)
    i.box(0, 3.75, z + 0.2, 1.4, 1.1, 0.62, g.MARBLE, bevel=0.0)
    i.box(0, 3.75, z + 0.42, 1.44, 1.14, 0.16, g.BLUE, bevel=0.0, bottom=True)
    with i.placed(0, 3.75, z + 0.82, scale=1.18):
        i.lathe(0, 0, 0, [(0.36, 0), (0.3, 0.5), (0.27, 0.95), (0.21, 1.1), (0.33, 1.45), (0.27, 1.6), (0.1, 1.68)], g.CREAM, sides=10)
        i.lathe(0, 0, 0.98, [(0.27, 0), (0.31, 0.12), (0.26, 0.2)], g.GOLD, sides=10, smooth=False)
        i.lathe(0, -0.01, 1.38, [(0.35, 0), (0.29, 0.22)], g.GOLD, sides=8, smooth=False)
        i.lathe(0, 0, 1.66, [(0.09, 0), (0.15, 0.1), (0.155, 0.24), (0.07, 0.36)], g.SKIN[0], sides=8)
        i.lathe(0, 0.03, 1.82, [(0.18, 0), (0.19, 0.08), (0.12, 0.22), (0.03, 0.27)], g.GOLD, sides=8)
        i.box(0, 0.05, 2.04, 0.06, 0.4, 0.2, g.BAND, bevel=0.0, taper=1.3, bottom=True)
        i.beam((-0.3, 0, 1.48), (-0.58, -0.18, 1.22), 0.12, 0.12, g.SKIN[0])
        i.beam((-0.58, -0.18, 1.22), (-0.6, -0.24, 1.62), 0.1, 0.1, g.SKIN[0])
        i.rod((-0.6, -0.27, 0), (-0.6, -0.27, 2.2), 0.028, g.WOOD, sides=5)
        i.lathe(-0.6, -0.27, 2.2, [(0.06, 0), (0.01, 0.26)], g.GOLD, sides=4)
        i.beam((0.3, 0, 1.48), (0.44, -0.3, 1.16), 0.12, 0.12, g.SKIN[0])
        i.lathe(0.45, -0.36, 1.2, [(0.06, 0), (0.1, 0.1), (0.1, 0.22), (0.05, 0.27)], g.WOOD[1], sides=6)
        goods.shield(i, 0.58, 0.05, 0.42, size=0.86, turn=24, tilt=-6, color=g.GOLD, sign=g.BAND)
    for s in (-1, 1):
        goods.lamp(i, s * 0.95, 2.55, z, 1.3)
        for y in (-1.8, 0.2):
            columns.ionic(i, s * 1.5, y, z, TALL - 0.06, 0.15)
        goods.shield(i, s * 1.885, -0.8, z + 2.0, turn=-90 * s, tilt=0, size=0.8, color=g.BLUE if s < 0 else g.PURPLE)
    goods.table(i, 0, 2.35, z, 1.2, 0.5, 0.72, color=g.MARBLE)
    goods.vase(i, -0.35, 2.35, z + 0.72, 0.4, "oil")
    goods.vase(i, 0.3, 2.35, z + 0.72, 0.3, "krater")
    goods.vase(i, -1.45, 4.2, z, 0.85, "krater")
    goods.vase(i, 1.5, 4.3, z, 0.95)
    goods.chest(i, -1.45, 1.75, z, 0.85, turn=90, paint=g.BLUE)


def _site(parts):
    """First the ditch and the lowest stones, then the steps with drums of columns, then all columns, walls and wood."""
    one, two, three = parts
    x0, y0, x1, y1 = CELL
    site.marked(one, -W + 0.3, -D + 0.3, W - 0.3, D - 0.3)
    ring = walls.rectangle(-W + 0.4, -D + 0.4, W - 0.4, D - 0.4)
    site.stones(one, list(zip(ring, ring[1:] + ring[:1])))
    cell = walls.rectangle(*CELL)
    sides = list(zip(cell, cell[1:] + cell[:1]))
    for part, share in ((two, 0.4), (three, 1.0)):
        _steps(part)
        site.walls(part, sides, TALL, share, [(0, 1.45, 3.05)], wide=1.8, z=BASE)
        for n, (x, y) in enumerate(SPOTS):
            if part is three:
                part.lathe(x, y, BASE, [(R, 0), (R * 0.76, TALL - 0.33), (R * 1.2, TALL - 0.15), (R * 1.2, TALL)], g.MARBLE, sides=7, smooth=False)
            else:
                part.lathe(x, y, BASE, [(R, 0), (R * 0.97, 0.75 * (1 + n * 7 % 3))], g.MARBLE, sides=7, smooth=False)
    # A crane of two poles lifts the next drum.
    for s in (-1, 1):
        two.rod((s * 1.0, -D + 0.84, BASE), (0.05 * s, -D + 0.86, 5.1), 0.09, g.PALE_WOOD, sides=6)
    two.rod((0, -D + 0.85, 4.95), (0, -D + 0.85, 2.5), 0.025, g.WOOL, sides=4)
    two.lathe(0, -D + 0.85, 1.85, [(R, 0), (R, 0.66)], g.MARBLE[0], sides=8, smooth=False, bottom=True)
    for s in (-1, 1):
        three.box(s * AX, 0, Z - 0.004, 0.6, AY * 2 + 0.6, BEAM, g.MARBLE, bevel=0.0, bottom=True)
        three.box(0, s * AY, Z - 0.004, AX * 2 - 0.6, 0.6, BEAM, g.MARBLE, bevel=0.0, bottom=True)
    with three.placed(0, 0, 0, turn=90):
        half, up = OX, Z + BEAM + 0.2
        # The rafters stand on a beam at each side, and meet on one in the middle.
        for y, low in ((-half + 0.3, Z + BEAM - 0.01), (half - 0.3, Z + BEAM - 0.01), (0, up + RISE - 0.24)):
            three.box(0, y, low, OY * 2 - 0.2, 0.2, 0.2, g.WOOD, bevel=0.0, bottom=True)
        for s in (-1, 1):
            pitch = roofs.Pitch((0, -s * half), 90 * s, RISE / half, up)
            shape = [(-OY, -s * half), (OY, -s * half), (OY, 0), (-OY, 0)]
            site.rafters(three, pitch, shape[::s], 1.5)
        for k in range(9):
            three.box(ALONG[k], 0, Z + BEAM - 0.01, 0.2, half * 2, 0.2, g.WOOD, bevel=0.0, bottom=True)
            three.box(ALONG[k], 0, Z + BEAM + 0.18, 0.16, 0.16, RISE - 0.2, g.WOOD, bevel=0.0)
