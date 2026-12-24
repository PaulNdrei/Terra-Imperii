"""The lime kiln: a round pile of green wood, five metres wide, with broken limestone on its top. Nobody builds walls for it.

Fire goes in through the hole in the middle. After one day and a half, white lime lies in the ash.
"""

import math

from shared import goods, ground, home, outline, palette as p, thatch, walls

X, Y, R = -2.1, 0.5, 2.5  # the middle of the pile and its radius
HOLE = 0.42
LOG = 0.085
STEP = LOG * 1.8  # from one row to the next one
ROWS = 7
SHED = (3.55, 1.75)
SX, SY, H = 1.75, 1.3, 2.45
POSTS = [(sx * (SX - 0.1), sy * (SY - 0.1)) for sx in (-1, 1) for sy in (-1, 1)]


def build(m):
    b = m.body
    ground.yard(b, [(-4.9, -1.6), (-3.2, -3.6), (0, -4.2), (3.4, -4.0), (5.6, -2.4), (5.9, 1.4), (4.6, 3.4), (1.4, 3.3), (-2.0, 3.6), (-4.6, 2.8), (-5.4, 0.6)], 0.024, soft=1)
    _pile(b, ROWS)
    _stones(b)
    _burned(b)
    _shed(m)
    _work(b)
    m.marker("Door", 0.4, -4.4, 0)
    m.work((X + 1.3, Y - R - 0.35, 0.02, 204), (2.6, -0.58, 0.02, 0), (3.0, 0.98, 0.16, 180))
    m.marker("Store", 4.3, 0.15, 0.02)
    _site(m)


def _pile(part, rows):
    """Logs like the spokes of a wheel, then a row of logs across them, and so on. The gaps let the air go in."""
    for row in range(rows):
        z = LOG + row * STEP
        if row % 2:
            for sides, far in ((9, 2.2), (7, 1.42), (6, 0.8)):
                for k in range(sides):
                    a, half = math.tau * (k + 0.25 * row) / sides, far * math.sin(math.pi / sides) * 0.97
                    middle = far * math.cos(math.pi / sides)
                    x, y = X + math.cos(a) * middle, Y + math.sin(a) * middle
                    u, v = -math.sin(a) * half, math.cos(a) * half
                    part.rod((x - u, y - v, z), (x + u, y + v, z), LOG * part.rng.uniform(1.0, 1.08), p.BARK, sides=5, end_color=p.CUT_WOOD)
            continue
        count = 28
        for k in range(count):
            a = math.tau * (k + 0.125 * row) / count
            far = R - 0.03 * row + part.rng.uniform(-0.09, 0.06)
            near = HOLE + (0.0 if k % 2 else 0.65)  # near the middle there is no room for all of them
            u, v = math.cos(a), math.sin(a)
            part.rod((X + u * far, Y + v * far, z), (X + u * near, Y + v * near, z), LOG * part.rng.uniform(1.02, 1.15), p.BARK, sides=5, end_color=p.CUT_WOOD, radius_b=LOG * 0.95)


def _stones(b):
    """Broken limestone, as large as a fist or a head. The stones around the hole are white already."""
    z = LOG * 2 + (ROWS - 1) * STEP - 0.05
    b.lathe(X, Y, z, [(R - 0.42, 0), (R - 0.66, 0.1), (1.25, 0.24), (HOLE + 0.32, 0.3), (HOLE + 0.02, 0.26), (HOLE, 0.0)], lambda r, _s: b.pick(p.LIMESTONE if r < 2 else p.BURNED, 0.04), sides=16, smooth=False, wobble=0.05, top=False)
    b.lathe(X, Y, z - 0.6, [(HOLE + 0.02, 0), (0.1, 0.05)], p.EMBER, sides=9)
    for row, (r, up, count, size) in enumerate(((R - 0.45, 0.04, 26, 0.48), (1.72, 0.13, 22, 0.5), (1.4, 0.22, 17, 0.5), (1.06, 0.3, 13, 0.46), (0.72, 0.33, 9, 0.4))):
        for k in range(count):
            a = math.tau * (k + 0.37 * row) / count + b.rng.uniform(-0.07, 0.07)
            s = size * b.rng.uniform(0.78, 1.25)
            b.lump(X + math.cos(a) * r, Y + math.sin(a) * r, z + up - 0.06, (s, s * 0.9, s * 0.72), p.LIMESTONE if row < 2 or (row == 2 and k % 2) else p.BURNED, sides=6, small=True, rough=0.22)
    goods.flames(b, X, Y, z - 0.57, 0.5)
    # The fire comes out over the stones, so a player sees from far away that this is a kiln.
    goods.flames(b, X, Y, z - 0.12, 0.52)


def _burned(b):
    """The place of the last fire: black earth, grey ash, and lime as white as a cloud."""
    x, y = 2.55, -2.0
    b.lathe(x, y, 0.02, [(1.45, 0.0), (1.32, 0.03), (0.9, 0.06)], lambda r, _s: b.pick(p.CHARCOAL if r == 0 else p.ASH, 0.05), sides=14, wobble=0.06, smooth=False)
    b.lathe(x, y, 0.06, [(0.98, 0), (0.7, 0.26), (0.3, 0.5), (0.06, 0.56)], p.BURNED, sides=12, wobble=0.07, smooth=False)
    for k in range(9):
        a = k * 0.72
        b.lump(x + math.cos(a) * 1.02, y + math.sin(a) * 1.0, 0.05, (0.24, 0.22, 0.17), p.BURNED, sides=5, small=True)
    for a in (0.5, 2.6, 4.4):
        with b.placed(x + math.cos(a) * 1.3, y + math.sin(a) * 1.3, 0.03, turn=math.degrees(a) + 90):
            b.rod((-0.3, 0, 0.05), (0.3, 0, 0.05), 0.055, p.CHARCOAL, sides=5)
    # A flat board of wood on a stick fills the baskets. It lies before the ash.
    with b.placed(x - 0.35, y - 1.78, 0.022, turn=-80):
        b.rod((0, -0.75, 0.03), (0, 0.35, 0.05), 0.025, p.PALE_WOOD, sides=6)
        b.box(0, 0.5, 0.0, 0.26, 0.36, 0.05, p.PALE_WOOD, bevel=0.02)
    goods.basket(b, x + 1.6, y - 0.85, 0.02, 0.56, fill=p.BURNED[0])


def _shed(m):
    """Lime must stay dry until people mix it with water. So it waits under a roof."""
    b, r, i = m.body, m.roof, m.interior
    x, y = SHED
    with b.placed(x, y, 0):
        ground.platform(b, outline.rounded(SX + 0.35, SY + 0.35, 0.4, bend=2, step=2), 0.16, band=0.08, rings=2)
        walls.posts(b, POSTS, 0.16, H, 0.08, fork=True)
        for sy in (-1, 1):
            b.rod((-SX - 0.15, sy * (SY - 0.1), H), (SX + 0.15, sy * (SY - 0.1), H), 0.06, p.WOOD, sides=6, end_color=p.CUT_WOOD)
        home.fence(b, [(-SX + 0.3, SY - 0.1), (SX - 0.3, SY - 0.1)], 0.16, 1.0)
    with r.placed(x, y, 0):
        roof = thatch.Roof(SX, SY, 0.4, H + 0.08, pitch=1.2, eave=0.5, end=0.9, cell=0.5, bend=2)
        roof.straw(r, 4)
        roof.frame(r, every=3, battens=1)
    with i.placed(x, y, 0.16):
        for k, (u, v) in enumerate(((-1.2, 0.75), (-0.6, 0.8), (0.0, 0.78), (-0.95, 0.22), (-0.35, 0.25))):
            goods.basket(i, u, v, 0, 0.54, fill=p.BURNED[k % 3])
        goods.pack(i, 0.65, 0.72, 0, 0.6, fill=p.BURNED[0], turn=170)
        goods.jar(i, 1.25, 0.65, 0, 0.7)
        goods.pot(i, 1.2, 0.0, 0, 0.44, fill=p.BURNED[1])
        home.mat(i, 0.3, -0.45, 0, 1.0, 0.7)


def _work(b):
    # Green wood waits on the left, and stones wait before the pile. A person breaks them with a ball of chert.
    home.wood_pile(b, 0.72, 2.66, 0.02, length=1.25, across=7, rows=4, turn=85, radius=LOG)
    for k in range(13):
        a, d = k * 2.4, 0.62 * math.sqrt(k / 13)
        b.lump(-0.35 + math.cos(a) * d, -3.05 + math.sin(a) * d * 0.7, 0.0, (0.36, 0.33, 0.27), p.LIMESTONE, sides=6, small=True)
    b.box(0.95, -3.2, 0, 0.6, 0.5, 0.26, p.DARK_STONE, bevel=0.05)
    b.lump(0.95, -3.2, 0.25, (0.26, 0.24, 0.18), p.LIMESTONE, sides=6, small=True)
    b.lump(1.35, -3.5, 0.0, (0.17, 0.17, 0.16), p.CHERT, sides=7, small=True, smooth=True)
    goods.pack(b, -3.35, -2.35, 0.02, 0.6, fill=p.LIMESTONE[0], turn=30)
    # The stump with the axe.
    b.rod((0.8, 1.2, 0), (0.8, 1.2, 0.42), 0.24, p.BARK, sides=9, end_color=p.CUT_WOOD)
    home.axe(b, 0.8, 0.815, 0.02, turn=0, tilt=18)
    ground.plaster_pit(b, 0.95, -0.55, 0.62)


def _site(m):
    one, two, three = m.stages
    points = [(-4.9, -1.6), (-3.2, -3.6), (0, -4.2), (3.4, -4.0), (5.6, -2.4), (5.9, 1.4), (4.6, 3.4), (1.4, 3.3), (-2.0, 3.6), (-4.6, 2.8), (-5.4, 0.6)]
    circle = [(X + math.cos(math.tau * k / 12) * R, Y + math.sin(math.tau * k / 12) * R) for k in range(12)]
    x, y = SHED
    for part in m.stages:
        ground.yard(part, points, 0.03, soft=1)
    ground.pegs(one, circle)
    ground.pegs(one, [(x + u * 1.2, y + v * 1.2) for u, v in ((-SX, -SY), (SX, -SY), (SX, SY), (-SX, SY))])
    home.wood_pile(one, X - 0.2, Y + 0.2, 0.03, length=2.4, across=7, rows=4, turn=80, radius=LOG)
    ground.stones(one, 2.4, -1.8, across=3)
    _pile(two, 2)
    _pile(three, 5)
    for part in (two, three):
        with part.placed(x, y, 0):
            if part is two:
                ground.rubble(part, outline.rounded(SX + 0.35, SY + 0.35, 0.4, bend=2, step=2), 0.16)
            else:
                ground.platform(part, outline.rounded(SX + 0.35, SY + 0.35, 0.4, bend=2, step=2), 0.16, band=0.08, rings=2)
            walls.posts(part, POSTS, 0.1, H, 0.08, fork=True)
            for sy in (-1, 1):
                part.rod((-SX - 0.15, sy * (SY - 0.1), H), (SX + 0.15, sy * (SY - 0.1), H), 0.06, p.WOOD, sides=6, end_color=p.CUT_WOOD)
            if part is three:
                roof = thatch.Roof(SX, SY, 0.4, H + 0.08, pitch=1.2, eave=0.5, end=0.9, cell=0.5, bend=2)
                roof.frame(part, every=2, battens=3, color=p.PALE_WOOD)
                roof.straw(part, 4, upto=0.5)
    ground.stones(two, 2.4, -2.2, across=4, rows=2)
    home.wood_pile(three, 0.72, 2.66, 0.02, length=1.25, across=6, rows=3, turn=85, radius=LOG)
