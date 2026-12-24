"""The treasury: a closed block with no windows, a table where people weigh silver, a court with painted columns, tablets on boards and silver behind one door."""

from shared import columns, goods, ground, paint, palette as p, roofs, walls

X, Y, H, F = 9.7, 7.6, 3.4, 0.2
CX, CY0, CY1 = 3.6, -3.35, 2.25  # the court under the sky
IN = 5.3  # the rooms at the sides
FRONT, BACK = -4.6, 3.4  # the walls of the rooms before the court and behind it
HIGH, GATE = 4.6, 2.7
CORNERS = walls.rectangle(-X, -Y, X, Y)
POSTS = [(x, y) for y in (CY0, CY1) for x in (-CX, -1.2, 1.2, CX)] + [(s * CX, -0.6) for s in (-1, 1)]
BLIND = [(2.2, 5.0, 14.4, 17.2), (2.4, 5.85, 9.35, 12.8), (2.2, 5.95, 9.7, 13.45, 17.2), (2.4, 5.85, 9.35, 12.8)]  # for each side
SKIN = dict(outside=p.GRAY_GREEN, foot=p.STONE[1])
BANDS = [(0.75, p.GRAY_GREEN), (0.85, p.CREAM), (9, p.PLASTER)]


def build(m):
    b = m.body
    walls.enclosure(b, CORNERS, H, [[walls.door(X, 1.6, 2.5, F, leaves=2, sign=7)], [], [], []], inside=BANDS, step=2.4, posts=1.6, blinds=[(i, u) for i, us in enumerate(BLIND) for u in us] + [(0, X - 1.95), (0, X + 1.95)], **SKIN)
    for i, us in enumerate(BLIND):
        for u in us:
            walls.blind(b, CORNERS[i], CORNERS[(i + 1) % 4], u, 0.55, rim=p.GRAY_GREEN, deep=p.GREEN_DARK)
    for s in (-1, 1):
        walls.post(b, CORNERS[0], CORNERS[1], X + s * 1.95, H, p.GRAY_GREEN, wide=1.1, out=0.3)
    with b.indoors():
        roofs.floor(b, -X + 0.35, -Y + 0.35, X - 0.35, Y - 0.35, F, p.RED_FLOOR, 2.3)
        _inner_walls(b)
    for x, y in POSTS:
        columns.column(b, x, y, F, H - F - 0.24, 0.17, painted=columns.PAINT)
    with b.indoors():
        ground.paving(b, -0.85, FRONT + 0.3, 0.85, -1.7, F + 0.012, 0.85)
        ground.paving(b, -0.85, 0.5, 0.85, BACK - 0.3, F + 0.012, 0.85)
    ground.basin(b, 0, -0.6, F, 1.7, 1.7, 0.3)
    ground.yard(b, [(-5.4, -Y + 0.1), (-4.8, -Y - 1.4), (-3.2, -Y - 1.9), (3.2, -Y - 1.9), (5.2, -Y - 1.7), (5.6, -Y + 0.1)], soft=1)
    _table(b)
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", 0, -Y - 1.1, 0)
    m.work((-2.2, -3.75, F, 0), (6.5, -6.0, F, 0), (-7.0, 0.0, F, -90), (1.8, 5.6, F, 180))
    m.marker("Store", 7.0, 0.4, F)
    _site(m.stages)


def _table(b):
    """What the house does shows before its gate: a writer weighs silver, and seals the chests."""
    roofs.awning(b, 2.55, -9.35, 4.75, -8.05, 0, 2.05, cloth=(p.BLUE, p.CREAM))
    goods.table(b, 3.65, -8.7, 0.02, 1.8, 0.7)
    goods.balance(b, 3.35, -8.7, 0.72, 0.85)
    goods.silver(b, 4.2, -8.75, 0.72, rows=2, turn=90)
    for k in range(2):
        goods.tablet(b, 2.95, -8.9 + k * 0.26, 0.72, 0.2, turn=k * 9)
    for x, y in ((-3.2, -8.4), (-4.35, -8.3)):
        goods.chest(b, x, y, 0.02, 1.0)
    goods.silver(b, -3.2, -8.4, 0.53, rows=3, turn=90)
    goods.jar(b, -2.35, -8.2, 0.02, 0.9)


def _inner_walls(b):
    top, door = H - 0.012, dict(w=1.1, h=2.15, z=F)
    run = dict(step=2.4, bands=BANDS)
    walls.partition(b, (-X + 0.3, FRONT), (X - 0.3, FRONT), top, [walls.gap(X - 0.3, 1.7, 2.4, F), walls.gap(2.4, **door), walls.gap(2 * X - 3.0, **door)], **run)
    walls.partition(b, (-X + 0.3, BACK), (X - 0.3, BACK), top, [walls.gap(X - 0.3, 1.9, 2.4, F), walls.gap(2.0, **door), walls.gap(2 * X - 2.6, **door)], **run)
    for s in (-1, 1):
        walls.partition(b, (s * IN, FRONT), (s * IN, BACK), top, [walls.gap(4.0, **door)], **run)
        walls.partition(b, (s * 2.4, -Y + 0.3), (s * 2.4, FRONT), top, [walls.gap(1.35, **door)], **run)
        walls.partition(b, (s * IN, BACK), (s * IN, Y - 0.3), top, **run)


def _roof(r):
    edge, near = 0.22, roofs.OUT - 0.14  # the sides end under the edge of the front and of the back
    flat = dict(step=0.8, wall=p.GRAY_GREEN)
    x, y0, y1 = CX + edge - 0.44, CY0 + edge, CY1 - edge
    roofs.flat(r, -X, -Y, X, y0, H, (1, 1, 1, 1), **flat)
    roofs.flat(r, -X, y1, X, BACK, H, (1, 1, 0, 1), **flat)
    for s in (-1, 1):
        a, c = sorted((s * x, s * X))
        roofs.flat(r, a, y0 + near, c, y1 - near, H - 0.012, (0, 1, 0, 1), **flat)
        a, c = sorted((s * IN, s * X))
        roofs.flat(r, a, BACK, c, Y, H, (0, s > 0, 1, s < 0), **flat)
        columns.beam(r, (s * CX, CY0), (s * CX, CY1), H - 0.23, 0.3, 0.22)
    for y in (CY0, CY1):
        columns.beam(r, (-CX, y), (CX, y), H - 0.235, 0.3, 0.23)
    # The hall at the back rises over the rest, and so does the gate. Both stay blind.
    hall, gate = walls.rectangle(-IN, BACK, IN, Y), walls.rectangle(-GATE, -Y - 0.3, GATE, FRONT)
    for box, n in ((hall, 4), (gate, 2)):
        walls.upper(r, box, H, HIGH - H, color=p.GRAY_GREEN)
        roofs.flat(r, *box[0], *box[2], HIGH, step=0.7, wall=p.GRAY_GREEN)
    paint.band(r, -GATE + 0.25, GATE - 0.25, -Y - 0.32, H + 0.42, 0.55, 8)
    for k in range(5):
        walls.blind(r, hall[0], hall[1], 1.3 + k * 2.0, H + roofs.UP + 0.1, 0.5, 0.42, rim=p.GRAY_GREEN, deep=p.GREEN_DARK)
    top = H + roofs.UP
    roofs.awning(r, -8.6, -6.6, -6.2, -4.2, top, 1.75, cloth=(p.GREEN, p.CREAM))
    goods.rug(r, -7.4, -5.4, top, 1.5, 2.0, signs=2)
    goods.jar(r, -5.4, -4.4, top, 0.75)
    for k in range(3):
        goods.jar(r, 8.8, -3.0 + k * 0.7, top, 0.8)


def _rooms(i):
    # The porch of the court: a writer sits on a rug and presses the tablets.
    goods.rug(i, -2.2, -4.06, F, 1.8, 0.68)
    for k in range(3):
        goods.tablet(i, -2.6 + k * 0.4, -4.25, F + 0.04, 0.2, turn=k * 13 - 10)
    # Left of the gate: the guard. Right of it: the table where people bring their tablets.
    goods.bed(i, -8.3, -6.3, F, turn=90, blanket=p.GREEN)
    goods.chest(i, -4.6, -6.92, F, 0.9, turn=180)
    goods.stool(i, -5.6, -6.2, F, turn=20, seat=p.BLUE)
    goods.rug(i, -6.6, -6.1, F, 1.4, 1.9, color=p.CREAM, trim=p.RED, inner=p.GREEN, signs=1)
    goods.rug(i, 0, 5.2, F, 1.5, 5.0, turn=90, color=p.BLUE, inner=p.CREAM, signs=4)
    goods.table(i, 6.5, -6.8, F, 1.7, 0.7)
    for k in range(5):
        goods.tablet(i, 5.9 + k * 0.3, -6.8, F + 0.7, 0.18, turn=k * 11 - 20)
    goods.basket(i, 8.7, -6.9, F, 0.6, fill=p.TABLET, count=7)
    goods.shelf(i, 8.45, -4.93, F, 1.5, 1.4, goods=lambda q, x, y, z, n: goods.pot(q, x, y, z, 0.24, color=p.SILVER if n % 3 == 0 else None, sides=5))
    # The left side is the archive.
    goods.tablets(i, -9.05, -2.7, F, turn=90, w=2.4)
    goods.tablets(i, -9.05, 0.2, F, turn=90, w=2.4)
    goods.rug(i, -7.4, -1.0, F, 1.7, 4.2, color=p.BLUE, inner=p.CREAM, signs=3)
    goods.stool(i, -7.6, 0.6, F, turn=90, seat=p.YELLOW)
    # The right side is the silver, in chests and in bars.
    for k in range(3):
        goods.chest(i, 9.0, -3.6 + k * 1.3, F, 1.0, turn=-90)
    goods.silver(i, 8.7, 0.6, F, rows=4, turn=90)
    goods.silver(i, 8.7, 1.8, F, rows=3, turn=90, color=p.GOLD)
    goods.rug(i, 7.2, -1.0, F, 1.5, 4.0, color=p.GREEN, inner=p.CREAM, signs=3)
    goods.jar(i, 6.0, 2.8, F, 0.95)
    goods.jar(i, 6.0, -4.0, F, 0.9)
    # The hall behind the court: rugs, cloth and sealed rations for the travelers.
    goods.table(i, 1.8, 6.6, F, 2.4, 0.8)
    for k in range(4):
        goods.sack(i, 0.95 + k * 0.42, 6.6, F + 0.7, 0.34)
    for k in range(4):
        i.rod((-4.75 + k * 0.33, 5.4, F + 0.16), (-4.75 + k * 0.33, 7.0, F + 0.16), 0.155, p.WOOL[k], sides=8, end_color=p.CREAM)
    goods.shelf(i, -1.6, 6.98, F, 2.2, 1.5, goods=lambda q, x, y, z, n: q.box(x, y, z, 0.3, 0.28, 0.2, p.WOOL[n % 5], bevel=0.0))
    for k in range(3):
        goods.jar(i, -9.0 + k * 0.8, 6.8, F, 1.0)
        goods.jar(i, 9.0 - k * 0.8, 6.8, F, 1.0, color=p.CLAY)
    goods.chest(i, -6.0, 5.0, F, 0.9, turn=90)
    goods.sack(i, 6.0, 5.0, F, 0.7, open_top=p.GRAIN[0])


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, -Y, X, Y, POSTS, 0.17, bricks=(-7.6, -1.2), pile=(5.4, 4.6), pit=(6.6, -2.6))
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.site(part, -X, -Y, X, Y)
        ground.brick_walls(part, CORNERS, H, share, [(0, X - 0.9, X + 0.9)], bay=2.8, row=0.68)
        run = dict(closed=False, thick=0.28, bay=2.6, row=0.85)
        for s in (-1, 1):
            a, c = sorted((s * 1.0, s * (X - 0.4)))
            for y in (FRONT, BACK):
                ground.brick_walls(part, [(a, y), (c, y)], H, share, **run)
            ground.brick_walls(part, [(s * IN, -0.05), (s * IN, BACK)], H, share, **run)
    for x, y in POSTS:
        columns.base(two, x, y, 0.03, 0.17)
        three.box(x, y, 0.03, 0.6, 0.6, 0.3, p.STONE, bevel=0.0)
        three.rod((x, y, 0.3), (x, y, H - 0.24), 0.15, p.CEDAR, sides=6)
    for y, thick in ((-Y + 0.2, 0.42), (FRONT + 0.14, 0.3), (BACK + 0.14, 0.3)):
        ground.lintel(three, 0, y, H, 2.0, thick)
    ground.scaffold(two, (X, -Y), (X, Y), 1.6)
    ground.heaps(two, 0, -0.6)
    ground.beams(three, -X, BACK, X, Y, H, share=0.4, step=1.5)
    ground.beams(three, -X, -Y, X, FRONT, H, share=0.0, step=1.5)
