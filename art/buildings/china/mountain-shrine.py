"""The shrine of the holy mountain: two pillars of stone guard the way, and behind a wall the hall stands before its rocks."""

import math

from kit import furniture

from shared import frame, goods, palette as p, plants, tiles, walls
from shared.hall import Hall, ground, heap, site, terrace
from shared.shapes import prism

F = 0.62
HALL = Hall(10.0, 6.4, 3.3, 2.35, z=F, y=3.6, eave=1.15, bays=5, form="hip", tails=1.0, col=0.5, row=1.3)
W, D = 5.0, 3.2
X, GATE, BACK = 6.3, -4.4, 7.6
STONE = [(0.35, p.STONE[2]), (9, p.EARTH_WALL)]
PILLARS = -7.5


def build(m):
    b = m.body
    ground(b, [(-3.6, -9.2), (3.6, -9.2), (X + 0.4, -5.2), (X + 0.6, 0), (X + 0.4, BACK + 0.4), (-X - 0.4, BACK + 0.4), (-X - 0.6, 0), (-X - 0.4, -5.2)], 0.02, soft=0)
    furniture.paving(b, -1.1, -8.8, 1.1, -1.9, 0.04, 0.73, colors=p.STONE)
    for s in (-1, 1):
        _pillar(b, s * 2.75, PILLARS, s)
    _yard(b)
    _hall(b)
    HALL.roof(m.roof)
    tiles.gable(m.roof, -1.72, GATE - 0.45, 1.72, GATE + 0.45, 3.4, 0.5, eave=0.5, side=0.42, wall=p.LIME, fine=False, col=0.42, row=0.95, tails=0.6, posts=False, thick=0.2, crest=0.22)
    _inside(m.interior)
    m.marker("Door", 0, -9.6, 0)
    m.work((0, 4.05, F, 180), (0, -3.55, 0.04, 180), (3.0, -2.55, 0.02, 90))
    m.marker("Store", -3.55, 3.0, F)
    _site(m)


def _pillar(b, x, y, side, upto=4):
    """A gate pillar (que), as at Mount Taishi: courses of stone with pictures, a roof of stone, and a lower one beside it."""
    with b.placed(x, y, 0):
        b.box(0, 0, 0, 2.15, 1.15, 0.28, p.STONE[2], bevel=0.04)
        _shaft(b, -side * 0.35, 1.1, 0.72, 0.28, min(4, upto), 0.72)
        if upto >= 4:
            _cap(b, -side * 0.35, 3.16, 1.1, 0.72)
        _shaft(b, side * 0.62, 0.72, 0.6, 0.28, min(3, upto), 0.66)
        if upto >= 4:
            _cap(b, side * 0.62, 2.26, 0.72, 0.6, 0.8)
            _pictures(b, -side * 0.35, -0.36, side)


def _shaft(b, x, w, d, z, rows, tall):
    for r in range(rows):
        cut = 0.0 if r % 2 else 0.012
        b.box(x, 0, z + r * tall, w - cut, d - cut, tall - 0.012, p.STONE, bevel=0.0)


def _cap(b, x, z, w, d, k=1.0):
    """Blocks that copy brackets of wood, and four slopes with carved tiles."""
    b.box(x, 0, z, w, d, 0.16, p.STONE, bevel=0.0, taper=1.18)
    b.box(x, 0, z + 0.15, w * 1.16, d * 1.2, 0.12, p.STONE[1], bevel=0.0, bottom=True)
    for sx in (-1, 0, 1):
        for sy in (-1, 1):
            b.box(x + sx * w * 0.42, sy * d * 0.46, z + 0.26, 0.17 * k, 0.17 * k, 0.14, p.STONE[0], bevel=0.0, taper=1.3)
    top, out = z + 0.39, 0.36 * k
    hx, hy = w / 2 + out, d / 2 + out
    rings = [[(x + a * hx * q, c * hy * r, top + h) for a, c in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for q, r, h in ((1, 1, 0), (1, 1, 0.09), (0.45, 0.12, 0.46 * k))]
    b.loft(rings, p.ROCK, smooth=False, bottom=True)
    # Carved tiles on the two long slopes.
    count = max(3, round(hx * 2 / 0.36))
    for n in range(count):
        t = (n + 0.5) / count * 2 - 1
        for s in (-1, 1):
            b.beam((x + t * hx * 0.94, s * (hy + 0.02), top + 0.1), (x + t * hx * 0.5, s * hy * 0.14, top + 0.46 * k), 0.09, 0.07, p.STONE, ends=False)
    b.box(x, 0, top + 0.4 * k, hx * 1.05, 0.2, 0.17 * k, p.STONE[1], bevel=0.0, bottom=True)


def _pictures(b, x, y, side):
    """Flat carvings: a cloud over a horse. They lie 12 mm before the stone."""
    dark = tuple(v * 0.72 for v in p.STONE[2])
    goods.cloud(b, x - 0.12, y - 0.012, 2.72, 0.27, dark)
    with b.placed(x, y - 0.012, 1.9), b.solid():
        # A horse that walks to the gate.
        k = -side
        body = [(-0.3, 0.1), (0.18, 0.1), (0.3, 0.36), (0.42, 0.3), (0.46, 0.38), (0.3, 0.52), (0.14, 0.3), (-0.3, 0.3)]
        for part in ([body[0], body[1], body[6], body[7]], [body[1], body[2], body[5], body[6]], [body[2], body[3], body[4], body[5]], [(-0.29, -0.16), (-0.22, -0.16), (-0.2, 0.1), (-0.3, 0.1)], [(-0.12, -0.16), (-0.06, -0.16), (-0.12, 0.1), (-0.2, 0.1)], [(0.08, -0.16), (0.14, -0.16), (0.16, 0.1), (0.08, 0.1)], [(0.24, -0.02), (0.3, 0.02), (0.18, 0.18), (0.14, 0.1)], [(-0.3, 0.3), (-0.42, 0.04), (-0.36, 0.04), (-0.27, 0.2)]):
            b.face([(u * k, 0, z) for u, z in part][::k], dark)


def _yard(b):
    line = [(-1.75, GATE), (-X, GATE), (-X, BACK), (X, BACK), (X, GATE), (1.75, GATE)]
    walls.yard(b, line[::-1], 1.75, 0.34, walls.layers(1.75, step=0.44), step=3.0)
    # The gate: two red posts, brackets and a small roof.
    for s in (-1, 1):
        frame.column(b, s * 1.5, GATE, 0, 2.75, 0.15)
        frame.bracket(b, s * 1.5, GATE, 2.75, turn=90, wide=0.9)
    for z in (2.1, 2.5):
        b.beam((-1.95, GATE, z), (1.95, GATE, z), 0.14, 0.18, p.RED)
    for y in (-0.4, 0.4):
        b.beam((-2.0, GATE + y, 3.33), (2.0, GATE + y, 3.33), 0.13, 0.13, p.RED)
    for k in range(5):
        b.box(-0.9 + k * 0.45, GATE, 2.19, 0.07, 0.07, 0.24, p.RED, bevel=0.0)
    # A bronze burner in the form of the mountain (boshanlu). Its smoke is the mist between the peaks.
    with b.placed(0, -2.6, 0.04):
        b.box(0, 0, 0, 1.05, 1.05, 0.3, p.STONE, bevel=0.04)
        b.lathe(0, 0, 0.3, [(0.3, 0), (0.26, 0.07), (0.08, 0.14), (0.08, 0.34), (0.34, 0.5), (0.4, 0.68), (0.36, 0.7)], p.BRONZE, sides=10)
        for k, (d, h) in enumerate(((0.0, 0.62), (0.2, 0.36), (0.2, 0.42), (0.2, 0.32), (0.2, 0.4), (0.2, 0.34))):
            a = k * math.tau / 5
            b.lathe(math.cos(a) * d, math.sin(a) * d, 0.98, [(0.17, 0), (0.12, h * 0.5), (0.02, h)], p.BRONZE, sides=5, smooth=False, spin=a)
    # The post drum (jiangu) with its cloth, and the bells on the other side.
    _drum(b, 4.1, -2.5)
    _bells(b, -4.0, -2.4)
    # Rocks from the mountain, and old pines that hold on to them.
    for x, y, size in ((-5.35, -1.15, (1.25, 1.1, 1.9)), (-4.65, -1.2, (0.8, 0.7, 0.8)), (5.5, -0.75, (0.95, 0.9, 1.0)), (-5.6, 6.6, (1.1, 1.3, 2.3)), (5.6, 6.7, (1.0, 1.2, 1.7))):
        plants.rock(b, x, y, 0, size)
    plants.pine(b, -5.5, -0.25, 0, 1.05)
    plants.pine(b, 5.45, 0.1, 0, 1.2, seed=8)


def _drum(b, x, y):
    with b.placed(x, y, 0.02):
        b.lathe(0, 0, 0, [(0.55, 0), (0.5, 0.22), (0.2, 0.34)], p.STONE, sides=8, smooth=False)
        b.rod((0, 0, 0.3), (0, 0, 2.95), 0.055, p.RED, sides=7)
        r, long, z = 0.46, 0.55, 1.45
        rings = [[(u, math.cos(k * math.tau / 10) * q, z + math.sin(k * math.tau / 10) * q) for k in range(10)] for u, q in ((-long, r * 0.82), (-long * 0.45, r), (long * 0.45, r), (long, r * 0.82))]
        b.loft(rings, p.LACQUER, bottom=False, top=False)
        for u, flip in ((-long, -1), (long, 1)):
            b.face([(u, math.cos(k * math.tau / 10) * r * 0.82, z + math.sin(k * math.tau / 10) * r * 0.82) for k in range(10)][::flip], p.SILK)
        for u in (-long * 0.86, long * 0.86):
            b.rod((u - 0.03, 0, z), (u + 0.03, 0, z), r * 0.885, p.BRONZE, sides=10)
        # A canopy of cloth over the drum, and a bird on top.
        b.lathe(0, 0, 2.42, [(0.62, 0), (0.6, 0.1), (0.06, 0.34)], p.BLUE_GREEN, sides=8, smooth=False, bottom=True)
        for k in range(8):
            a = (k + 0.5) * math.tau / 8
            b.box(math.cos(a) * 0.55, math.sin(a) * 0.55, 2.12, 0.1, 0.1, 0.32, p.YELLOW if k % 2 else p.RED, bevel=0.0, bottom=True)
        b.lump(0, 0, 2.93, (0.34, 0.16, 0.17), p.YELLOW, sides=6, rough=0.05, small=True)
        b.beam((0.1, 0, 3.02), (0.2, 0, 3.17), 0.07, 0.07, p.YELLOW, up=(0, 1, 0))
        b.beam((-0.1, 0, 3.02), (-0.34, 0, 3.15), 0.12, 0.04, p.YELLOW, up=(0, 1, 0))


def _bells(b, x, y):
    """Bronze bells in a red frame, from large to small."""
    with b.placed(x, y, 0.02):
        for s in (-1, 1):
            b.box(s * 1.1, 0, 0, 0.3, 0.6, 0.2, p.STONE, bevel=0.03)
            b.box(s * 1.1, 0, 0.18, 0.14, 0.14, 1.65, p.RED, bevel=0.0)
        b.box(0, 0, 1.72, 2.75, 0.15, 0.17, p.RED, bevel=0.0, bottom=True)
        for s in (-1, 1):
            b.beam((s * 1.36, 0, 1.82), (s * 1.55, 0, 2.0), 0.13, 0.13, p.YELLOW, up=(0, 1, 0))
        u = -0.8
        for k in range(5):
            size = 0.42 - k * 0.055
            b.beam((u, 0, 1.6), (u, 0, 1.73), 0.035, 0.05, p.INK, up=(0, 1, 0), ends=False)
            b.lathe(u, 0, 1.62 - size * 1.25, [(size * 0.52, 0), (size * 0.46, size * 0.6), (size * 0.36, size * 1.25)], p.BRONZE, sides=8, bottom=True)
            u += size * 0.5 + 0.23


def _hall(b):
    y0 = HALL.y - D
    terrace(b, -W - 0.55, y0 - 1.35, W + 0.55, HALL.y + D + 0.4, F, color=p.STONE)
    for k in range(3):
        b.box(0, y0 - 1.35 - 0.16 - k * 0.32, 0, 2.9, 0.33, F - 0.155 * (k + 1), p.STONE, bevel=0.03)
    for s in (-1, 1):
        b.beam((s * 1.6, y0 - 1.3, F + 0.02), (s * 1.6, y0 - 2.36, 0.12), 0.24, 0.24, p.STONE[1])
    with HALL.at(b):
        long = 2 * W
        doors = [walls.door(long / 2, 2.0, 2.45), *(walls.lattice(u, 1.35, 1.15, 0.95, 5) for u in (1.05, 3.02, 6.98, 8.95))]
        walls.house(b, HALL.corners, HALL.h, [doors, [walls.lattice(3.2, 1.2, 0.8, 1.6, 6)], [], [walls.lattice(3.2, 1.2, 0.8, 1.6, 6)]], step=1.6)
        ring = HALL.corners
        frame.studs(b, ring[0], ring[1], [0.05, 2.03, 3.85, 6.15, 7.97, long - 0.05], HALL.h, (0.72,), skip=[(3.85, 6.15)])
        for n in (1, 2, 3):
            size = long if n == 2 else 2 * D
            frame.studs(b, ring[n], ring[(n + 1) % 4], [0.05, size / 3, size * 2 / 3, size - 0.05], HALL.h, (1.2,) if n == 2 else ())
        with b.indoors():
            furniture.boards(b, -W + 0.27, -D + 0.27, W - 0.27, D - 0.27, 0.007, 0.6, p.WOOD)
        # The veranda: posts, brackets and the beam under the eave.
        top = HALL.h - 0.95 * HALL.rise / D - 0.2
        for x in (-4.75, -2.95, -1.25, 1.25, 2.95, 4.75):
            frame.column(b, x, -D - 0.93, 0, top - 0.5, 0.15)
            frame.bracket(b, x, -D - 0.93, top - 0.5, wide=1.15)
        b.beam((-5.5, -D - 0.93, top + 0.08), (5.5, -D - 0.93, top + 0.08), 0.19, 0.18, p.RED)
        for x in (-4.75, -2.95, 2.95):
            b.beam((x, -D - 0.93, top - 0.62), (x + 1.8, -D - 0.93, top - 0.62), 0.1, 0.15, p.RED)
        for s in (-1, 1):
            frame.rail(b, [(s * 1.25, -D - 0.93), (s * 4.75, -D - 0.93)][::s], 0, 0.6, posts=1.8)


def _inside(i):
    y1 = HALL.y + D - 0.3
    # The altar: a painted mountain on the back wall, and before it the tablet of the mountain with a disc of jade.
    with i.placed(0, y1 - 0.02, F + 0.95):
        i.box(0, 0, 0, 4.6, 0.06, 2.0, p.LACQUER, bevel=0.0, bottom=True)
        i.face([(-2.18, -0.04, 0.12), (2.18, -0.04, 0.12), (2.18, -0.04, 1.88), (-2.18, -0.04, 1.88)], p.SILK)
        for n, (x, w, h, shade) in enumerate(((-1.15, 1.0, 0.95, p.BLUE_GREEN), (1.15, 1.0, 1.05, p.BLUE_GREEN), (0.0, 1.25, 1.5, p.GREEN), (-0.6, 0.6, 0.62, p.rgb("48696A")), (0.62, 0.6, 0.7, p.rgb("48696A")))):
            y = -0.052 - n * 0.008
            i.face([(x - w, y, 0.13), (x + w, y, 0.13), (x + w * 0.45, y, 0.13 + h * 0.6), (x + w * 0.12, y, 0.13 + h), (x - w * 0.12, y, 0.13 + h), (x - w * 0.5, y, 0.13 + h * 0.62)], shade)
        for x, z, s in ((-1.55, 1.45, 0.34), (1.45, 1.55, 0.3), (-0.75, 1.62, 0.24)):
            goods.cloud(i, x, -0.11, z, s, p.RED[0], 1 if x < 0 else -1)
    i.box(0, 5.75, F, 3.4, 1.0, 0.32, p.STONE, bevel=0.03)
    i.box(0, 5.95, F + 0.32, 2.1, 0.5, 0.62, p.LACQUER, bevel=0.0)
    i.box(0, 5.95, F + 0.94, 2.3, 0.62, 0.08, p.INK, bevel=0.0, bottom=True)
    ring = [(math.cos(k * math.tau / 12), math.sin(k * math.tau / 12)) for k in range(12)]
    with i.placed(0, 5.95, F + 1.42):
        with i.solid():
            jade = p.rgb("9DB89A")
            for (a, c), (d, e) in zip(ring, ring[1:] + ring[:1]):
                for y, flip in ((-0.04, 1), (0.04, -1)):
                    i.face([(a * 0.13, y, c * 0.13), (a * 0.36, y, c * 0.36), (d * 0.36, y, e * 0.36), (d * 0.13, y, e * 0.13)][::flip], jade)
                i.face([(a * 0.36, 0.04, c * 0.36), (d * 0.36, 0.04, e * 0.36), (d * 0.36, -0.04, e * 0.36), (a * 0.36, -0.04, c * 0.36)], tuple(v * 0.85 for v in jade))
                i.face([(a * 0.13, -0.04, c * 0.13), (d * 0.13, -0.04, e * 0.13), (d * 0.13, 0.04, e * 0.13), (a * 0.13, 0.04, c * 0.13)], tuple(v * 0.7 for v in jade))
        i.box(0, 0, -0.41, 0.62, 0.22, 0.09, p.DARK_WOOD, bevel=0.0)
    for s in (-1, 1):
        goods.vase(i, s * 0.8, 5.95, F + 1.02, 0.42)
        goods.lamp(i, s * 2.05, 5.75, F, 1.15)
        # Bronze pots with three feet (ding) hold the meat and the grain.
        _ding(i, s * 1.15, 5.45, F + 0.32, 0.36, p.MILLET[1] if s > 0 else p.RED[2])
        goods.screen(i, s * 3.55, 5.9, F, 1.5, 1.45)
        # Two free posts carry the roof over the altar.
        frame.column(i, s * 2.6, 4.3, F, HALL.h - 0.05, 0.16)
    goods.mat(i, 0, 4.05, F + 0.007, 2.0, 1.1, color=p.RED[1], edge=p.INK)
    goods.low_table(i, 0, 4.98, F, 1.5, 0.45, 0.32)
    for k in range(3):
        goods.bowl(i, -0.45 + k * 0.45, 4.98, F + 0.32, 0.22, p.INK if k == 1 else p.LACQUER, fill=(p.BUN[0], p.MILLET[0], p.RED[1])[k])
    # Chests for the robes, and stones that ring (qing) in their frame.
    goods.chest(i, -4.3, 4.3, F, 1.0, turn=90)
    goods.chest(i, -4.3, 2.9, F, 1.0, turn=90)
    with i.placed(4.1, 3.3, F, turn=-90):
        for s in (-1, 1):
            i.box(s * 0.95, 0, 0, 0.12, 0.5, 0.1, p.INK, bevel=0.0)
            i.box(s * 0.95, 0, 0, 0.1, 0.1, 1.55, p.RED, bevel=0.0)
        i.box(0, 0, 1.5, 2.2, 0.11, 0.12, p.RED, bevel=0.0, bottom=True)
        for k in range(5):
            u, q = -0.68 + k * 0.34, 0.2 - k * 0.016
            i.beam((u, 0, 1.2), (u, 0, 1.51), 0.02, 0.03, p.INK, up=(0, 1, 0), ends=False)
            prism(i, [(u - q * 0.95, 0.98 - q * 0.6), (u - q * 0.6, 0.98 - q * 1.0), (u, 1.22 - q * 0.75), (u + q * 0.5, 0.98 - q * 0.5), (u + q * 0.8, 0.98), (u, 1.24)], -0.03, 0.03, p.BLUE_GREEN)


def _ding(part, x, y, z, size, fill):
    s = size
    for k in range(3):
        a = k * math.tau / 3 + 0.5
        part.beam((x + math.cos(a) * 0.34 * s, y + math.sin(a) * 0.34 * s, z), (x + math.cos(a) * 0.3 * s, y + math.sin(a) * 0.3 * s, z + 0.5 * s), 0.13 * s, 0.13 * s, p.BRONZE)
    part.lathe(x, y, z + 0.36 * s, [(0.26 * s, 0), (0.5 * s, 0.22 * s), (0.52 * s, 0.5 * s)], p.BRONZE, sides=9, bottom=True, top=False)
    goods.disc(part, x, y, z + 0.8 * s, 0.5 * s, fill, 9)
    for side in (-1, 1):
        part.box(x + side * 0.5 * s, y, z + 0.8 * s, 0.09 * s, 0.24 * s, 0.32 * s, p.BRONZE, bevel=0.0)


def _site(m):
    a = [(HALL, (-W, -D), (-1.0, -D)), (HALL, (1.0, -D), (W, -D)), (HALL, (W, -D), (W, D)), (HALL, (W, D), (-W, D)), (HALL, (-W, D), (-W, -D))]
    yards = [((-X, GATE), (-X, BACK), 1.5), ((X, BACK), (X, GATE), 1.5), ((-X, GATE), (-1.8, GATE), 1.5), ((1.8, GATE), (X, GATE), 1.5)]
    site(m, [HALL], a, 1.8, yards=yards, base=(-X, -8.4, X, BACK))
    for part, rows in ((m.stages[1], 2), (m.stages[2], 3)):
        for s in (-1, 1):
            _pillar(part, s * 2.75, PILLARS, s, rows)
    heap(m.stages[2], 0.4, -2.6, 1.5)
