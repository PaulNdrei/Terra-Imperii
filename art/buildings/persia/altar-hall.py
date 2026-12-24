"""The hall of three altars: a square court with a porch on each side, a room in each corner, and three stepped altars with fire.

The real one at Dahan-e Gholaman is 53 m wide. This one has 20 m, so it keeps the court and loses rooms. No statue stands here.
"""

from shared import columns, goods, ground, paint, palette as p, roofs, walls

X, H, F = 9.7, 3.3, 0.2
COURT = 5.3
GATE, HIGH = 3.0, 4.35  # half of the width of the gate block, and its height
CORNER = 4.0  # the height of the rooms in the corners
CORNERS = walls.rectangle(-X, -X, X, X)
POSTS = [(x, s * COURT) for s in (-1, 1) for x in (-COURT, -1.75, 1.75, COURT)] + [(s * COURT, y) for s in (-1, 1) for y in (-1.75, 1.75)]
ALTARS = (-3.15, 0.0, 3.15)
STEPS = ((2.3, 0.3), (1.86, 0.62), (1.44, 0.96), (1.06, 1.45))  # the width and the height of each


def build(m):
    b = m.body
    door = walls.door(X, 1.9, 2.6, F, leaves=2, sign=7)
    slots = [walls.window(u, 0.34, 0.8, 1.9) for u in (2.2, 17.2)]
    walls.enclosure(b, CORNERS, H, [[door], slots, slots, slots], posts=3.3, post_color=p.PLASTER, step=2.4, blinds=[(0, u) for u in (4.4, 15.0, X - 2.1, X + 2.1)])
    for u in (4.4, 15.0):
        walls.blind(b, CORNERS[0], CORNERS[1], u, 0.6)
    for s in (-1, 1):
        walls.post(b, CORNERS[0], CORNERS[1], X + s * 2.1, H, p.PLASTER, wide=1.2, out=0.3)
    with b.indoors():
        ground.paving(b, -X + 0.35, -X + 0.35, X - 0.35, X - 0.35, F, 1.9, p.EAVE)
        _inner_walls(b)
    for x, y in POSTS:
        columns.column(b, x, y, F, H - F - 0.24, 0.15, turn=0 if abs(y) == COURT else 90, sides=8)
    for x in ALTARS:
        _altar(b, x, 0.35)
    ground.yard(b, [(-4.4, -X + 0.1), (-3.6, -X - 1.7), (3.6, -X - 1.7), (4.4, -X + 0.1)], soft=1)
    for s in (-1, 1):  # water to wash the hands before the gate
        ground.basin(b, s * 3.4, -X - 0.95, 0, 1.0, 1.0, 0.5)
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", 0, -X - 1.1, 0)
    m.work((0, 2.1, F, 0), (ALTARS[0], -1.45, F, 180), (ALTARS[2], -1.45, F, 180), (0, -3.0, F, 180))
    m.marker("Store", 6.9, 6.9, F)
    _site(m.stages)


def _inner_walls(b):
    top, gap = H - 0.012, dict(w=1.1, h=2.1, z=F)
    for s in (-1, 1):
        for t in (-1, 1):
            a, c = sorted((t * (COURT + 0.25), t * (X - 0.3)))
            walls.partition(b, (a, s * COURT), (c, s * COURT), top, [walls.gap((c - a) / 2, **gap)], step=2.4)
            walls.partition(b, (s * (COURT + 0.25), a), (s * (COURT + 0.25), c), top, step=2.4)


def _altar(b, x, y):
    """Four steps, a basin with ash, and the fire. The steps are the same on each side."""
    for k, (w, h) in enumerate(STEPS):
        b.box(x, y, F, w, w, h, p.PLASTER if k % 2 else p.CREAM, bevel=0.03)
    b.box(x, y, F + 1.43, 1.3, 1.3, 0.2, p.PLASTER, bevel=0.03, bottom=True)
    paint.lozenges(b, x - 0.51, x + 0.51, y - 0.535, F + 1.08, 0.28)
    b.lathe(x, y, F + 1.62, [(0.52, 0), (0.54, 0.12), (0.43, 0.12), (0.4, 0.04), (0.08, 0.06)], p.SOOT, sides=10, smooth=False)
    for k in range(3):
        a = k * 60 + 15
        with b.placed(x, y, F + 1.72, turn=a):
            b.rod((-0.26, 0, 0), (0.26, 0, 0.05), 0.045, p.DARK_CEDAR, sides=5, end_color=p.EMBER)
    goods.flames(b, x, y, F + 1.73, 0.42)


def _roof(r):
    c, edge = COURT, COURT - 0.22
    near = roofs.OUT - 0.14  # the sides end under the edge of the front and of the back
    for s in (-1, 1):  # the front and the back between the corners, and then the two sides
        y0, y1 = sorted((s * edge, s * X))
        roofs.flat(r, -edge, y0, edge, y1, H, (1, 0, 1, 0), step=1.05)
        x0, x1 = y0, y1
        roofs.flat(r, x0, -edge + near, x1, edge - near, H - 0.012, (0, 1, 0, 1), step=1.05)
        columns.beam(r, (-c, s * c), (c, s * c), H - 0.235, 0.3, 0.23)
        columns.beam(r, (s * c, -c), (s * c, c), H - 0.23, 0.3, 0.22)
        for t in (-1, 1):  # the rooms in the corners stand higher, with their own battlements
            u0, u1 = sorted((t * edge, t * X))
            box = walls.rectangle(u0, y0, u1, y1)
            walls.upper(r, box, H, CORNER - H)
            roofs.flat(r, u0, y0, u1, y1, CORNER, step=1.05)
            for i in range(4):
                outer = i in (0 if s < 0 else 2, 1 if t > 0 else 3)
                roofs.crown(r, box[i], box[(i + 1) % 4], CORNER + roofs.UP - 0.01, count=3 if outer else 2, size=0.95, trim=p.BLUE if i == 0 else None)
    gate = walls.rectangle(-GATE, -X - 0.3, GATE, -6.6)
    walls.upper(r, gate, H, HIGH - H, [[], [], [], []])
    paint.band(r, -GATE + 0.3, GATE - 0.3, -X - 0.32, H + 0.35, 0.5, 9)
    roofs.flat(r, -GATE, -X - 0.3, GATE, -6.6, HIGH)
    for i in (0, 1, 3):  # the side to the court has none
        roofs.crown(r, gate[i], gate[(i + 1) % 4], HIGH + roofs.UP - 0.01, size=1.0, trim=p.BLUE if i == 0 else None)


def _rooms(i):
    # Front left: the magi keep their robes and their sticks here. Front right: loaves and wine for the offering.
    goods.chest(i, -8.9, -7.4, F, 1.0, turn=90)
    goods.shelf(i, -7.2, -9.0, F, 1.8, 1.4, turn=180, goods=lambda q, x, y, z, n: q.box(x, y, z, 0.3, 0.26, 0.2, p.LINEN[n % 3], bevel=0.03))
    goods.rug(i, -7.2, -7.0, F, 1.4, 2.2, color=p.GREEN, inner=p.CREAM, signs=2)
    goods.table(i, 7.2, -8.6, F, 2.0, 0.75)
    for k in range(5):
        goods.loaf(i, 6.5 + k * 0.35, -8.6, F + 0.7, 0.3, kind=k)
    for k in range(3):
        goods.jar(i, 8.85, -7.6 + k * 0.75, F, 0.95)
    # Back left: a room to sleep on mats. Back right: dry wood for the fire, which must not go out.
    for k in range(2):
        i.box(-8.2, 6.1 + k * 1.7, F, 1.9, 0.95, 0.1, p.REED, bevel=0.03)
        i.box(-7.95, 6.1 + k * 1.7, F + 0.1, 1.2, 0.85, 0.1, p.LINEN[k], bevel=0.04)
        i.box(-8.85, 6.1 + k * 1.7, F + 0.1, 0.35, 0.6, 0.13, p.WOOL[k], bevel=0.04)
    goods.jar(i, -6.1, 8.8, F, 0.8, seal=False)
    for row in range(4):
        for k in range(6 - row):
            y = 8.95 - (k + row * 0.5) * 0.31
            i.rod((8.95, y, F + 0.14 + row * 0.26), (7.5, y, F + 0.14 + row * 0.26), 0.145, p.BARK, sides=6, end_color=p.PALE_WOOD[1])
    goods.stool(i, 7.2, -7.3, F, turn=170, seat=p.BLUE)
    goods.basket(i, 6.2, 8.8, F, 0.6, fill=[p.DARK_CEDAR[0]], count=6)
    # The porches: benches along the walls, bowls and stands of bronze.
    for s in (-1, 1):
        i.box(s * 9.05, 0, F, 0.5, 6.4, 0.38, p.MUD_PALE, bevel=0.04)
        for y in (-3.4, 0.0, 3.4):
            goods.rug(i, s * 8.1, y, F, 1.1, 2.6, color=p.REED[0], trim=p.RED, inner=p.REED[2])
        for k in range(3):
            goods.jar(i, s * (3.2 + k * 0.75), 9.0, F, 1.0, color=p.CLAY if s > 0 else None)
        goods.lamp(i, s * 1.5, 8.7, F, 1.3)
    i.box(0, 9.05, F, 1.9, 0.5, 0.9, p.PLASTER, bevel=0.03)
    for k in range(3):
        goods.bowl(i, -0.55 + k * 0.55, 9.05, F + 0.9, 0.4, color=p.SILVER, fill=(p.WINE, p.LINEN[2], p.POMEGRANATE[0])[k])


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, -X, X, X, POSTS[::2], 0.15)
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.site(part, -X, -X, X, X)
        ground.brick_walls(part, CORNERS, H, share, [(0, X - 1.05, X + 1.05)], bay=2.8, row=0.66)
        for x in (COURT, -COURT):
            for s in (-1, 1):
                a, c = sorted((s * (COURT + 0.2), s * (X - 0.4)))
                ground.brick_walls(part, [(x + 0.14, a), (x + 0.14, c)], H, share, closed=False, thick=0.28, bay=2.4, row=0.82)
                ground.brick_walls(part, [(a, x - 0.14), ((a + c) / 2 - 0.6, x - 0.14)], H, share, closed=False, thick=0.28, bay=2.4, row=0.82)
        for x in ALTARS:
            for k, (w, h) in enumerate(STEPS[: 2 if part is two else 4]):
                part.box(x, 0.35, 0.03, w, w, h, p.BRICKS, bevel=0.0)
    for x, y in POSTS:
        columns.base(two, x, y, 0.03, 0.15)
        three.box(x, y, 0.03, 0.5, 0.5, 0.3, p.STONE, bevel=0.0)
        three.rod((x, y, 0.3), (x, y, H - 0.24), 0.14, p.CEDAR, sides=6)
    ground.lintel(three, 0, -X + 0.2, H, 2.1, 0.42)
    ground.scaffold(two, (X, -X), (X, X), 1.6)
    ground.heaps(two, 0, -3.2)
    for s in (-1, 1):
        columns.beam(three, (-COURT, s * COURT), (COURT, s * COURT), H - 0.24, 0.26, 0.22)
        ground.beams(three, *((-X, COURT, X, X) if s > 0 else (-X, -X, X, -COURT)), H, share=0.0, step=1.7)
