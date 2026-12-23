"""The iron works: two furnaces at the ends of a low yard, six pipes with bellows that give them air, and a hill of slag."""

import math

from kit import props

from shared import goods, ground, palette as e, plants, straw, walls

F = 0.03
X, Y0, Y1 = 4.8, -2.35, 2.35  # the inside of the low yard
FURNACES = [(-4.2, 0.1), (4.2, 0.1)]  # they grow out of the end walls
SHELTER = 2.3  # the radius of the round roof
H = 2.45


def build(m):
    b = m.body
    ground.yard(b, [(-6.4, -5.2), (0, -6.0), (6.4, -5.3), (7.2, 0), (6.7, 4.8), (0, 5.4), (-6.3, 4.6), (-7.1, 0)], 0.024)
    ground.yard(b, [(-X, Y0), (X, Y0), (X, Y1), (-X, Y1)], F + 0.012, color=e.CHARCOAL[1:2] + e.FLOOR[1:2], soft=0)
    _bank(b)
    for x, y in FURNACES:
        side = 1 if x < 0 else -1
        _furnace(b, x, y)
        for k, a in enumerate((-50, 0, 50)):
            _air(b, x, y, a if side > 0 else 180 - a)
    straw.shade(b, m.roof, 0, 0, SHELTER, h=H, rise=1.75, posts=6, turn=0, layers=5, points=26, eave=0.45)
    _goods(b, m.interior)
    m.marker("Door", 0, -4.9, 0)
    m.work((-2.7, 1.2, F + 0.012, -90), (2.7, -1.0, F + 0.012, 90), (3.4, -4.95, F, 180), (-4.1, -4.75, F, -123))
    m.marker("Store", 0.2, 1.35, F + 0.012)
    _site(m.stages)


def _bank(b):
    """Walls of red brick with earth behind them, so the yard looks sunken. The front is open in the middle."""
    corners = walls.rectangle(-X - 0.32, Y0 - 0.32, X + 0.32, Y1 + 0.32)
    for n in range(4):
        a, c = corners[n], corners[(n + 1) % 4]
        # The earth goes around the corner as a part of a cone.
        turn = [math.radians(-90 + n * 90 - 90 + 30 * k) for k in range(4)]
        foot = [(a[0] + math.cos(t) * 0.85, a[1] + math.sin(t) * 0.85, 0.0) for t in turn]
        for p, q in zip(foot, foot[1:]):
            b.face([p, q, (a[0], a[1], 0.6)], b.pick(e.EARTH, 0.03))
        length = math.dist(a, c)
        spans = [(0, length / 2 - 1.05), (length / 2 + 1.05, length)] if n == 0 else [(0, length)]
        with b.along(a, c):
            for low, high in spans:
                count = max(1, round((high - low) / 0.8))
                step = (high - low) / count
                for i in range(count):
                    for row in range(3):
                        b.box(low + step * (i + 0.5), 0.16, row * 0.25, step - 0.002, 0.32 - (row % 2) * 0.03, 0.25, e.BRICKS, bevel=0.0)
                b.face([(low, -0.85, 0.0), (high, -0.85, 0.0), (high, 0.0, 0.6), (low, 0.0, 0.6)], b.pick(e.EARTH, 0.03))
                for u, flip in ((low, 1), (high, -1)):
                    b.face([(u, -0.85, 0), (u, 0.0, 0.6), (u, 0.0, 0)][::flip], b.pick(e.EARTH, 0.03))


def _furnace(part, x, y, share=1.0, fire=True):
    """A tower of brick and clay, narrow at the top, with a glowing mouth for the slag at the front."""
    line = [(0.72, 0), (0.75, 0.3), (0.68, 0.8), (0.52, 1.35), (0.42, 1.85), (0.45, 1.95)]
    line = [p for p in line if p[1] <= 1.95 * share + 0.01]
    tones = [part.pick(e.BRICKS if share < 1 or i % 3 else e.MUD_BRICKS, 0.05) for i in range(60)]
    part.lathe(x, y, F, line, lambda i, s: tones[(i * 12 + s) % 60], sides=12, top=False, smooth=False)
    top = line[-1]
    part.lathe(x, y, F, [top, (top[0] - 0.14, top[1] + 0.001), (top[0] - 0.12, top[1] - 0.3)], e.SOOT, sides=12, top=False, smooth=False)
    part.lathe(x, y, F + top[1] - 0.27, [(top[0] - 0.1, 0), (0.05, 0.08)], lambda *_: e.EMBER if fire else e.SOOT, sides=10)
    if not fire:
        return
    for z in (0.62, 1.3):
        r = 0.71 if z < 1 else 0.535
        part.lathe(x, y, F + z, [(r - 0.02, -0.05), (r + 0.05, -0.03), (r + 0.05, 0.05), (r - 0.02, 0.07)], e.MUD_DARK, sides=12, top=False, smooth=False)
    part.box(x, y - 0.68, F, 0.66, 0.26, 0.62, e.MUD_DARK, bevel=0.05)
    part.box(x, y - 0.78, F + 0.03, 0.4, 0.12, 0.42, e.SOOT, bevel=0.0)
    part.box(x, y - 0.81, F + 0.05, 0.28, 0.1, 0.26, e.EMBER, bevel=0.0)
    goods.flames(part, x, y, F + top[1] - 0.22, 0.2)
    # The slag runs out and becomes hard.
    for k in range(4):
        part.lump(x + part.rng.uniform(-0.12, 0.12), y - 1.0 - k * 0.2, F, (0.36 - k * 0.04, 0.3, 0.1), e.EMBER if k == 0 else e.SLAG, sides=6, small=True)


def _air(b, x, y, angle):
    """A pipe of clay from a pair of lungs, the pot bellows, into the furnace."""
    a = math.radians(angle)
    c, s = math.cos(a), math.sin(a)
    b.rod((x + c * 0.55, y + s * 0.55, F + 0.24), (x + c * 1.22, y + s * 1.22, F + 0.13), 0.075, e.CLAY, sides=7, radius_b=0.1, end_color=e.SOOT)
    goods.bellows(b, x + c * 1.42, y + s * 1.42, F, turn=angle - 90)


def _goods(b, i):
    # The hill of slag stands behind the yard. At Meroe such hills are as high as houses.
    for x, y, w, h in ((3.4, 4.25, 3.3, 1.75), (1.6, 4.4, 2.3, 1.05), (4.9, 3.9, 2.0, 0.95)):
        b.lump(x, y, -0.02, (w, w * 0.62, h), e.SLAG, sides=11, rough=0.13, vary=0.09)
    for k in range(9):
        b.lump(1.0 + k * 0.62, 3.25 + b.rng.uniform(-0.12, 0.2), 0, (0.36, 0.32, 0.22), e.SLAG, sides=6, small=True, rough=0.2)
    goods.tool(b, 2.7, 3.15, 0.02, "shovel", turn=0, tilt=22)
    # Charcoal, wood of acacia and red ore wait at the sides.
    goods.lumps(b, -3.6, 3.95, F, 2.1, e.CHARCOAL, count=12)
    props.log_pile(b, -1.2, 4.1, F, length=1.7, across=4, rows=3, radius=0.13, stakes=False)
    goods.lumps(b, -5.1, -4.1, F, 1.5, e.ORE, count=11)
    goods.basket(b, -3.3, -4.0, F, 0.6, fill=e.ORE)
    goods.basket(b, -2.65, -4.3, F, 0.55, fill=e.CHARCOAL)
    goods.tool(b, -1.9, -3.62, F + 0.03, "pick", turn=0, tilt=52)
    _smith(b)
    # New pipes dry in a rack beside the way in.
    for k in range(5):
        i.rod((-0.5 + (k % 3) * 0.24 + (k // 3) * 0.12 + 0.2, 0.9 - 1.6, F + 0.12 + (k // 3) * 0.134), (-0.5 + (k % 3) * 0.24 + (k // 3) * 0.12 + 0.2, 0.9 - 0.9, F + 0.12 + (k // 3) * 0.134), 0.09, e.CLAY, sides=7, end_color=e.SOOT)
    goods.jar(i, 1.75, 1.8, F + 0.012, 0.85)
    goods.pot(i, -1.5, -1.45, F + 0.012, 0.42)
    for k in range(3):
        i.lump(0.55 + k * 0.32, 1.35, F, (0.34, 0.3, 0.2), e.SLAG[3], sides=7, small=True)


def _smith(b):
    """The smith makes axes and heads of arrows from the raw iron."""
    x, y = 3.4, -4.3
    b.rod((x, y, 0), (x, y, 0.5), 0.27, e.ACACIA, sides=8, end_color=e.WOOD[1])
    b.box(x, y, 0.49, 0.42, 0.26, 0.16, e.IRON, bevel=0.03, taper=1.08)
    b.box(x + 0.04, y, 0.655, 0.26, 0.07, 0.045, e.EMBER, bevel=0.0)
    b.lathe(4.55, -4.2, F, [(0.36, 0), (0.38, 0.22), (0.28, 0.24)], e.BRICKS, sides=9, smooth=False, top=False)
    b.lathe(4.55, -4.2, F + 0.17, [(0.32, 0), (0.1, 0.09)], e.CHARCOAL, sides=9, wobble=0.05)
    b.lathe(4.55, -4.2, F + 0.23, [(0.17, 0), (0.05, 0.08)], e.EMBER, sides=7, wobble=0.1)
    goods.table(b, 5.5, -3.75, F, 0.5, 1.4, 0.55)
    for k in range(5):
        # Heads of arrows with barbs.
        with b.placed(5.35, -4.25 + k * 0.14, F + 0.555, turn=90):
            b.box(0, 0, 0, 0.05, 0.2, 0.025, e.IRON, bevel=0.0)
            b.box(0, 0.08, 0.004, 0.11, 0.05, 0.026, e.IRON, bevel=0.0)
    for k in range(2):
        with b.placed(5.55, -3.5 + k * 0.32, F + 0.55, turn=80 + k * 12):
            b.beam((0, -0.3, 0.03), (0, 0.35, 0.03), 0.045, 0.045, e.WOOD)
            b.box(0.08, 0.28, 0.0, 0.24, 0.15, 0.055, e.IRON, bevel=0.0)
    for x, y in ((-6.9, 1.4), (6.9, 1.2), (6.6, -4.9), (-5.9, 3.9)):
        plants.grass(b, x, y, 0, 0.55)


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X - 0.3, Y0 - 0.3, X + 0.3, Y1 + 0.3, bricks=False)
    ground.drying(one, 0.5, 0, 6, 4, e.BRICKS)
    for x, y in FURNACES:
        one.lathe(x, y, 0.03, [(0.75, 0), (0.75, 0.13), (0.45, 0.13), (0.45, 0)], e.BRICKS, sides=12, smooth=False, top=False)
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, [(-6.4, -5.2), (0, -5.8), (6.4, -5.2), (6.7, 4.6), (0, 5.2), (-6.4, 4.6)], 0.024)
        _bank(part)
        for x, y in FURNACES:
            _furnace(part, x, y, share, fire=False)
        for k in range(6):
            a = math.tau * k / 6
            part.rod((math.cos(a) * SHELTER * 0.9, math.sin(a) * SHELTER * 0.9, 0), (math.cos(a) * SHELTER * 0.9, math.sin(a) * SHELTER * 0.9, H), 0.07, e.ACACIA, sides=6)
    ground.stack(two, 0.2, 0.2, colors=e.BRICKS)
    straw.ribs(three, 0, 0, H + 0.1, SHELTER, 1.75, count=12, rings=3, bulge=0.3)
    goods.heap(three, 0, 0, 0.05, 1.6, e.THATCH)
