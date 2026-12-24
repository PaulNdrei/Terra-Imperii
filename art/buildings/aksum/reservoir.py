"""The reservoir: a basin of cut stone that keeps the rain of the summer, with wide steps to the water and a terrace that drinks from it."""

from kit import furniture

from shared import goods, ground, palette as p, plants, roofs, walls

TOP, WATER, BED = 1.5, 0.7, 0.3
X, Y0, Y1 = 5.7, -3.6, 5.0  # the outside of the rim
IX, IY0, IY1 = 4.5, -2.5, 3.9  # the basin
STEP, RUN = [1.36, 1.2, 1.04, 0.9, 0.78], 0.42  # the heights of the steps to the water, and how deep each one is
WX, WY = IX - len(STEP) * RUN, IY0 + len(STEP) * RUN  # where the water begins
OUT = 0.35
CORNERS = [
    (-X, Y0), (-2.6, Y0), (-2.6, Y0 - OUT), (2.6, Y0 - OUT), (2.6, Y0), (X, Y0), (X, -0.9), (X + OUT, -0.9), (X + OUT, 2.3), (X, 2.3),
    (X, Y1), (2.2, Y1), (2.2, Y1 + OUT), (-2.2, Y1 + OUT), (-2.2, Y1), (-X, Y1), (-X, 2.3), (-X - OUT, 2.3), (-X - OUT, -0.9), (-X, -0.9),
]  # fmt: skip
# The rectangles that fill the outline: the basin with its rim, and the four parts that stand out.
FLOOR = [(-X, Y0, X, Y1), (-2.6, Y0 - OUT, 2.6, Y0), (-2.2, Y1, 2.2, Y1 + OUT), (X, -0.9, X + OUT, 2.3), (-X - OUT, -0.9, -X, 2.3)]
STEPS = [(0.66, 0.48), (0.34, 0.96), (0.03, TOP)]
SHED = (-5.1, -6.0)
FRONT = Y0 - OUT
STONE = p.PALE_GRAY + p.GRAY[:2] + p.FLAG


def build(m):
    b = m.body
    ground.yard(b, [(-7.0, -4.2), (-6.8, -7.0), (-2.0, -7.6), (3.4, -7.5), (6.6, -6.6), (7.3, -3.4), (6.7, 5.6), (-6.7, 5.6)], 0.02, soft=1)
    _rim(b)
    _basin(b)
    _stair(b)
    _shed(b, m.roof)
    _outlet(b)
    _hill(b)
    m.marker("Door", 0, FRONT - 3.0, 0)
    m.work((-1.6, IY0 + 1.9, 0.78, 180), (1.2, IY0 + 1.9, 0.78, 180), (3.05, Y0 - 1.35, 0.02, 90))
    m.marker("Store", -2.4, -7.3, 0.02)
    _site(m.stages)


def _rim(part, share=1.0, steps=STEPS):
    walls.foot(part, CORNERS, steps, stone=1.05, open=share < 1)
    if share < 1:
        return
    z = TOP + 0.012
    for x0, y0, x1, y1 in ((-X, Y0, X, IY0), (-X, IY1, X, Y1), (-X, IY0, -IX, IY1), (IX, IY0, X, IY1), (-2.6, FRONT, 2.6, Y0), (-2.2, Y1, 2.2, Y1 + OUT), (X, -0.9, X + OUT, 2.3), (-X - OUT, -0.9, -X, 2.3)):
        ground.flags(part, x0, y0, x1, y1, z, 1.15)


def _basin(part, water=True):
    """Two sides of the basin are walls. The front and the right side are steps, so many people reach the water at any height."""
    rows = [(BED + (TOP - BED) * k / 4, BED + (TOP - BED) * (k + 1) / 4, (0.0, 0.03, 0.0, 0.05)[k], False) for k in range(4)]
    for a, b, ends in (((-IX, IY0), (-IX, IY1), (0, -1)), ((-IX, IY1), (IX, IY1), (-1, 0))):
        length = b[0] - a[0] + b[1] - a[1]
        with part.along(a, b):
            walls.stone_face(part, length, rows[:2], [], ends, p.DAMP, 0.95, 0, p.DAMP)  # the water rises to here after the rain
            walls.stone_face(part, length, rows[2:], [], ends, p.GRAY + p.FLAG, 0.95, 0, p.PALE_GRAY)
    for x, y, w, d in ((0, IY0 - 0.14, IX * 2 + 0.56, 0.3), (0, IY1 + 0.14, IX * 2 + 0.56, 0.3), (-IX - 0.14, (IY0 + IY1) / 2, 0.3, IY1 - IY0), (IX + 0.14, (IY0 + IY1) / 2, 0.3, IY1 - IY0)):
        part.box(x, y, 0.6, w, d, TOP - 0.565, p.GRAY, bevel=0.0)  # the curb around the basin
    for k, z in enumerate(STEP):
        tones = STONE if z > 1.0 else p.DAMP
        x1, y0 = IX - k * RUN, IY0 + k * RUN
        for n in range(4):  # each step is a row of long blocks
            a, b = -IX + (x1 + IX) * n / 4, -IX + (x1 + IX) * (n + 1) / 4
            part.box((a + b) / 2, y0 + RUN / 2, 0, b - a - 0.012, RUN + 0.004, z, tones, bevel=0.03)
        for n in range(3):
            a, b = y0 + RUN + (IY1 - y0 - RUN) * n / 3, y0 + RUN + (IY1 - y0 - RUN) * (n + 1) / 3
            part.box(x1 - RUN / 2, (a + b) / 2, 0, RUN + 0.004, b - a - 0.012, z, tones, bevel=0.03)
    if not water:
        roofs.floor(part, -IX, WY, WX, IY1, BED, p.FLAG, 1.6)
        return
    # The water is dark in the middle and pale at the stones.
    x, y, w, d = (WX - IX) / 2, (WY + IY1) / 2, (WX + IX) / 2 + 0.06, (IY1 - WY) / 2 + 0.06
    ring = [(-1, -1), (-0.3, -1), (0.4, -1), (1, -1), (1, -0.2), (1, 0.4), (1, 1), (0.2, 1), (-0.5, 1), (-1, 1), (-1, 0.3), (-1, -0.4)]
    rows = [[(x + u * (w * k - m), y + v * (d * k - m), WATER) for u, v in ring] for k, m in ((1, 0), (1, 0.45), (0.62, 0.2), (0.2, 0))]
    part.loft(rows, lambda r, _s: part.pick(p.POOL[min(r, 2)], 0.02), smooth=False)
    for x, y, tall in ((-4.2, 3.6, 1.0), (-3.85, 3.7, 0.8), (-4.3, 3.1, 0.75), (-4.25, -0.1, 0.7), (-2.9, 3.72, 0.6), (1.9, 3.7, 0.75)):
        plants.grass(part, x, y, WATER - 0.03, tall, blades=7, color=p.REED)  # reeds stand where nobody walks


def _stair(b, count=8):
    ground.stair(b, 0, FRONT - 0.03 - count * 0.3, 90, 2.6, TOP, count, run=0.3, color=p.PALE_GRAY, bevel=0.024)
    for s in (-1, 1):
        for k, h in enumerate((0.55, 1.0, 1.5)):
            b.box(s * 1.56, FRONT - 1.95 + k * 0.72, 0, 0.5, 0.72, h, p.GRAY, bevel=0.03)


def _shed(body, roof):
    """A roof of earth on four posts, where people rest and wait."""
    x, y = SHED
    for sx in (-1, 1):
        for sy in (-1, 1):
            furniture.post(body, x + sx * 1.15, y + sy * 0.75, 0.0, 2.3, 0.16, color=p.BEAM, stone=False)
            body.box(x + sx * 1.15, y + sy * 0.75, 0, 0.36, 0.36, 0.16, p.GRAY, bevel=0.03)
    corners = walls.rectangle(x - 1.25, y - 0.85, x + 1.25, y + 0.85)
    roofs.flat(roof, [(*corners[0], *corners[2])], corners, 2.3, heads=0.56, slab=0.8)
    goods.jar(roof, x + 0.7, y + 0.3, 2.3 + roofs.UP, 0.6)
    body.box(x, y + 0.55, 0, 1.75, 0.4, 0.38, p.GRAY, bevel=0.03)
    body.box(x, y + 0.55, 0.375, 1.85, 0.46, 0.065, p.SLATE, bevel=0.0, bottom=True)
    for k in range(3):
        goods.jar(body, x + 2.05 + k * 0.62, y - 0.75 + (k % 2) * 0.35, 0.02, 0.84 - k * 0.07, color=p.CLAY[k])


def _outlet(b):
    """A stone pipe lets the water into a trough, and from there it goes to the grain on the terrace."""
    b.box(4.35, Y0 - 0.55, 0.62, 0.42, 0.9, 0.1, p.PALE_GRAY, bevel=0.0, bottom=True)
    for s in (-1, 1):
        b.box(4.35 + s * 0.17, Y0 - 0.55, 0.715, 0.1, 0.9, 0.12, p.PALE_GRAY, bevel=0.0)
    b.box(4.35, Y0 - 0.55, 0.715, 0.24, 0.89, 0.05, p.WATER[1], bevel=0.0)
    b.box(4.35, Y0 - 1.02, 0.36, 0.22, 0.05, 0.4, p.WATER[1], bevel=0.0)
    goods.trough(b, 4.35, Y0 - 1.35, 0.02, 1.7, 0.9, 0.6, notch=0.18)
    # What runs over goes through the notch and a stone channel into the soil of the terrace. The water never climbs.
    y = Y0 - 1.35
    b.box(5.12, y, 0.42, 0.18, 0.178, 0.03, p.WATER[1], bevel=0.0)
    b.box(5.62, y, 0.3, 0.84, 0.34, 0.08, p.PALE_GRAY, bevel=0.0, bottom=True)
    for s in (-1, 1):
        b.box(5.62, y + s * 0.13, 0.375, 0.84, 0.08, 0.1, p.PALE_GRAY, bevel=0.0)
    b.box(5.625, y, 0.375, 0.85, 0.178, 0.045, p.WATER[1], bevel=0.0)
    b.box(6.06, y, 0.14, 0.04, 0.17, 0.27, p.WATER[1], bevel=0.0)
    ground.terrace(b, [(5.75, -7.1), (7.75, -6.9), (7.95, -4.6), (5.75, -4.6)], 0.22, rows=2, gap=0.4)
    ground.terrace(b, [(6.75, -4.35), (8.3, -4.35), (8.45, -1.4), (6.75, -1.4)], 0.62, rows=2, gap=0.4)
    plants.olive(b, 7.5, 1.6, 0, 2.9, 2.0, seed=3)
    plants.juniper(b, -7.3, 0.9, 0, 4.4, 1.9, seed=2)
    for x, y in ((-6.9, -0.6), (-6.9, -2.3), (7.0, 0.0)):
        plants.grass(b, x, y, 0, 0.6)


def _hill(b):
    """The basin leans on a slope. A channel along the slope catches the rain and leads it over the rim."""
    z, y = 1.46, Y1 + 0.95
    path = [(-X - 0.2, Y1 - 2.2, -1, 0.2, 0.15, 0.3), (-X, Y1 - 0.9, -1, 0.3, 0.8, 0.8), (-X, Y1, -0.6, 0.8, 1, 1)]
    path += [(-X + k * 1.9, Y1, 0, 1, 1, 1) for k in range(1, 6)] + [(X, Y1, 0.6, 0.8, 1, 1), (X, Y1 - 0.9, 1, 0.3, 0.8, 0.7), (X + 0.2, Y1 - 2.0, 1, 0.2, 0.15, 0.3)]
    ground.bank(b, path, 1.42, 2.5, tufts=(1, 4, 6, 8), slope=((1, 0), (0.82, 0.5), (0.62, 0.92), (0.3, 1.0), (-0.02, 1.0)))
    for x0, x1, low in ((-4.6, -0.36, y), (-4.6, 0.36, y + 0.44)):
        count = round((x1 - x0) / 0.75)
        for k in range(count):
            b.box(x0 + (x1 - x0) * (k + 0.5) / count, low, z - 0.3, (x1 - x0) / count - 0.02, 0.2, 0.46 + b.rng.uniform(-0.03, 0.03), p.GRAY, bevel=0.0)
    # The rain of the slope runs into a small tank, where the mud sinks. There the channel begins.
    x0 = -5.05
    for s in (-1, 1):
        b.box(x0, y + 0.22 + s * 0.52, z - 1.0, 1.1, 0.2, 1.2, p.GRAY, bevel=0.0)
    b.box(x0 - 0.45, y + 0.22, z - 1.0, 0.2, 0.83, 1.2, p.GRAY, bevel=0.0)
    b.box(x0 + 0.05, y + 0.22, z - 0.3, 0.79, 0.83, 0.39, p.WATER[1], bevel=0.0)
    for s in (-1, 1):
        for k in range(3):
            y0 = IY1 + 0.02 + k * 0.68
            b.box(s * 0.26, y0 + 0.33, z - 0.3, 0.2, 0.67, 0.46, p.GRAY, bevel=0.0)
    b.box(0.26, y + 0.1, z - 0.3, 0.2, 0.66, 0.46, p.GRAY, bevel=0.0)
    b.box(-2.22, y + 0.22, z - 0.3, 4.76, 0.26, 0.39, p.WATER[1], bevel=0.0)
    b.box(0, (IY1 + y + 0.3) / 2, z - 0.3, 0.34, y + 0.34 - IY1, 0.385, p.WATER[1], bevel=0.0)
    b.box(0, IY1 - 0.07, WATER - 0.05, 0.32, 0.06, z + 0.1 - WATER, p.WATER[2], bevel=0.0)


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, Y0, X, Y1, pile=(2.8, 1.6), beams=(-3.0, -0.6), out=0.7)
    ground.fill(one, FLOOR)
    ground.stones(one, -2.6, 2.6, 11, p.GRAY)
    walls.foot(one, CORNERS, STEPS[:1], stone=1.4, open=True)
    for part in (two, three):
        ground.yard(part, ground.around(-X, Y0, X, Y1, 1.0), 0.02, soft=1)
        x, y = SHED
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.box(x + sx * 1.15, y + sy * 0.75, 0, 0.16, 0.16, 2.15 if part is three else 1.6, p.BEAM, bevel=0.0)
    _rim(two, 0.5, STEPS[:2])
    ground.fill(two, FLOOR, 0.03)
    ground.stones(two, 1.8, 0.4, 11, p.GRAY)
    ground.stones(two, -2.2, 2.0, 11, p.GRAY)
    ground.wood(two, -1.6, -0.9, 2.6)
    ground.ladder(two, (3.6, IY0 + 1.6, 0.03), (3.6, Y0 + 0.1, 1.2), 0.5, 5)
    _rim(three)
    _basin(three, water=False)
    _stair(three, 8)
    for s in (-1, 1):  # two long beams lie on the posts, and they carry the short ones
        three.box(x, y + s * 0.75, 2.14, 2.7, 0.17, 0.155, p.BEAM, bevel=0.0, bottom=True)
    ground.beams(three, x - 1.25, y - 0.85, x + 1.25, y + 0.85, 2.3, share=0)
